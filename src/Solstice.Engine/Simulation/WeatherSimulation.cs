using SkiaSharp;
using Solstice.Core.Models;

namespace Solstice.Engine.Simulation;

/// <summary>
/// Simulates all five independent desktop weather effects:
/// Winter Snow, Rain/Monsoon, Autumn Leaves, Spring Cherry Blossoms, and Fireworks.
/// </summary>
public sealed class WeatherSimulation
{
    public ParticlePool Pool { get; } = new();
    public SnowAccumulationSystem Accumulation { get; } = new();

    public float LightningFlashAlpha { get; private set; }
    private float _lightningCooldown = 8f;
    private float _fireworkCooldown = 2f;
    private float _spawnCarry;
    private float _time;

    public event Action? ThunderTriggered;
    public event Action? FireworkExploded;
    public event Action? FireworkLaunched;

    public void Update(
        float dt,
        float width,
        float height,
        AppSettings settings,
        IReadOnlyList<SurfaceRect> surfaces,
        float mouseX,
        float mouseY,
        float mouseVx,
        float mouseVy,
        float qualityScale)
    {
        _time += dt;
        if (LightningFlashAlpha > 0f)
            LightningFlashAlpha = MathF.Max(0f, LightningFlashAlpha - dt * 2.8f);

        int particleBudget = Math.Clamp((int)(settings.Performance.MaxParticles * qualityScale), 60, Pool.Weather.Length);

        Accumulation.SyncSurfaces(
            surfaces,
            settings.ActiveEffect,
            settings.Snow.MeltingEnabled,
            Pool,
            dt);

        if (settings.ActiveEffect is WeatherEffectType.WinterSnow or WeatherEffectType.AutumnLeaves or WeatherEffectType.SpringBlossoms)
        {
            bool scatter = settings.ActiveEffect switch
            {
                WeatherEffectType.WinterSnow => settings.Snow.InteractiveParticles,
                WeatherEffectType.AutumnLeaves => settings.Autumn.MouseScatterEnabled,
                WeatherEffectType.SpringBlossoms => settings.Spring.MouseScatterEnabled,
                _ => false
            };
            if (scatter)
                Accumulation.ScatterNearCursor(mouseX, mouseY, mouseVx, mouseVy, Pool);
        }

        switch (settings.ActiveEffect)
        {
            case WeatherEffectType.WinterSnow:
                UpdateSnow(dt, width, height, settings.Snow, particleBudget, mouseX, mouseY, mouseVx, mouseVy);
                break;
            case WeatherEffectType.RainMonsoon:
                UpdateRain(dt, width, height, settings.Rain, surfaces, particleBudget);
                break;
            case WeatherEffectType.AutumnLeaves:
                UpdateLeaves(dt, width, height, settings.Autumn, particleBudget, mouseX, mouseY, mouseVx, mouseVy);
                break;
            case WeatherEffectType.SpringBlossoms:
                UpdateBlossoms(dt, width, height, settings.Spring, particleBudget, mouseX, mouseY, mouseVx, mouseVy);
                break;
            case WeatherEffectType.Fireworks:
                UpdateFireworks(dt, width, height, settings.Fireworks);
                break;
        }

        UpdateSplashes(dt, height);
        UpdateClumps(dt, height, settings.Snow.WindSpeed);
        UpdateDroplets(dt, height);
        UpdateFireworkRocketsAndSparks(dt, settings.Fireworks);
        UpdateFloatingEffects(dt);
    }

