using SkiaSharp;

namespace Solstice.Engine.Simulation;

public struct WeatherParticle
{
    public bool Active;
    public float X;
    public float Y;
    public float Vx;
    public float Vy;
    public float Size;
    public float Rotation;
    public float RotationSpeed;
    public float Phase;
    public float Alpha;
    public float Life;
    public float MaxLife;
    public byte Variant; // Shape / leaf type / petal type
    public SKColor Color;
}

public struct SplashParticle
{
    public bool Active;
    public float X;
    public float Y;
    public float Vx;
    public float Vy;
    public float Size;
    public float Life;
    public float MaxLife;
    public SKColor Color;
}

public struct GlassDroplet
{
    public bool Active;
    public float X;
    public float Y;
    public float Vy;
    public float Radius;
    public float Alpha;
    public float WigglePhase;
    public float Life;
    public float MaxLife;
}

public struct FireworkRocket
{
    public bool Active;
    public float X;
    public float Y;
    public float Vx;
    public float Vy;
    public float TargetY;
    public byte Pattern;
    public SKColor PrimaryColor;
    public SKColor SecondaryColor;
}

public struct FireworkSpark
{
    public bool Active;
    public float X;
    public float Y;
    public float PrevX;
    public float PrevY;
    public float Vx;
    public float Vy;
    public float Size;
    public float Life;
    public float MaxLife;
    public float Drag;
    public SKColor Color;
    public bool Twinkle;
}

public struct FloatingEffectParticle
{
    public bool Active;
    public float X;
    public float Y;
    public float Vx;
    public float Vy;
    public float Size;
    public float Life;
    public float MaxLife;
    public byte Kind; // 0 = Heart, 1 = Star/Sparkle, 2 = Zzz, 3 = Confetti
    public SKColor Color;
}

public struct FallingSnowClump
{
    public bool Active;
    public float X;
    public float Y;
    public float Vx;
    public float Vy;
    public float Radius;
    public float SlabWidth;   // > 0 for cohesive broken-off snowdrift slabs
    public float Aspect;
    public float Rotation;
    public float RotationSpeed;
    public float Life;
    public float MaxLife;
    public float BreakTime;   // Time at which a large slab fractures mid-air
    public bool IsSnow;
    public SKColor Color;
}

/// <summary>
/// Pre-allocated particle pools to eliminate GC allocations during 60 FPS desktop animation.
/// </summary>
public sealed class ParticlePool
{
    public readonly WeatherParticle[] Weather;
    public readonly SplashParticle[] Splashes;
    public readonly GlassDroplet[] Droplets;
    public readonly FireworkRocket[] Rockets;
    public readonly FireworkSpark[] Sparks;
    public readonly FloatingEffectParticle[] Effects;
    public readonly FallingSnowClump[] Clumps;

    public int ActiveWeatherCount { get; set; }

    public ParticlePool(
        int maxWeather = 900,
        int maxSplashes = 320,
        int maxDroplets = 90,
        int maxRockets = 16,
        int maxSparks = 900,
        int maxEffects = 120,
        int maxClumps = 280)
    {
        Weather = new WeatherParticle[maxWeather];
        Splashes = new SplashParticle[maxSplashes];
        Droplets = new GlassDroplet[maxDroplets];
        Rockets = new FireworkRocket[maxRockets];
        Sparks = new FireworkSpark[maxSparks];
        Effects = new FloatingEffectParticle[maxEffects];
        Clumps = new FallingSnowClump[maxClumps];
    }

    public void ClearAll()
    {
        Array.Clear(Weather);
        Array.Clear(Splashes);
        Array.Clear(Droplets);
        Array.Clear(Rockets);
        Array.Clear(Sparks);
        Array.Clear(Effects);
        Array.Clear(Clumps);
        ActiveWeatherCount = 0;
    }

    public int AllocateClump()
    {
        for (int i = 0; i < Clumps.Length; i++)
        {
            if (!Clumps[i].Active) return i;
        }
        return -1;
    }

