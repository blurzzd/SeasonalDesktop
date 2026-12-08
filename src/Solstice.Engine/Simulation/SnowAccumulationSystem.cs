using SkiaSharp;
using Solstice.Core.Models;

namespace Solstice.Engine.Simulation;

public sealed class SurfaceAccumulationTrack
{
    public nint Hwnd;
    public bool IsTaskbar;
    public float Left;
    public float Top;
    public float Right;
    public float[] Heights; // Height per 8px horizontal bucket
    public WeatherEffectType Kind;
    public SKColor[] BucketColors;
    public int StaleFrames;
    public float SlideCarry;

    public SurfaceAccumulationTrack(nint hwnd, bool isTaskbar, float left, float top, float right, WeatherEffectType kind)
    {
        Hwnd = hwnd;
        IsTaskbar = isTaskbar;
        Left = left;
        Top = top;
        Right = right;
        Kind = kind;
        int buckets = Math.Max(4, (int)MathF.Ceiling((right - left) / 8f));
        Heights = new float[buckets];
        BucketColors = new SKColor[buckets];
    }

    public float AverageHeight()
    {
        if (Heights.Length == 0) return 0f;
        float sum = 0f;
        for (int i = 0; i < Heights.Length; i++) sum += Heights[i];
        return sum / Heights.Length;
    }
}

/// <summary>
/// Manages snow, autumn leaf, and cherry blossom accumulation along desktop windows and the Windows 11 taskbar,
/// including world-anchored window resizing, cohesive snow-slab edge spill physics, inertia sliding, and gentle cursor brushing.
/// </summary>
public sealed class SnowAccumulationSystem
{
    private const float BucketWidth = 8f;
    private readonly Dictionary<nint, SurfaceAccumulationTrack> _tracks = new();

    public IReadOnlyCollection<SurfaceAccumulationTrack> Tracks => _tracks.Values;

    public float TaskbarAverageSnowDepth
    {
        get
        {
            foreach (var t in _tracks.Values)
            {
                if (t.IsTaskbar && t.Kind == WeatherEffectType.WinterSnow)
                    return t.AverageHeight();
            }
            return 0f;
        }
    }

    public void Clear() => _tracks.Clear();

    public void SyncSurfaces(
        IReadOnlyList<SurfaceRect> surfaces,
        WeatherEffectType activeEffect,
        bool meltingEnabled,
        ParticlePool pool,
        float dt)
    {
        foreach (var t in _tracks.Values)
        {
            if (!t.IsTaskbar)
                t.StaleFrames++;
        }

        foreach (var surf in surfaces)
        {
            if (!_tracks.TryGetValue(surf.Hwnd, out var track))
            {
                track = new SurfaceAccumulationTrack(surf.Hwnd, surf.IsTaskbar, surf.Left, surf.Top, surf.Right, activeEffect);
                _tracks[surf.Hwnd] = track;
            }

            track.StaleFrames = 0;

            if (!surf.IsTaskbar)
            {
                bool isSnow = track.Kind == WeatherEffectType.WinterSnow;
                float oldWidth = track.Right - track.Left;
                float newWidth = surf.Right - surf.Left;
                bool widthChanged = MathF.Abs(newWidth - oldWidth) > 3f;

                if (widthChanged)
                {
                    HandleWorldAnchoredResize(track, surf, isSnow, pool);
                }
                else
                {
                    float absVx = MathF.Abs(surf.VelocityX);
                    float moveSpeed = MathF.Sqrt(surf.VelocityX * surf.VelocityX + surf.VelocityY * surf.VelocityY);

                    // 1. Horizontal inertia: snowdrift visibly slides opposite to window motion and spills cohesive slabs off the trailing edge
                    if (absVx > 18f)
                    {
                        track.SlideCarry += (-surf.VelocityX * 0.58f * dt) / BucketWidth;
                        int shift = (int)MathF.Truncate(track.SlideCarry);
                        if (shift != 0)
                        {
                            track.SlideCarry -= shift;
                            ShiftAndSpillTrack(track, shift, surf.VelocityX, surf.VelocityY, pool);
                        }
                    }

                    // 2. Framerate-independent smooth snow cascade whenever moving window
                    if (moveSpeed > 35f)
                    {
                        float intensity = Math.Clamp((moveSpeed - 25f) / 250f, 0.28f, 2.8f);
                        ShedClumpsSmoothly(track, intensity, dt, -surf.VelocityX * 0.22f, Math.Clamp(-surf.VelocityY * 0.18f, -65f, 25f), pool);
                    }
                }
            }
            else
            {
                int needed = Math.Max(4, (int)MathF.Ceiling(surf.Width / BucketWidth));
                if (Math.Abs(needed - track.Heights.Length) > 2)
                {
                    var newHeights = new float[needed];
                    var newColors = new SKColor[needed];
                    int copy = Math.Min(needed, track.Heights.Length);
                    Array.Copy(track.Heights, newHeights, copy);
                    Array.Copy(track.BucketColors, newColors, copy);
                    track.Heights = newHeights;
                    track.BucketColors = newColors;
                }
            }

            track.Left = surf.Left;
            track.Top = surf.Top;
            track.Right = surf.Right;
        }

        // Remove closed/minimized windows after generous hysteresis (24 frames)
        var toRemove = new List<nint>();
        foreach (var kv in _tracks)
        {
            var track = kv.Value;
            if (!track.IsTaskbar && track.StaleFrames > 24)
            {
                ShedSlabsFromRange(track, 0, track.Heights.Length, 0f, -15f, track.Kind == WeatherEffectType.WinterSnow, pool);
                toRemove.Add(kv.Key);
                continue;
            }

            bool mismatchEffect = track.Kind != activeEffect;
            float meltRate = mismatchEffect ? 4.5f : (meltingEnabled ? 0.035f : 0f);
            if (track.Kind == WeatherEffectType.SpringBlossoms)
                meltRate = Math.Max(meltRate, 0.35f);

            if (meltRate > 0f)
            {
                for (int i = 0; i < track.Heights.Length; i++)
                {
                    if (track.Heights[i] > 0f)
                        track.Heights[i] = MathF.Max(0f, track.Heights[i] - meltRate * dt);
                }
            }

            if (mismatchEffect && track.AverageHeight() < 0.2f)
            {
                track.Kind = activeEffect;
            }
        }

        foreach (var id in toRemove)
            _tracks.Remove(id);
    }