    public void LaunchFirework(float x, float height, FireworkPattern pattern)
    {
        int idx = Pool.AllocateRocket();
        if (idx < 0) return;

        SKColor[] vibrant =
        {
            new(255, 82, 119), new(255, 209, 102), new(76, 201, 240),
            new(128, 237, 153), new(199, 125, 255), new(255, 145, 77),
            new(255, 245, 157)
        };
        var primary = vibrant[Random.Shared.Next(vibrant.Length)];
        var secondary = vibrant[Random.Shared.Next(vibrant.Length)];

        byte pat = pattern == FireworkPattern.Mixed
            ? (byte)Random.Shared.Next(1, 5)
            : (byte)pattern;

        Pool.Rockets[idx] = new FireworkRocket
        {
            Active = true,
            X = x,
            Y = height - 48f,
            Vx = (Random.Shared.NextSingle() - 0.5f) * 65f,
            Vy = -(460f + Random.Shared.NextSingle() * 210f),
            TargetY = height * (0.14f + Random.Shared.NextSingle() * 0.34f),
            Pattern = pat,
            PrimaryColor = primary,
            SecondaryColor = secondary
        };
        FireworkLaunched?.Invoke();
    }

    private void UpdateSnow(
        float dt, float width, float height, SnowEffectConfig cfg, int budget,
        float mouseX, float mouseY, float mouseVx, float mouseVy)
    {
        float speedMult = Math.Clamp(cfg.AnimationSpeed, 0.25f, 2.5f);
        int targetCount = Math.Clamp((int)(budget * cfg.ParticleDensity * (0.35f + cfg.Intensity * 0.65f)), 25, budget);
        float spawnRate = targetCount * 0.45f * speedMult;
        _spawnCarry += spawnRate * dt;

        while (_spawnCarry >= 1f && Pool.ActiveWeatherCount < targetCount)
        {
            _spawnCarry -= 1f;
            int idx = Pool.AllocateWeather(budget);
            if (idx < 0) break;

            float depth = 0.45f + Random.Shared.NextSingle() * 0.95f;
            Pool.Weather[idx] = new WeatherParticle
            {
                Active = true,
                X = Random.Shared.NextSingle() * (width + 160f) - 80f,
                Y = -12f - Random.Shared.NextSingle() * 40f,
                Vx = cfg.WindSpeed * 120f * depth,
                Vy = (38f + Random.Shared.NextSingle() * 58f) * depth * (0.65f + cfg.Intensity * 0.6f),
                Size = (2.2f + Random.Shared.NextSingle() * 4.8f) * depth,
                Rotation = Random.Shared.NextSingle() * MathF.Tau,
                RotationSpeed = (Random.Shared.NextSingle() - 0.5f) * 1.8f,
                Phase = Random.Shared.NextSingle() * MathF.Tau,
                Alpha = 0.55f + Random.Shared.NextSingle() * 0.45f,
                Variant = (byte)Random.Shared.Next(0, 3),
                Color = SKColors.White
            };
            Pool.ActiveWeatherCount++;
        }

        int active = 0;
        for (int i = 0; i < Pool.Weather.Length; i++)
        {
            ref var p = ref Pool.Weather[i];
            if (!p.Active) continue;

            float sway = MathF.Sin(_time * 1.6f + p.Phase) * 26f;
            float targetVx = cfg.WindSpeed * 140f + sway;
            p.Vx += (targetVx - p.Vx) * MathF.Min(1f, dt * 2.5f);

            if (cfg.InteractiveParticles)
            {
                ApplyMouseSwirl(ref p, mouseX, mouseY, mouseVx, mouseVy, 95f, dt);
            }

            p.X += p.Vx * dt * speedMult;
            p.Y += p.Vy * dt * speedMult;
            p.Rotation += p.RotationSpeed * dt * speedMult;

            if (p.X < -60f) p.X = width + 40f;
            else if (p.X > width + 60f) p.X = -40f;

            if (cfg.AccumulationEnabled &&
                Accumulation.TryDeposit(p.X, p.Y, WeatherEffectType.WinterSnow, 0.32f * cfg.AccumulationRate * (p.Size / 4f), SKColors.White, 22f))
            {
                p.Active = false;
                continue;
            }

            if (p.Y > height + 20f)
            {
                p.Active = false;
                continue;
            }
            active++;
        }
        Pool.ActiveWeatherCount = active;
    }