    public int AllocateWeather(int limit)
    {
        int cap = Math.Min(limit, Weather.Length);
        for (int i = 0; i < cap; i++)
        {
            if (!Weather[i].Active) return i;
        }
        return -1;
    }

    public int AllocateSplash()
    {
        for (int i = 0; i < Splashes.Length; i++)
        {
            if (!Splashes[i].Active) return i;
        }
        return -1;
    }

    public int AllocateDroplet()
    {
        for (int i = 0; i < Droplets.Length; i++)
        {
            if (!Droplets[i].Active) return i;
        }
        return -1;
    }

    public int AllocateRocket()
    {
        for (int i = 0; i < Rockets.Length; i++)
        {
            if (!Rockets[i].Active) return i;
        }
        return -1;
    }

    public int AllocateSpark()
    {
        for (int i = 0; i < Sparks.Length; i++)
        {
            if (!Sparks[i].Active) return i;
        }
        return -1;
    }

    public int AllocateEffect()
    {
        for (int i = 0; i < Effects.Length; i++)
        {
            if (!Effects[i].Active) return i;
        }
        return -1;
    }

    public void SpawnHeart(float x, float y)
    {
        int idx = AllocateEffect();
        if (idx < 0) return;
        Effects[idx] = new FloatingEffectParticle
        {
            Active = true,
            X = x,
            Y = y,
            Vx = (Random.Shared.NextSingle() - 0.5f) * 24f,
            Vy = -35f - Random.Shared.NextSingle() * 25f,
            Size = 9f + Random.Shared.NextSingle() * 5f,
            Life = 0f,
            MaxLife = 1.4f,
            Kind = 0,
            Color = new SKColor(255, 92, 138)
        };
    }

    public void SpawnSparkle(float x, float y, SKColor color)
    {
        int idx = AllocateEffect();
        if (idx < 0) return;
        float angle = Random.Shared.NextSingle() * MathF.Tau;
        float speed = 25f + Random.Shared.NextSingle() * 75f;
        Effects[idx] = new FloatingEffectParticle
        {
            Active = true,
            X = x,
            Y = y,
            Vx = MathF.Cos(angle) * speed,
            Vy = MathF.Sin(angle) * speed - 20f,
            Size = 4f + Random.Shared.NextSingle() * 4f,
            Life = 0f,
            MaxLife = 0.85f + Random.Shared.NextSingle() * 0.4f,
            Kind = 1,
            Color = color
        };
    }

    public void SpawnZzz(float x, float y)
    {
        int idx = AllocateEffect();
        if (idx < 0) return;
        Effects[idx] = new FloatingEffectParticle
        {
            Active = true,
            X = x,
            Y = y,
            Vx = 8f,
            Vy = -18f,
            Size = 11f,
            Life = 0f,
            MaxLife = 2.0f,
            Kind = 2,
            Color = new SKColor(220, 235, 255)
        };
    }

    public void SpawnConfettiBurst(float x, float y, int count = 24)
    {
        SKColor[] palette =
        {
            new(255, 89, 94), new(255, 202, 58), new(138, 201, 38),
            new(25, 130, 196), new(199, 125, 255)
        };
        for (int i = 0; i < count; i++)
        {
            int idx = AllocateEffect();
            if (idx < 0) break;
            float angle = -MathF.PI * Random.Shared.NextSingle();
            float speed = 70f + Random.Shared.NextSingle() * 140f;
            Effects[idx] = new FloatingEffectParticle
            {
                Active = true,
                X = x,
                Y = y,
                Vx = MathF.Cos(angle) * speed,
                Vy = MathF.Sin(angle) * speed - 40f,
                Size = 5f + Random.Shared.NextSingle() * 4f,
                Life = 0f,
                MaxLife = 1.6f + Random.Shared.NextSingle() * 0.8f,
                Kind = 3,
                Color = palette[Random.Shared.Next(palette.Length)]
            };
        }
    }
}
