using SkiaSharp;
using Solstice.Core.Models;
using Solstice.Engine.Simulation;

namespace Solstice.Engine.Rendering;

public sealed class WeatherRenderer : IDisposable
{
    private readonly SKPaint _fillPaint = new() { IsAntialias = true, Style = SKPaintStyle.Fill };
    private readonly SKPaint _strokePaint = new() { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round };
    private readonly SKPaint _glowPaint = new() { IsAntialias = true, Style = SKPaintStyle.Fill, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 4f) };
    private readonly SKPaint _textPaint = new() { IsAntialias = true, TextSize = 14f, Typeface = SKTypeface.FromFamilyName("Segoe UI", SKFontStyle.Bold) };
    private readonly SKPath _path = new();

    public void Render(SKCanvas canvas, float width, float height, WeatherSimulation sim, AppSettings settings)
    {
        var pool = sim.Pool;

        // Lightning flash overlay
        if (sim.LightningFlashAlpha > 0.01f)
        {
            _fillPaint.Color = new SKColor(225, 238, 255, (byte)(sim.LightningFlashAlpha * 165));
            canvas.DrawRect(0, 0, width, height, _fillPaint);
        }

        // Surface accumulation (snowdrifts, leaf piles, temporary blossom beds)
        RenderAccumulation(canvas, sim.Accumulation);

        // Main weather particles
        switch (settings.ActiveEffect)
        {
            case WeatherEffectType.WinterSnow:
                RenderSnow(canvas, pool.Weather);
                break;
            case WeatherEffectType.RainMonsoon:
                RenderRain(canvas, pool.Weather, pool.Droplets);
                break;
            case WeatherEffectType.AutumnLeaves:
                RenderLeaves(canvas, pool.Weather);
                break;
            case WeatherEffectType.SpringBlossoms:
                RenderBlossoms(canvas, pool.Weather);
                break;
        }

        // Fireworks (can also render residual sparks when switching)
        RenderFireworks(canvas, pool.Rockets, pool.Sparks);

        // Splashes & shed particles
        RenderSplashes(canvas, pool.Splashes);

        // Tumbling snow clumps from moving windows / snowplough
        RenderClumps(canvas, pool.Clumps);

        // Hearts, sparkles, Zzz, confetti
        RenderFloatingEffects(canvas, pool.Effects);
    }

    private void RenderAccumulation(SKCanvas canvas, SnowAccumulationSystem accumulation)
    {
        foreach (var track in accumulation.Tracks)
        {
            if (track.Heights.Length < 2) continue;

            float maxH = 0f;
            for (int i = 0; i < track.Heights.Length; i++)
            {
                if (track.Heights[i] > maxH) maxH = track.Heights[i];
            }
            if (maxH < 0.25f) continue;

            if (track.Kind == WeatherEffectType.WinterSnow)
            {
                // Smooth, pillowy snowdrift with rounded tapered ends hugging Windows 11 rounded window corners!
                float edgeInset = track.IsTaskbar ? 0f : 4f;
                float startX = track.Left + edgeInset;
                float endX = track.Right - edgeInset;
                if (endX <= startX + 8f) continue;

                _path.Reset();
                _path.MoveTo(startX, track.Top + 1.5f);

                float prevX = startX;
                float prevY = track.Top + 1.5f;

                for (int i = 0; i < track.Heights.Length; i++)
                {
                    float x = track.Left + (i + 0.5f) * 8f;
                    if (x < startX + 2f || x > endX - 2f) continue;

                    // Soft cosine taper over the outer 18px on each end so corners are always plush & rounded
                    float taper = 1f;
                    if (!track.IsTaskbar)
                    {
                        float distEdge = MathF.Min(x - startX, endX - x);
                        if (distEdge < 18f)
                        {
                            float t = Math.Clamp(distEdge / 18f, 0f, 1f);
                            taper = MathF.Sin(t * MathF.PI * 0.5f);
                        }
                    }

                    float y = track.Top - track.Heights[i] * taper;
                    float midX = (prevX + x) * 0.5f;
                    float midY = (prevY + y) * 0.5f;
                    _path.QuadTo(prevX, prevY, midX, midY);
                    prevX = x;
                    prevY = y;
                }

                // Curve smoothly down to the right corner base
                _path.QuadTo(prevX, prevY, endX, track.Top + 1.5f);
                _path.Close();

                _fillPaint.Color = new SKColor(246, 251, 255, 245);
                canvas.DrawPath(_path, _fillPaint);

                _strokePaint.StrokeWidth = 1.3f;
                _strokePaint.Color = new SKColor(200, 228, 252, 180);
                canvas.DrawPath(_path, _strokePaint);
            }
            else
            {
                // Autumn leaves or spring petals resting along surface
                for (int i = 0; i < track.Heights.Length; i++)
                {
                    float h = track.Heights[i];
                    if (h < 0.6f) continue;
                    float x = track.Left + i * 8f + 4f;
                    float y = track.Top - h * 0.45f;
                    var col = track.BucketColors[i].Alpha > 0
                        ? track.BucketColors[i]
                        : (track.Kind == WeatherEffectType.AutumnLeaves ? new SKColor(232, 120, 32) : new SKColor(255, 192, 208));
                    _fillPaint.Color = col.WithAlpha(225);
                    canvas.DrawOval(x, y, 5.5f, MathF.Min(h * 0.55f + 2f, 5f), _fillPaint);
                }
            }
        }
    }

    private void RenderSnow(SKCanvas canvas, WeatherParticle[] particles)
    {
        for (int i = 0; i < particles.Length; i++)
        {
            ref readonly var p = ref particles[i];
            if (!p.Active) continue;

            byte alpha = (byte)Math.Clamp(p.Alpha * 255f, 30, 255);
            if (p.Variant == 0 || p.Size < 3.4f)
            {
                _fillPaint.Color = new SKColor(255, 255, 255, alpha);
                canvas.DrawCircle(p.X, p.Y, p.Size * 0.55f, _fillPaint);
            }
            else
            {
                // 6-point crystal snowflake
                canvas.Save();
                canvas.Translate(p.X, p.Y);
                canvas.RotateRadians(p.Rotation);
                _strokePaint.Color = new SKColor(245, 251, 255, alpha);
                _strokePaint.StrokeWidth = MathF.Max(1.0f, p.Size * 0.16f);
                float r = p.Size;
                for (int a = 0; a < 3; a++)
                {
                    float ang = a * (MathF.PI / 3f);
                    float dx = MathF.Cos(ang) * r;
                    float dy = MathF.Sin(ang) * r;
                    canvas.DrawLine(-dx, -dy, dx, dy, _strokePaint);
                }
                if (p.Variant == 2 && r > 4.5f)
                {
                    _fillPaint.Color = new SKColor(225, 244, 255, (byte)(alpha * 0.85f));
                    canvas.DrawCircle(0, 0, r * 0.25f, _fillPaint);
                }
                canvas.Restore();
            }
        }
    }

    private void RenderRain(SKCanvas canvas, WeatherParticle[] particles, GlassDroplet[] droplets)
    {
        _strokePaint.StrokeWidth = 1.35f;
        for (int i = 0; i < particles.Length; i++)
        {
            ref readonly var p = ref particles[i];
            if (!p.Active) continue;

            byte alpha = (byte)Math.Clamp(p.Alpha * 255f, 25, 210);
            _strokePaint.Color = new SKColor(188, 224, 255, alpha);
            float dx = p.Vx * 0.025f;
            float dy = MathF.Max(8f, p.Size);
            canvas.DrawLine(p.X, p.Y, p.X - dx, p.Y - dy, _strokePaint);
        }

        // Virtual glass droplets sliding down screen
        for (int i = 0; i < droplets.Length; i++)
        {
            ref readonly var d = ref droplets[i];
            if (!d.Active) continue;
            float fade = 1f - (d.Life / d.MaxLife);
            byte a = (byte)(d.Alpha * fade * 175f);
            _fillPaint.Color = new SKColor(210, 236, 255, a);
            canvas.DrawOval(d.X, d.Y, d.Radius * 0.85f, d.Radius * 1.35f, _fillPaint);
            _fillPaint.Color = new SKColor(255, 255, 255, (byte)(a * 0.9f));
            canvas.DrawCircle(d.X - d.Radius * 0.25f, d.Y - d.Radius * 0.35f, d.Radius * 0.28f, _fillPaint);
        }
    }

    private void RenderLeaves(SKCanvas canvas, WeatherParticle[] particles)
    {
        for (int i = 0; i < particles.Length; i++)
        {
            ref readonly var p = ref particles[i];
            if (!p.Active) continue;

            canvas.Save();
            canvas.Translate(p.X, p.Y);
            canvas.RotateRadians(p.Rotation);
            float flutter = 0.55f + 0.45f * MathF.Abs(MathF.Cos(p.Rotation * 1.4f + p.Phase));
            canvas.Scale(1f, flutter);

            float s = p.Size;
            _fillPaint.Color = p.Color.WithAlpha((byte)(p.Alpha * 255f));
            _path.Reset();

            if (p.Variant == 0)
            {
                // Maple-like silhouette
                _path.MoveTo(0, -s);
                _path.LineTo(s * 0.35f, -s * 0.35f);
                _path.LineTo(s * 0.95f, -s * 0.2f);
                _path.LineTo(s * 0.45f, s * 0.25f);
                _path.LineTo(s * 0.6f, s * 0.85f);
                _path.LineTo(0, s * 0.55f);
                _path.LineTo(-s * 0.6f, s * 0.85f);
                _path.LineTo(-s * 0.45f, s * 0.25f);
                _path.LineTo(-s * 0.95f, -s * 0.2f);
                _path.LineTo(-s * 0.35f, -s * 0.35f);
                _path.Close();
            }
            else
            {
                // Elegant pointed oak/birch leaf
                _path.MoveTo(0, -s);
                _path.QuadTo(s * 0.85f, -s * 0.15f, 0, s);
                _path.QuadTo(-s * 0.85f, -s * 0.15f, 0, -s);
                _path.Close();
            }

            canvas.DrawPath(_path, _fillPaint);

            // Subtle leaf vein
            _strokePaint.Color = new SKColor(70, 30, 10, 95);
            _strokePaint.StrokeWidth = 1f;
            canvas.DrawLine(0, -s * 0.7f, 0, s * 0.95f, _strokePaint);
            canvas.Restore();
        }
    }

    private void RenderBlossoms(SKCanvas canvas, WeatherParticle[] particles)
    {
        for (int i = 0; i < particles.Length; i++)
        {
            ref readonly var p = ref particles[i];
            if (!p.Active) continue;

            canvas.Save();
            canvas.Translate(p.X, p.Y);
            canvas.RotateRadians(p.Rotation);
            float flip = 0.45f + 0.55f * MathF.Abs(MathF.Sin(p.Rotation + p.Phase));
            canvas.Scale(1f, flip);

            float s = p.Size;
            _fillPaint.Color = p.Color.WithAlpha((byte)(p.Alpha * 255f));
            _path.Reset();
            // Notched sakura petal
            _path.MoveTo(0, s * 0.8f);
            _path.CubicTo(s * 0.9f, s * 0.2f, s * 0.85f, -s * 0.75f, s * 0.18f, -s * 0.85f);
            _path.LineTo(0, -s * 0.55f);
            _path.LineTo(-s * 0.18f, -s * 0.85f);
            _path.CubicTo(-s * 0.85f, -s * 0.75f, -s * 0.9f, s * 0.2f, 0, s * 0.8f);
            _path.Close();
            canvas.DrawPath(_path, _fillPaint);
            canvas.Restore();
        }
    }

    private void RenderFireworks(SKCanvas canvas, FireworkRocket[] rockets, FireworkSpark[] sparks)
    {
        for (int i = 0; i < rockets.Length; i++)
        {
            ref readonly var r = ref rockets[i];
            if (!r.Active) continue;
            _glowPaint.Color = new SKColor(255, 240, 185, 220);
            canvas.DrawCircle(r.X, r.Y, 4.5f, _glowPaint);
            _fillPaint.Color = SKColors.White;
            canvas.DrawCircle(r.X, r.Y, 2.5f, _fillPaint);
        }

        for (int i = 0; i < sparks.Length; i++)
        {
            ref readonly var s = ref sparks[i];
            if (!s.Active) continue;

            float lifeRatio = 1f - (s.Life / s.MaxLife);
            if (s.Twinkle && ((int)(s.Life * 24f) % 2 == 0) && lifeRatio < 0.5f)
                continue;

            byte alpha = (byte)Math.Clamp(lifeRatio * 255f, 0, 255);
            _strokePaint.Color = s.Color.WithAlpha((byte)(alpha * 0.75f));
            _strokePaint.StrokeWidth = MathF.Max(1.2f, s.Size * lifeRatio);
            canvas.DrawLine(s.PrevX, s.PrevY, s.X, s.Y, _strokePaint);

            _fillPaint.Color = s.Color.WithAlpha(alpha);
            canvas.DrawCircle(s.X, s.Y, MathF.Max(1f, s.Size * 0.65f * lifeRatio), _fillPaint);
        }
    }

    private void RenderSplashes(SKCanvas canvas, SplashParticle[] splashes)
    {
        for (int i = 0; i < splashes.Length; i++)
        {
            ref readonly var s = ref splashes[i];
            if (!s.Active) continue;
            float fade = 1f - (s.Life / s.MaxLife);
            _fillPaint.Color = s.Color.WithAlpha((byte)(fade * 230f));
            canvas.DrawCircle(s.X, s.Y, s.Size * (0.4f + 0.6f * fade), _fillPaint);
        }
    }

    private void RenderClumps(SKCanvas canvas, FallingSnowClump[] clumps)
    {
        for (int i = 0; i < clumps.Length; i++)
        {
            ref readonly var c = ref clumps[i];
            if (!c.Active) continue;
            float fade = Math.Clamp(1f - (c.Life / c.MaxLife) * 0.6f, 0.2f, 1f);
            byte alpha = (byte)(fade * 245f);

            canvas.Save();
            canvas.Translate(c.X, c.Y);
            canvas.RotateRadians(c.Rotation);
            _fillPaint.Color = c.Color.WithAlpha(alpha);

            if (c.SlabWidth > 1f)
            {
                // Cohesive broken-off snowdrift slab (pillowy curved snow ribbon)
                float hw = c.SlabWidth * 0.5f;
                float hh = MathF.Max(3.2f, c.Radius * 0.85f);
                canvas.DrawRoundRect(new SKRect(-hw, -hh, hw, hh * 0.65f), hh, hh, _fillPaint);
                if (c.IsSnow)
                {
                    _fillPaint.Color = new SKColor(255, 255, 255, alpha);
                    canvas.DrawOval(-hw * 0.35f, -hh * 0.25f, hw * 0.45f, hh * 0.65f, _fillPaint);
                    canvas.DrawOval(hw * 0.25f, -hh * 0.2f, hw * 0.42f, hh * 0.6f, _fillPaint);
                    _strokePaint.StrokeWidth = 1.1f;
                    _strokePaint.Color = new SKColor(198, 226, 250, (byte)(alpha * 0.72f));
                    canvas.DrawRoundRect(new SKRect(-hw, -hh, hw, hh * 0.65f), hh, hh, _strokePaint);
                }
            }
            else
            {
                canvas.DrawOval(0, 0, c.Radius, c.Radius * c.Aspect, _fillPaint);
                if (c.IsSnow)
                {
                    _fillPaint.Color = new SKColor(255, 255, 255, alpha);
                    canvas.DrawCircle(-c.Radius * 0.25f, -c.Radius * 0.2f, c.Radius * 0.55f, _fillPaint);
                    _strokePaint.StrokeWidth = 1.0f;
                    _strokePaint.Color = new SKColor(198, 226, 250, (byte)(alpha * 0.7f));
                    canvas.DrawOval(0, 0, c.Radius, c.Radius * c.Aspect, _strokePaint);
                }
            }
            canvas.Restore();
        }
    }

    private void RenderFloatingEffects(SKCanvas canvas, FloatingEffectParticle[] effects)
    {
        for (int i = 0; i < effects.Length; i++)
        {
            ref readonly var e = ref effects[i];
            if (!e.Active) continue;
            float fade = 1f - (e.Life / e.MaxLife);
            byte alpha = (byte)(fade * 255f);

            switch (e.Kind)
            {
                case 0: // Heart
                    DrawHeart(canvas, e.X, e.Y, e.Size, e.Color.WithAlpha(alpha));
                    break;
                case 1: // Sparkle
                    _fillPaint.Color = e.Color.WithAlpha(alpha);
                    canvas.DrawCircle(e.X, e.Y, e.Size * fade, _fillPaint);
                    break;
                case 2: // Zzz
                    _textPaint.Color = e.Color.WithAlpha(alpha);
                    _textPaint.TextSize = 11f + e.Life * 4f;
                    canvas.DrawText("Z", e.X, e.Y, _textPaint);
                    break;
                case 3: // Confetti
                    _fillPaint.Color = e.Color.WithAlpha(alpha);
                    canvas.Save();
                    canvas.Translate(e.X, e.Y);
                    canvas.RotateDegrees(e.Life * 280f);
                    canvas.DrawRect(-e.Size * 0.5f, -e.Size * 0.3f, e.Size, e.Size * 0.6f, _fillPaint);
                    canvas.Restore();
                    break;
            }
        }
    }

    private void DrawHeart(SKCanvas canvas, float cx, float cy, float size, SKColor color)
    {
        _fillPaint.Color = color;
        _path.Reset();
        float s = size * 0.5f;
        _path.MoveTo(cx, cy + s * 0.8f);
        _path.CubicTo(cx - s * 1.4f, cy - s * 0.2f, cx - s * 0.8f, cy - s * 1.3f, cx, cy - s * 0.45f);
        _path.CubicTo(cx + s * 0.8f, cy - s * 1.3f, cx + s * 1.4f, cy - s * 0.2f, cx, cy + s * 0.8f);
        _path.Close();
        canvas.DrawPath(_path, _fillPaint);
    }

    public void Dispose()
    {
        _fillPaint.Dispose();
        _strokePaint.Dispose();
        _glowPaint.Dispose();
        _textPaint.Dispose();
        _path.Dispose();
    }
}