    private void UpdateRain(
        float dt, float width, float height, RainEffectConfig cfg, IReadOnlyList<SurfaceRect> surfaces, int budget)
    {
        float presetScale = cfg.Preset switch
        {
            RainPreset.Drizzle => 0.45f,
            RainPreset.Heavy => 1.35f,
            _ => 0.9f
        };

        float speedMult = Math.Clamp(cfg.AnimationSpeed, 0.3f, 2.5f);
        int targetCount = Math.Clamp((int)(budget * cfg.ParticleDensity * cfg.Intensity * presetScale), 35, budget);
        _spawnCarry += targetCount * 3.8f * dt * speedMult;

        while (_spawnCarry >= 1f && Pool.ActiveWeatherCount < targetCount)
        {
            _spawnCarry -= 1f;
            int idx = Pool.AllocateWeather(budget);
            if (idx < 0) break;

            float dropSpeed = (520f + Random.Shared.NextSingle() * 340f) * (cfg.Preset == RainPreset.Drizzle ? 0.7f : 1.0f);
            Pool.Weather[idx] = new WeatherParticle
            {
                Active = true,
                X = Random.Shared.NextSingle() * (width + 260f) - 130f,
                Y = -30f - Random.Shared.NextSingle() * 90f,
                Vx = cfg.WindSpeed * 220f,
                Vy = dropSpeed,
                Size = cfg.Preset == RainPreset.Heavy ? 18f + Random.Shared.NextSingle() * 12f : 11f + Random.Shared.NextSingle() * 10f,
                Alpha = 0.25f + Random.Shared.NextSingle() * 0.42f,
                Color = new SKColor(178, 218, 255)
            };
            Pool.ActiveWeatherCount++;
        }

        // Virtual glass droplets sliding down the screen
        if (cfg.GlassDropletsEnabled && Random.Shared.NextSingle() < dt * (3f + cfg.Intensity * 7f * presetScale))
        {
            int dIdx = Pool.AllocateDroplet();
            if (dIdx >= 0)
            {
                Pool.Droplets[dIdx] = new GlassDroplet
                {
                    Active = true,
                    X = Random.Shared.NextSingle() * width,
                    Y = Random.Shared.NextSingle() * height * 0.7f,
                    Vy = 12f + Random.Shared.NextSingle() * 38f,
                    Radius = 2.2f + Random.Shared.NextSingle() * 3.2f,
                    Alpha = 0.5f + Random.Shared.NextSingle() * 0.35f,
                    WigglePhase = Random.Shared.NextSingle() * MathF.Tau,
                    Life = 0f,
                    MaxLife = 4.5f + Random.Shared.NextSingle() * 4f
                };
            }
        }

        // Occasional lightning flash + thunder
        if (cfg.LightningEnabled && cfg.Preset != RainPreset.Drizzle)
        {
            _lightningCooldown -= dt * (cfg.Preset == RainPreset.Heavy ? 1.5f : 0.8f);
            if (_lightningCooldown <= 0f)
            {
                LightningFlashAlpha = 0.55f + Random.Shared.NextSingle() * 0.3f;
                _lightningCooldown = 11f + Random.Shared.NextSingle() * 16f;
                if (cfg.ThunderSoundEnabled)
                    ThunderTriggered?.Invoke();
            }
        }

        int active = 0;
        for (int i = 0; i < Pool.Weather.Length; i++)
        {
            ref var p = ref Pool.Weather[i];
            if (!p.Active) continue;

            p.X += p.Vx * dt * speedMult;
            p.Y += p.Vy * dt * speedMult;

            bool hitSurface = false;
            if (cfg.SplashesEnabled)
            {
                for (int s = 0; s < surfaces.Count; s++)
                {
                    var surf = surfaces[s];
                    if (p.X >= surf.Left && p.X <= surf.Right && p.Y >= surf.Top && p.Y <= surf.Top + 18f)
                    {
                        SpawnRainSplash(p.X, surf.Top);
                        hitSurface = true;
                        break;
                    }
                }
            }

            if (hitSurface || p.Y > height + 30f)
            {
                p.Active = false;
                continue;
            }
            active++;
        }
        Pool.ActiveWeatherCount = active;
    }