    /// <summary>
    /// Resizes a window's snow array in world space:
    /// - Making the window BIGGER preserves existing snow in its exact world X position, leaving newly expanded areas bare until snow falls there.
    /// - Making the window SMALLER breaks overhanging snow into cohesive sliding/tipping slabs that fly &amp; tumble off the shrinking edge.
    /// </summary>
    private static void HandleWorldAnchoredResize(SurfaceAccumulationTrack track, SurfaceRect surf, bool isSnow, ParticlePool pool)
    {
        int newLen = Math.Max(4, (int)MathF.Ceiling(surf.Width / BucketWidth));
        var newHeights = new float[newLen];
        var newColors = new SKColor[newLen];

        int oldLen = track.Heights.Length;
        float offsetBucketsF = (track.Left - surf.Left) / BucketWidth;
        int offsetBuckets = (int)MathF.Round(offsetBucketsF);

        int spillLeftEnd = 0;
        int spillRightStart = oldLen;

        for (int oldIdx = 0; oldIdx < oldLen; oldIdx++)
        {
            int newIdx = oldIdx + offsetBuckets;
            if (newIdx >= 0 && newIdx < newLen)
            {
                newHeights[newIdx] = track.Heights[oldIdx];
                newColors[newIdx] = track.BucketColors[oldIdx];
            }
            else if (newIdx < 0)
            {
                spillLeftEnd = Math.Max(spillLeftEnd, oldIdx + 1);
            }
            else
            {
                spillRightStart = Math.Min(spillRightStart, oldIdx);
            }
        }

        // Spill overhanging snow on the left edge as cohesive tipping snow slabs!
        if (spillLeftEnd > 0)
        {
            ShedSlabsFromRange(track, 0, spillLeftEnd, -75f, -25f, isSnow, pool);
        }

        // Spill overhanging snow on the right edge as cohesive tipping snow slabs!
        if (spillRightStart < oldLen)
        {
            ShedSlabsFromRange(track, spillRightStart, oldLen, 75f, -25f, isSnow, pool);
        }

        track.Heights = newHeights;
        track.BucketColors = newColors;
    }

