using SkiaSharp;
using Solstice.Core.Models;
using Solstice.Core.Services;

namespace Solstice.Engine.Rendering;

/// <summary>
/// Generates original high-resolution (1920x1080) seasonal wallpapers using SkiaSharp
/// so the built-in Wallpaper Gallery works offline out-of-the-box with zero external dependencies.
/// </summary>
public sealed class WallpaperGenerator
{
    private record BuiltInSpec(string Id, string Title, string Category, string Description, Action<SKCanvas, int, int> Paint);

    private readonly List<BuiltInSpec> _specs;

    public WallpaperGenerator()
    {
        _specs = new List<BuiltInSpec>
        {
            new("winter_aurora", "Nordic Aurora Pines", "Winter", "Shimmering northern lights above snow-dusted alpine peaks.", PaintWinterAurora),
            new("winter_twilight", "Frostveil Moonrise", "Winter", "Deep cobalt winter twilight with moonlit mountain ridges.", PaintWinterTwilight),
            new("rain_neon_dusk", "Monsoon Dusk Reflections", "Rainy", "Moody indigo rain clouds over tranquil misty hills.", PaintRainyDusk),
            new("rain_mist_lake", "Silver Rain Sanctuary", "Rainy", "Soft slate skies and calm rain-swept waters.", PaintRainyLake),
            new("autumn_ember", "Amber Valley Sunset", "Autumn", "Golden-hour sunset across crimson and amber hills.", PaintAutumnSunset),
            new("autumn_maple", "Crimson Ridge Morning", "Autumn", "Crisp autumn sky framed by warm copper ridges.", PaintAutumnRidge),
            new("spring_sakura", "Sakura Dawn Horizon", "Spring", "Pastel cherry blossom dawn with drifting pink clouds.", PaintSpringSakura),
            new("spring_meadow", "Blossom Breeze Valley", "Spring", "Fresh spring sky above sunlit emerald hills.", PaintSpringMeadow),
            new("christmas_eve", "Starlit Christmas Eve", "Christmas", "Festive midnight sky with golden starlight and snow-laden pines.", PaintChristmasEve),
            new("christmas_hearth", "Winter Lantern Glow", "Christmas", "Warm burgundy and gold holiday horizon.", PaintChristmasGlow)
        };
    }

    public List<WallpaperItem> EnsureBuiltInWallpapers(WallpaperState state)
    {
        AppPaths.EnsureDirectories();
        var items = new List<WallpaperItem>();

        foreach (var spec in _specs)
        {
            string path = Path.Combine(AppPaths.WallpaperCacheDir, $"{spec.Id}.png");
            if (!File.Exists(path))
            {
                GeneratePng(path, 1920, 1080, spec.Paint);
            }

            items.Add(new WallpaperItem
            {
                Id = spec.Id,
                Title = spec.Title,
                Category = spec.Category,
                Description = spec.Description,
                FilePath = path,
                IsCustom = false,
                IsFavorite = state.FavoriteIds.Contains(spec.Id)
            });
        }

        foreach (var custom in state.CustomWallpapers)
        {
            if (File.Exists(custom.FilePath))
            {
                items.Add(new WallpaperItem
                {
                    Id = custom.Id,
                    Title = custom.Title,
                    Category = custom.Category,
                    Description = "Imported custom wallpaper",
                    FilePath = custom.FilePath,
                    IsCustom = true,
                    IsFavorite = state.FavoriteIds.Contains(custom.Id)
                });
            }
        }

        return items;
    }

    private static void GeneratePng(string path, int w, int h, Action<SKCanvas, int, int> draw)
    {
        try
        {
            using var surface = SKSurface.Create(new SKImageInfo(w, h, SKColorType.Bgra8888, SKAlphaType.Premul));
            var canvas = surface.Canvas;
            canvas.Clear(SKColors.Black);
            draw(canvas, w, h);

            using var image = surface.Snapshot();
            using var data = image.Encode(SKEncodedImageFormat.Png, 92);
            using var fs = File.OpenWrite(path);
            data.SaveTo(fs);
        }
        catch (Exception ex)
        {
            AppLogger.Error($"Failed to generate wallpaper '{path}'", ex);
        }
    }