    private void UpdateLeaves(
        float dt, float width, float height, AutumnEffectConfig cfg, int budget,
        float mouseX, float mouseY, float mouseVx, float mouseVy)
    {
        float speedMult = Math.Clamp(cfg.AnimationSpeed, 0.25f, 2.5f);
        int targetCount = Math.Clamp((int)(budget * 0.45f * cfg.ParticleDensity * (0.4f + cfg.Intensity * 0.6f)), 18, budget);
        _spawnCarry += targetCount * 0.35f * dt * speedMult;

        SKColor[] palette = cfg.Theme switch
        {
            AutumnTheme.CrimsonMaple => new[] { new SKColor(214, 40, 40), new SKColor(247, 127, 0), new SKColor(180, 35, 24), new SKColor(252, 191, 73) },
            AutumnTheme.ForestAmber => new[] { new SKColor(188, 108, 37), new SKColor(221, 161, 94), new SKColor(158, 71, 28), new SKColor(120, 92, 42) },
            _ => new[] { new SKColor(232, 93, 4), new SKColor(244, 140, 6), new SKColor(250, 163, 7), new SKColor(208, 0, 0), new SKColor(157, 78, 22) }
        };

        while (_spawnCarry >= 1f && Pool.ActiveWeatherCount < targetCount)
        {
            _spawnCarry -= 1f;
            int idx = Pool.AllocateWeather(budget);
            if (idx < 0) break;

            Pool.Weather[idx] = new WeatherParticle
            {
                Active = true,
                X = Random.Shared.NextSingle() * (width + 180f) - 90f,
                Y = -20f - Random.Shared.NextSingle() * 50f,
                Vx = cfg.WindSpeed * 120f,
                Vy = 42f + Random.Shared.NextSingle() * 48f,
                Size = 9f + Random.Shared.NextSingle() * 9f,
                Rotation = Random.Shared.NextSingle() * MathF.Tau,
                RotationSpeed = (Random.Shared.NextSingle() - 0.5f) * 3.2f,
                Phase = Random.Shared.NextSingle() * MathF.Tau,
                Alpha = 0.85f + Random.Shared.NextSingle() * 0.15f,
                Variant = (byte)Random.Shared.Next(0, 3), // Maple, Oak, Birch
                Color = palette[Random.Shared.Next(palette.Length)]
            };
            Pool.ActiveWeatherCount++;
        }

        int active = 0;
        for (int i = 0; i < Pool.Weather.Length; i++)
        {
            ref var p = ref Pool.Weather[i];
            if (!p.Active) continue;

            float gust = MathF.Sin(_time * 1.1f + p.Phase) * 65f;
            float targetVx = cfg.WindSpeed * 165f + gust;
            p.Vx += (targetVx - p.Vx) * MathF.Min(1f, dt * 2.2f);

            if (cfg.MouseScatterEnabled)
                ApplyMouseSwirl(ref p, mouseX, mouseY, mouseVx, mouseVy, 120f, dt);

            p.X += p.Vx * dt * speedMult;
            p.Y += (p.Vy + MathF.Cos(_time * 2.2f + p.Phase) * 14f) * dt * speedMult;
            p.Rotation += p.RotationSpeed * dt * speedMult;

            if (p.X < -80f) p.X = width + 50f;
            else if (p.X > width + 80f) p.X = -50f;

            if (cfg.AccumulationEnabled &&
                Accumulation.TryDeposit(p.X, p.Y, WeatherEffectType.AutumnLeaves, 1.1f, p.Color, 14f))
            {
                p.Active = false;
                continue;
            }

            if (p.Y > height + 30f)
            {
                p.Active = false;
                continue;
            }
            active++;
        }
        Pool.ActiveWeatherCount = active;
    }