    /// <summary>
    /// Groups adjacent overhanging snow buckets into realistic cohesive slabs that tip, slide, and fly off the edge.
    /// </summary>
    private static void ShedSlabsFromRange(
        SurfaceAccumulationTrack track, int startIdx, int endIdx, float outwardVx, float upwardVy, bool isSnow, ParticlePool pool)
    {
        startIdx = Math.Clamp(startIdx, 0, track.Heights.Length);
        endIdx = Math.Clamp(endIdx, 0, track.Heights.Length);

        int i = startIdx;
        while (i < endIdx)
        {
            if (track.Heights[i] <= 0.5f)
            {
                i++;
                continue;
            }

            // Group 2 to 5 contiguous buckets into a single realistic snow slab!
            int chunkEnd = i;
            float sumH = 0f;
            int maxSpan = 2 + Random.Shared.Next(0, 4);
            while (chunkEnd < endIdx && (chunkEnd - i) < maxSpan && track.Heights[chunkEnd] > 0.5f)
            {
                sumH += track.Heights[chunkEnd];
                chunkEnd++;
            }

            int span = chunkEnd - i;
            float avgH = sumH / span;
            float slabWidth = Math.Max(10f, span * BucketWidth);
            float centerX = track.Left + (i + span * 0.5f) * BucketWidth;
            float centerY = track.Top - avgH * 0.5f;
            var col = isSnow
                ? SKColors.White
                : (track.BucketColors[i].Alpha > 0 ? track.BucketColors[i] : new SKColor(225, 130, 45));

            SpawnSlab(
                pool,
                centerX,
                centerY,
                outwardVx * (0.75f + Random.Shared.NextSingle() * 0.65f) + (Random.Shared.NextSingle() - 0.5f) * 35f,
                upwardVy - Random.Shared.NextSingle() * 28f,
                Math.Clamp(avgH * 0.6f + 2.5f, 3.2f, 9.5f),
                slabWidth,
                outwardVx >= 0 ? (2.2f + Random.Shared.NextSingle() * 3.0f) : -(2.2f + Random.Shared.NextSingle() * 3.0f),
                isSnow,
                col);

            // Also puff a couple of loose snowflakes off the fracture seam
            for (int p = 0; p < 2; p++)
            {
                int sIdx = pool.AllocateSplash();
                if (sIdx < 0) break;
                pool.Splashes[sIdx] = new SplashParticle
                {
                    Active = true,
                    X = centerX + (Random.Shared.NextSingle() - 0.5f) * slabWidth * 0.5f,
                    Y = centerY,
                    Vx = outwardVx * 0.6f + (Random.Shared.NextSingle() - 0.5f) * 65f,
                    Vy = upwardVy - Random.Shared.NextSingle() * 40f,
                    Size = 2.0f + Random.Shared.NextSingle() * 1.8f,
                    Life = 0f,
                    MaxLife = 0.65f,
                    Color = col
                };
            }

            i = chunkEnd;
        }
    }

    public bool TryDeposit(float x, float y, WeatherEffectType kind, float amount, SKColor color, float maxHeight)
    {
        foreach (var track in _tracks.Values)
        {
            // Slightly inset deposition from rounded window corners so snow naturally tapers at the ends
            float inset = track.IsTaskbar ? 0f : 6f;
            if (x < track.Left + inset || x > track.Right - inset)
                continue;

            int bucket = Math.Clamp((int)((x - track.Left) / BucketWidth), 0, track.Heights.Length - 1);
            float surfaceY = track.Top - track.Heights[bucket];

            if (y >= surfaceY - 4f && y <= track.Top + 10f)
            {
                if (track.AverageHeight() < 0.2f)
                    track.Kind = kind;

                if (track.Kind == kind)
                {
                    // Gentle height taper on the outermost 2 buckets of non-taskbar windows
                    float edgeFactor = 1f;
                    if (!track.IsTaskbar && track.Heights.Length >= 6)
                    {
                        int distFromEdge = Math.Min(bucket, track.Heights.Length - 1 - bucket);
                        if (distFromEdge == 0) edgeFactor = 0.25f;
                        else if (distFromEdge == 1) edgeFactor = 0.65f;
                    }

                    float localMax = maxHeight * edgeFactor;
                    track.Heights[bucket] = MathF.Min(localMax, track.Heights[bucket] + amount * edgeFactor);
                    track.BucketColors[bucket] = color;

                    if (bucket > 0)
                        track.Heights[bucket - 1] = MathF.Min(maxHeight, track.Heights[bucket - 1] + amount * 0.5f * edgeFactor);
                    if (bucket < track.Heights.Length - 1)
                        track.Heights[bucket + 1] = MathF.Min(maxHeight, track.Heights[bucket + 1] + amount * 0.5f * edgeFactor);
                }
                return true;
            }
        }
        return false;
    }