    private static void DrawSkyGradient(SKCanvas c, int w, int h, SKColor top, SKColor mid, SKColor bottom)
    {
        using var paint = new SKPaint
        {
            Shader = SKShader.CreateLinearGradient(
                new SKPoint(0, 0), new SKPoint(0, h),
                new[] { top, mid, bottom }, new[] { 0f, 0.55f, 1f }, SKShaderTileMode.Clamp)
        };
        c.DrawRect(0, 0, w, h, paint);
    }

    private static void DrawStars(SKCanvas c, int w, int h, int seed, int count)
    {
        var rng = new Random(seed);
        using var paint = new SKPaint { IsAntialias = true };
        for (int i = 0; i < count; i++)
        {
            float x = (float)rng.NextDouble() * w;
            float y = (float)rng.NextDouble() * h * 0.62f;
            float r = 0.8f + (float)rng.NextDouble() * 2.2f;
            paint.Color = new SKColor(255, 255, 255, (byte)rng.Next(90, 240));
            c.DrawCircle(x, y, r, paint);
        }
    }

    private static void DrawMountainLayer(SKCanvas c, int w, int h, float baseY, float amp, int seed, SKColor color)
    {
        var rng = new Random(seed);
        using var path = new SKPath();
        path.MoveTo(0, h);
        path.LineTo(0, baseY);
        int steps = 14;
        for (int i = 1; i <= steps; i++)
        {
            float x = w * (i / (float)steps);
            float y = baseY - (float)rng.NextDouble() * amp + MathF.Sin(i * 0.9f) * amp * 0.35f;
            path.LineTo(x, y);
        }
        path.LineTo(w, h);
        path.Close();
        using var paint = new SKPaint { IsAntialias = true, Color = color };
        c.DrawPath(path, paint);
    }

    private static void PaintWinterAurora(SKCanvas c, int w, int h)
    {
        DrawSkyGradient(c, w, h, new(8, 16, 36), new(18, 44, 72), new(32, 74, 96));
        DrawStars(c, w, h, 101, 180);

        // Aurora ribbons
        using var blur = new SKPaint { IsAntialias = true, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 45f) };
        blur.Color = new SKColor(68, 242, 184, 95);
        c.DrawOval(w * 0.38f, h * 0.28f, w * 0.42f, h * 0.11f, blur);
        blur.Color = new SKColor(92, 178, 255, 85);
        c.DrawOval(w * 0.65f, h * 0.22f, w * 0.38f, h * 0.12f, blur);