    private void UpdateBlossoms(
        float dt, float width, float height, SpringEffectConfig cfg, int budget,
        float mouseX, float mouseY, float mouseVx, float mouseVy)
    {
        float speedMult = Math.Clamp(cfg.AnimationSpeed, 0.25f, 2.5f);
        int targetCount = Math.Clamp((int)(budget * 0.55f * cfg.ParticleDensity * (0.4f + cfg.Intensity * 0.6f)), 20, budget);
        _spawnCarry += targetCount * 0.4f * dt * speedMult;

        SKColor[] palette = cfg.Theme switch
        {
            SpringTheme.WhiteBlossom => new[] { new SKColor(255, 250, 252), new SKColor(255, 232, 240), new SKColor(248, 215, 228) },
            SpringTheme.TwilightPetal => new[] { new SKColor(244, 172, 183), new SKColor(216, 140, 154), new SKColor(255, 202, 212) },
            _ => new[] { new SKColor(255, 183, 197), new SKColor(255, 214, 224), new SKColor(255, 240, 245), new SKColor(249, 152, 176) }
        };

        while (_spawnCarry >= 1f && Pool.ActiveWeatherCount < targetCount)
        {
            _spawnCarry -= 1f;
            int idx = Pool.AllocateWeather(budget);
            if (idx < 0) break;

            Pool.Weather[idx] = new WeatherParticle
            {
                Active = true,
                X = Random.Shared.NextSingle() * (width + 160f) - 80f,
                Y = -16f - Random.Shared.NextSingle() * 40f,
                Vx = cfg.WindSpeed * 110f,
                Vy = 28f + Random.Shared.NextSingle() * 34f,
                Size = 5.5f + Random.Shared.NextSingle() * 5.5f,
                Rotation = Random.Shared.NextSingle() * MathF.Tau,
                RotationSpeed = (Random.Shared.NextSingle() - 0.5f) * 2.6f,
                Phase = Random.Shared.NextSingle() * MathF.Tau,
                Alpha = 0.75f + Random.Shared.NextSingle() * 0.25f,
                Variant = (byte)Random.Shared.Next(0, 2),
                Color = palette[Random.Shared.Next(palette.Length)]
            };
            Pool.ActiveWeatherCount++;
        }

        int active = 0;
        for (int i = 0; i < Pool.Weather.Length; i++)
        {
            ref var p = ref Pool.Weather[i];
            if (!p.Active) continue;

            float breeze = MathF.Sin(_time * 1.4f + p.Phase) * 45f;
            float targetVx = cfg.WindSpeed * 135f + breeze;
            p.Vx += (targetVx - p.Vx) * MathF.Min(1f, dt * 2.0f);

            if (cfg.MouseScatterEnabled)
                ApplyMouseSwirl(ref p, mouseX, mouseY, mouseVx, mouseVy, 110f, dt);

            p.X += p.Vx * dt * speedMult;
            p.Y += (p.Vy + MathF.Sin(_time * 2.0f + p.Phase) * 10f) * dt * speedMult;
            p.Rotation += p.RotationSpeed * dt * speedMult;

            if (p.X < -60f) p.X = width + 40f;
            else if (p.X > width + 60f) p.X = -40f;

            if (cfg.AccumulationEnabled &&
                Accumulation.TryDeposit(p.X, p.Y, WeatherEffectType.SpringBlossoms, 0.55f, p.Color, 8f))
            {
                p.Active = false;
                continue;
            }

            if (p.Y > height + 20f)
            {
                p.Active = false;
                continue;
            }
            active++;
        }
        Pool.ActiveWeatherCount = active;
    }