    public bool TryDepositOnTaskbar(float x, float y, WeatherEffectType kind, float amount, SKColor color, float maxHeight)
    {
        foreach (var track in _tracks.Values)
        {
            if (!track.IsTaskbar) continue;
            if (x < track.Left || x > track.Right) continue;
            if (y < track.Top - 22f) continue;

            int bucket = Math.Clamp((int)((x - track.Left) / BucketWidth), 0, track.Heights.Length - 1);
            if (track.AverageHeight() < 0.2f) track.Kind = kind;
            if (track.Kind == kind)
            {
                track.Heights[bucket] = MathF.Min(maxHeight, track.Heights[bucket] + amount);
                if (bucket > 0) track.Heights[bucket - 1] = MathF.Min(maxHeight, track.Heights[bucket - 1] + amount * 0.5f);
                if (bucket < track.Heights.Length - 1) track.Heights[bucket + 1] = MathF.Min(maxHeight, track.Heights[bucket + 1] + amount * 0.5f);
                track.BucketColors[bucket] = color;
            }
            return true;
        }
        return false;
    }

    public void ScatterNearCursor(float mouseX, float mouseY, float mouseVx, float mouseVy, ParticlePool pool)
    {
        float speed = MathF.Sqrt(mouseVx * mouseVx + mouseVy * mouseVy);
        if (speed < 420f) return;

        foreach (var track in _tracks.Values)
        {
            if (mouseX < track.Left - 16f || mouseX > track.Right + 16f) continue;
            if (MathF.Abs(mouseY - (track.Top - 6f)) > 16f) continue;

            int centerBucket = (int)((mouseX - track.Left) / BucketWidth);
            for (int b = Math.Max(0, centerBucket - 3); b <= Math.Min(track.Heights.Length - 1, centerBucket + 3); b++)
            {
                if (track.Heights[b] > 2.0f)
                {
                    float taken = MathF.Min(track.Heights[b] * 0.35f, 1.8f);
                    track.Heights[b] -= taken;

                    float bx = track.Left + b * BucketWidth;
                    float by = track.Top - track.Heights[b] - 2f;
                    SpawnClump(
                        pool, bx, by,
                        mouseVx * 0.22f + (Random.Shared.NextSingle() - 0.5f) * 60f,
                        -55f - Random.Shared.NextSingle() * 75f,
                        3.5f + taken,
                        track.Kind == WeatherEffectType.WinterSnow,
                        track.Kind == WeatherEffectType.WinterSnow ? SKColors.White : (track.BucketColors[b].Alpha > 0 ? track.BucketColors[b] : new SKColor(230, 120, 40)));
                }
            }
        }
    }

    public void ClearTaskbarSnowAt(float x, float radius, float pushDirX, ParticlePool pool)
    {
        foreach (var track in _tracks.Values)
        {
            if (!track.IsTaskbar) continue;
            int minB = Math.Max(0, (int)((x - radius - track.Left) / BucketWidth));
            int maxB = Math.Min(track.Heights.Length - 1, (int)((x + radius - track.Left) / BucketWidth));

            for (int b = minB; b <= maxB; b++)
            {
                if (track.Heights[b] > 0.5f)
                {
                    float cleared = track.Heights[b];
                    track.Heights[b] = 0f;

                    if (cleared > 1.5f && Random.Shared.NextSingle() < 0.7f)
                    {
                        SpawnClump(
                            pool,
                            track.Left + b * BucketWidth,
                            track.Top - 6f,
                            pushDirX * (95f + Random.Shared.NextSingle() * 95f),
                            -95f - Random.Shared.NextSingle() * 85f,
                            3.5f + MathF.Min(cleared * 0.35f, 4.5f),
                            true,
                            SKColors.White);
                    }
                }
            }
        }
    }

    public bool TryScoopSnow(float x, float y)
    {
        foreach (var track in _tracks.Values)
        {
            if (track.Kind != WeatherEffectType.WinterSnow) continue;
            if (x < track.Left || x > track.Right) continue;
            if (MathF.Abs(y - track.Top) > 36f) continue;

            int b = Math.Clamp((int)((x - track.Left) / BucketWidth), 0, track.Heights.Length - 1);
            if (track.Heights[b] >= 3f)
            {
                for (int i = Math.Max(0, b - 2); i <= Math.Min(track.Heights.Length - 1, b + 2); i++)
                    track.Heights[i] = MathF.Max(0f, track.Heights[i] - 3.5f);
                return true;
            }
        }
        return false;
    }