        DrawMountainLayer(c, w, h, h * 0.72f, 210f, 11, new(24, 48, 74));
        DrawMountainLayer(c, w, h, h * 0.82f, 150f, 22, new(16, 32, 54));
        DrawMountainLayer(c, w, h, h * 0.91f, 80f, 33, new(226, 240, 252));
    }

    private static void PaintWinterTwilight(SKCanvas c, int w, int h)
    {
        DrawSkyGradient(c, w, h, new(14, 22, 52), new(38, 62, 116), new(118, 158, 206));
        DrawStars(c, w, h, 202, 140);
        using var moonGlow = new SKPaint { IsAntialias = true, Color = new(225, 240, 255, 110), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 40f) };
        c.DrawCircle(w * 0.78f, h * 0.22f, 95f, moonGlow);
        using var moon = new SKPaint { IsAntialias = true, Color = new(248, 252, 255) };
        c.DrawCircle(w * 0.78f, h * 0.22f, 52f, moon);
        DrawMountainLayer(c, w, h, h * 0.70f, 240f, 44, new(36, 56, 94));
        DrawMountainLayer(c, w, h, h * 0.84f, 140f, 55, new(20, 34, 62));
    }

    private static void PaintRainyDusk(SKCanvas c, int w, int h)
    {
        DrawSkyGradient(c, w, h, new(22, 30, 46), new(44, 58, 82), new(78, 98, 122));
        DrawMountainLayer(c, w, h, h * 0.68f, 190f, 66, new(34, 46, 66));
        DrawMountainLayer(c, w, h, h * 0.80f, 120f, 77, new(24, 34, 50));
    }

    private static void PaintRainyLake(SKCanvas c, int w, int h)
    {
        DrawSkyGradient(c, w, h, new(34, 48, 62), new(68, 92, 110), new(118, 142, 156));
        DrawMountainLayer(c, w, h, h * 0.64f, 180f, 88, new(48, 66, 82));
        using var water = new SKPaint
        {
            Shader = SKShader.CreateLinearGradient(new(0, h * 0.68f), new(0, h),
                new[] { new SKColor(52, 74, 92), new SKColor(24, 38, 52) }, SKShaderTileMode.Clamp)
        };
        c.DrawRect(0, h * 0.68f, w, h * 0.32f, water);
    }

    private static void PaintAutumnSunset(SKCanvas c, int w, int h)
    {
        DrawSkyGradient(c, w, h, new(48, 24, 54), new(184, 72, 48), new(248, 178, 86));
        using var sun = new SKPaint { IsAntialias = true, Color = new(255, 232, 165, 220) };
        c.DrawCircle(w * 0.52f, h * 0.56f, 110f, sun);
        DrawMountainLayer(c, w, h, h * 0.72f, 180f, 99, new(118, 44, 32));
        DrawMountainLayer(c, w, h, h * 0.83f, 130f, 110, new(72, 26, 22));
    }

    private static void PaintAutumnRidge(SKCanvas c, int w, int h)
    {
        DrawSkyGradient(c, w, h, new(62, 86, 124), new(188, 132, 92), new(242, 198, 136));
        DrawMountainLayer(c, w, h, h * 0.69f, 200f, 121, new(162, 78, 36));
        DrawMountainLayer(c, w, h, h * 0.82f, 140f, 132, new(104, 44, 22));
    }

    private static void PaintSpringSakura(SKCanvas c, int w, int h)
    {
        DrawSkyGradient(c, w, h, new(96, 128, 196), new(226, 178, 204), new(255, 226, 234));
        using var sun = new SKPaint { IsAntialias = true, Color = new(255, 248, 240, 210) };
        c.DrawCircle(w * 0.30f, h * 0.34f, 88f, sun);
        DrawMountainLayer(c, w, h, h * 0.73f, 170f, 143, new(178, 136, 168));
        DrawMountainLayer(c, w, h, h * 0.84f, 120f, 154, new(126, 92, 124));
    }

    private static void PaintSpringMeadow(SKCanvas c, int w, int h)
    {
        DrawSkyGradient(c, w, h, new(72, 148, 222), new(158, 212, 244), new(232, 246, 238));
        DrawMountainLayer(c, w, h, h * 0.72f, 150f, 165, new(88, 164, 118));
        DrawMountainLayer(c, w, h, h * 0.83f, 110f, 176, new(56, 124, 84));
    }

    private static void PaintChristmasEve(SKCanvas c, int w, int h)
    {
        DrawSkyGradient(c, w, h, new(10, 18, 44), new(20, 42, 86), new(36, 72, 116));
        DrawStars(c, w, h, 303, 220);
        // Bright North Star
        using var glow = new SKPaint { IsAntialias = true, Color = new(255, 232, 130, 150), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 32f) };
        c.DrawCircle(w * 0.5f, h * 0.20f, 54f, glow);
        using var star = new SKPaint { IsAntialias = true, Color = new(255, 248, 200) };
        c.DrawCircle(w * 0.5f, h * 0.20f, 12f, star);
        DrawMountainLayer(c, w, h, h * 0.74f, 180f, 187, new(18, 52, 56));
        DrawMountainLayer(c, w, h, h * 0.86f, 110f, 198, new(14, 36, 44));
    }

    private static void PaintChristmasGlow(SKCanvas c, int w, int h)
    {
        DrawSkyGradient(c, w, h, new(46, 12, 24), new(118, 26, 38), new(218, 148, 62));
        DrawStars(c, w, h, 404, 120);
        DrawMountainLayer(c, w, h, h * 0.75f, 160f, 209, new(56, 18, 28));
        DrawMountainLayer(c, w, h, h * 0.86f, 100f, 220, new(34, 12, 20));
    }
}