    private void UpdateFireworks(float dt, float width, float height, FireworksEffectConfig cfg)
    {
        bool shouldAutoLaunch = cfg.AutoLaunchEnabled;
        if (cfg.ScheduledModeEnabled)
        {
            shouldAutoLaunch = DateTime.Now.Hour == cfg.ScheduledHour;
        }

        if (shouldAutoLaunch)
        {
            _fireworkCooldown -= dt * (0.5f + cfg.Intensity);
            if (_fireworkCooldown <= 0f)
            {
                float x = width * (0.12f + Random.Shared.NextSingle() * 0.76f);
                LaunchFirework(x, height, cfg.Pattern);
                float baseInterval = Math.Max(0.8f, cfg.AutoLaunchIntervalSeconds);
                _fireworkCooldown = baseInterval * (0.6f + Random.Shared.NextSingle() * 0.8f);
            }
        }
    }

    private void UpdateFireworkRocketsAndSparks(float dt, FireworksEffectConfig cfg)
    {
        float speedMult = Math.Clamp(cfg.AnimationSpeed, 0.4f, 2.0f);

        for (int i = 0; i < Pool.Rockets.Length; i++)
        {
            ref var r = ref Pool.Rockets[i];
            if (!r.Active) continue;

            r.X += r.Vx * dt * speedMult;
            r.Y += r.Vy * dt * speedMult;
            r.Vy += 190f * dt * speedMult;

            // Rocket trail spark
            if (Random.Shared.NextSingle() < 0.7f)
            {
                int sIdx = Pool.AllocateSpark();
                if (sIdx >= 0)
                {
                    Pool.Sparks[sIdx] = new FireworkSpark
                    {
                        Active = true,
                        X = r.X,
                        Y = r.Y,
                        PrevX = r.X,
                        PrevY = r.Y,
                        Vx = (Random.Shared.NextSingle() - 0.5f) * 28f,
                        Vy = 30f + Random.Shared.NextSingle() * 40f,
                        Size = 2.2f,
                        Life = 0f,
                        MaxLife = 0.35f,
                        Drag = 0.96f,
                        Color = new SKColor(255, 232, 165)
                    };
                }
            }

            if (r.Y <= r.TargetY || r.Vy >= -30f)
            {
                ExplodeRocket(r, cfg);
                r.Active = false;
            }
        }

        for (int i = 0; i < Pool.Sparks.Length; i++)
        {
            ref var s = ref Pool.Sparks[i];
            if (!s.Active) continue;

            s.PrevX = s.X;
            s.PrevY = s.Y;
            s.Vx *= MathF.Pow(s.Drag, dt * 60f);
            s.Vy *= MathF.Pow(s.Drag, dt * 60f);
            s.Vy += 125f * dt * speedMult;
            s.X += s.Vx * dt * speedMult;
            s.Y += s.Vy * dt * speedMult;
            s.Life += dt * speedMult;

            if (s.Life >= s.MaxLife)
                s.Active = false;
        }
    }

    private void ExplodeRocket(FireworkRocket r, FireworksEffectConfig cfg)
    {
        int count = Math.Clamp((int)(45 + cfg.ParticleDensity * 55), 35, 110);
        for (int i = 0; i < count; i++)
        {
            int idx = Pool.AllocateSpark();
            if (idx < 0) break;

            float angle = (i / (float)count) * MathF.Tau + (Random.Shared.NextSingle() - 0.5f) * 0.15f;
            float speed;
            float drag = 0.965f;
            float maxLife = 1.25f + Random.Shared.NextSingle() * 0.7f;

            switch (r.Pattern)
            {
                case 2: // Willow
                    speed = 90f + Random.Shared.NextSingle() * 140f;
                    drag = 0.98f;
                    maxLife = 2.0f + Random.Shared.NextSingle() * 0.6f;
                    break;
                case 3: // Ring
                    speed = 195f + (Random.Shared.NextSingle() - 0.5f) * 18f;
                    break;
                case 4: // Starburst
                    float starMod = (i % 2 == 0) ? 1.0f : 0.48f;
                    speed = 230f * starMod;
                    break;
                default: // Chrysanthemum
                    speed = 65f + Random.Shared.NextSingle() * 190f;
                    break;
            }

            Pool.Sparks[idx] = new FireworkSpark
            {
                Active = true,
                X = r.X,
                Y = r.Y,
                PrevX = r.X,
                PrevY = r.Y,
                Vx = MathF.Cos(angle) * speed,
                Vy = MathF.Sin(angle) * speed,
                Size = 2.2f + Random.Shared.NextSingle() * 2.2f,
                Life = 0f,
                MaxLife = maxLife,
                Drag = drag,
                Color = (i % 3 == 0) ? r.SecondaryColor : r.PrimaryColor,
                Twinkle = r.Pattern == 2 || Random.Shared.NextSingle() < 0.35f
            };
        }
        FireworkExploded?.Invoke();
    }