    private static void ShiftAndSpillTrack(SurfaceAccumulationTrack track, int shift, float winVx, float winVy, ParticlePool pool)
    {
        int len = track.Heights.Length;
        bool isSnow = track.Kind == WeatherEffectType.WinterSnow;

        if (shift > 0)
        {
            int steps = Math.Min(shift, len);
            ShedSlabsFromRange(track, len - steps, len, MathF.Abs(winVx) * 0.25f + 55f, -20f, isSnow, pool);
            for (int i = len - 1; i >= steps; i--)
            {
                track.Heights[i] = track.Heights[i - steps];
                track.BucketColors[i] = track.BucketColors[i - steps];
            }
            for (int i = 0; i < steps; i++) track.Heights[i] = 0f;
        }
        else if (shift < 0)
        {
            int steps = Math.Min(-shift, len);
            ShedSlabsFromRange(track, 0, steps, -(MathF.Abs(winVx) * 0.25f + 55f), -20f, isSnow, pool);
            for (int i = 0; i < len - steps; i++)
            {
                track.Heights[i] = track.Heights[i + steps];
                track.BucketColors[i] = track.BucketColors[i + steps];
            }
            for (int i = len - steps; i < len; i++) track.Heights[i] = 0f;
        }
    }

    private static void ShedClumpsSmoothly(SurfaceAccumulationTrack track, float intensity, float dt, float vxBase, float vyBase, ParticlePool pool)
    {
        bool isSnow = track.Kind == WeatherEffectType.WinterSnow;
        float spawnProb = Math.Clamp(intensity * 3.8f * dt, 0.005f, 0.35f);

        for (int i = 0; i < track.Heights.Length; i++)
        {
            if (track.Heights[i] > 0.75f && Random.Shared.NextSingle() < spawnProb)
            {
                float taken = MathF.Min(track.Heights[i], 1.4f + Random.Shared.NextSingle() * 2.2f);
                track.Heights[i] = MathF.Max(0f, track.Heights[i] - taken);

                var col = isSnow
                    ? SKColors.White
                    : (track.BucketColors[i].Alpha > 0 ? track.BucketColors[i] : new SKColor(225, 130, 45));

                SpawnClump(
                    pool,
                    track.Left + i * BucketWidth + (Random.Shared.NextSingle() - 0.5f) * 6f,
                    track.Top - track.Heights[i] - 2f,
                    vxBase + (Random.Shared.NextSingle() - 0.5f) * 70f,
                    vyBase - Random.Shared.NextSingle() * 40f,
                    3.0f + MathF.Min(taken * 1.45f, 5.8f),
                    isSnow,
                    col);
            }
        }
    }

    private static void SpawnSlab(
        ParticlePool pool, float x, float y, float vx, float vy, float radius, float slabWidth, float rotSpeed, bool isSnow, SKColor color)
    {
        int idx = pool.AllocateClump();
        if (idx < 0) return;

        pool.Clumps[idx] = new FallingSnowClump
        {
            Active = true,
            X = x,
            Y = y,
            Vx = vx,
            Vy = vy,
            Radius = radius,
            SlabWidth = slabWidth,
            Aspect = 0.55f,
            Rotation = 0f,
            RotationSpeed = rotSpeed,
            Life = 0f,
            MaxLife = 4.5f,
            BreakTime = 0.28f + Random.Shared.NextSingle() * 0.35f,
            IsSnow = isSnow,
            Color = color
        };
    }

    private static void SpawnClump(ParticlePool pool, float x, float y, float vx, float vy, float radius, bool isSnow, SKColor color)
    {
        int idx = pool.AllocateClump();
        if (idx < 0) return;

        pool.Clumps[idx] = new FallingSnowClump
        {
            Active = true,
            X = x,
            Y = y,
            Vx = vx,
            Vy = vy,
            Radius = radius,
            SlabWidth = 0f,
            Aspect = 0.65f + Random.Shared.NextSingle() * 0.5f,
            Rotation = Random.Shared.NextSingle() * MathF.Tau,
            RotationSpeed = (Random.Shared.NextSingle() - 0.5f) * 6.5f,
            Life = 0f,
            MaxLife = 4.5f,
            BreakTime = 99f,
            IsSnow = isSnow,
            Color = color
        };
    }
}