    private void SpawnRainSplash(float x, float y)
    {
        for (int i = 0; i < 2; i++)
        {
            int idx = Pool.AllocateSplash();
            if (idx < 0) return;
            Pool.Splashes[idx] = new SplashParticle
            {
                Active = true,
                X = x,
                Y = y,
                Vx = (Random.Shared.NextSingle() - 0.5f) * 70f,
                Vy = -35f - Random.Shared.NextSingle() * 55f,
                Size = 1.6f + Random.Shared.NextSingle() * 1.4f,
                Life = 0f,
                MaxLife = 0.25f + Random.Shared.NextSingle() * 0.15f,
                Color = new SKColor(190, 228, 255)
            };
        }
    }

    private void UpdateSplashes(float dt, float height)
    {
        for (int i = 0; i < Pool.Splashes.Length; i++)
        {
            ref var s = ref Pool.Splashes[i];
            if (!s.Active) continue;
            s.Vy += 340f * dt;
            s.X += s.Vx * dt;
            s.Y += s.Vy * dt;
            s.Life += dt;
            if (s.Life >= s.MaxLife || s.Y > height + 20f)
                s.Active = false;
        }
    }

    private void UpdateClumps(float dt, float height, float windSpeed)
    {
        for (int i = 0; i < Pool.Clumps.Length; i++)
        {
            ref var c = ref Pool.Clumps[i];
            if (!c.Active) continue;

            c.Life += dt;
            // Realistic air resistance + gentle flutter + gravity so snow clumps tumble gracefully
            c.Vx += (windSpeed * 45f - c.Vx * 1.1f) * dt;
            c.Vy = MathF.Min(420f, c.Vy + (c.IsSnow ? 380f : 220f) * dt);
            c.X += c.Vx * dt;
            c.Y += c.Vy * dt;
            c.Rotation += c.RotationSpeed * dt;

            // Cohesive snow slabs fracture realistically mid-air into smaller tumbling chunks + powder!
            if (c.SlabWidth > 12f && c.Life >= c.BreakTime)
            {
                float halfW = c.SlabWidth * 0.45f;
                c.SlabWidth = 0f;
                c.Radius = MathF.Max(3.2f, c.Radius * 0.72f);
                c.BreakTime = 99f;

                for (int b = 0; b < 2; b++)
                {
                    int nIdx = Pool.AllocateClump();
                    if (nIdx < 0) break;
                    float dir = b == 0 ? -1f : 1f;
                    Pool.Clumps[nIdx] = new FallingSnowClump
                    {
                        Active = true,
                        X = c.X + dir * halfW * 0.55f,
                        Y = c.Y,
                        Vx = c.Vx + dir * (28f + Random.Shared.NextSingle() * 40f),
                        Vy = c.Vy - 15f + Random.Shared.NextSingle() * 20f,
                        Radius = MathF.Max(2.8f, c.Radius * (0.75f + Random.Shared.NextSingle() * 0.35f)),
                        SlabWidth = 0f,
                        Aspect = 0.72f,
                        Rotation = c.Rotation,
                        RotationSpeed = (Random.Shared.NextSingle() - 0.5f) * 7f,
                        Life = c.Life,
                        MaxLife = c.MaxLife,
                        BreakTime = 99f,
                        IsSnow = c.IsSnow,
                        Color = c.Color
                    };
                }
            }

            // Trail soft powder puff behind falling snow clumps & slabs
            if (c.IsSnow && (c.Radius > 4.0f || c.SlabWidth > 0f) && Random.Shared.NextSingle() < dt * 13f)
            {
                int sIdx = Pool.AllocateSplash();
                if (sIdx >= 0)
                {
                    Pool.Splashes[sIdx] = new SplashParticle
                    {
                        Active = true,
                        X = c.X + (Random.Shared.NextSingle() - 0.5f) * c.Radius,
                        Y = c.Y,
                        Vx = c.Vx * 0.2f + (Random.Shared.NextSingle() - 0.5f) * 28f,
                        Vy = c.Vy * 0.15f - 10f,
                        Size = 1.6f + Random.Shared.NextSingle() * 1.4f,
                        Life = 0f,
                        MaxLife = 0.45f,
                        Color = new SKColor(245, 250, 255)
                    };
                }
            }

            // Land on taskbar and softly burst + redeposit snow!
            if (c.Life > 0.14f && c.Vy > 0f &&
                Accumulation.TryDepositOnTaskbar(c.X, c.Y, c.IsSnow ? WeatherEffectType.WinterSnow : WeatherEffectType.AutumnLeaves, c.Radius * 0.25f, c.Color, 22f))
            {
                for (int k = 0; k < 3; k++)
                {
                    int sIdx = Pool.AllocateSplash();
                    if (sIdx < 0) break;
                    Pool.Splashes[sIdx] = new SplashParticle
                    {
                        Active = true,
                        X = c.X,
                        Y = c.Y - 2f,
                        Vx = (Random.Shared.NextSingle() - 0.5f) * 85f,
                        Vy = -35f - Random.Shared.NextSingle() * 55f,
                        Size = 2.0f + Random.Shared.NextSingle() * 1.6f,
                        Life = 0f,
                        MaxLife = 0.45f,
                        Color = c.Color
                    };
                }
                c.Active = false;
                continue;
            }

            if (c.Life >= c.MaxLife || c.Y > height + 30f)
                c.Active = false;
        }
    }

    private void UpdateDroplets(float dt, float height)
    {
        for (int i = 0; i < Pool.Droplets.Length; i++)
        {
            ref var d = ref Pool.Droplets[i];
            if (!d.Active) continue;
            d.Life += dt;
            d.Y += d.Vy * dt;
            d.X += MathF.Sin(_time * 3f + d.WigglePhase) * 8f * dt;
            if (d.Life >= d.MaxLife || d.Y > height)
                d.Active = false;
        }
    }

    private void UpdateFloatingEffects(float dt)
    {
        for (int i = 0; i < Pool.Effects.Length; i++)
        {
            ref var e = ref Pool.Effects[i];
            if (!e.Active) continue;
            e.Life += dt;
            if (e.Kind == 3) e.Vy += 190f * dt; // Confetti gravity
            e.X += e.Vx * dt;
            e.Y += e.Vy * dt;
            if (e.Life >= e.MaxLife)
                e.Active = false;
        }
    }

    private static void ApplyMouseSwirl(
        ref WeatherParticle p, float mouseX, float mouseY, float mouseVx, float mouseVy, float radius, float dt)
    {
        float dx = p.X - mouseX;
        float dy = p.Y - mouseY;
        float distSq = dx * dx + dy * dy;
        if (distSq < radius * radius && distSq > 4f)
        {
            float dist = MathF.Sqrt(distSq);
            float factor = (1f - dist / radius);
            p.Vx += (mouseVx * 0.45f + (dx / dist) * 110f) * factor * dt * 6f;
            p.Vy += (mouseVy * 0.25f + (dy / dist) * 60f) * factor * dt * 4f;
        }
    }
}
