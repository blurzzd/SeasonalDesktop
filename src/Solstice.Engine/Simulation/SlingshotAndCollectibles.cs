using SkiaSharp;
using Solstice.Core.Models;

namespace Solstice.Engine.Simulation;

public sealed class BellTarget
{
    public float X;
    public float Y;
    public float BaseX;
    public float BaseY;
    public float Radius = 20f;
    public float Phase;
    public float HitFlash;
    public int Points = 100;
}

public sealed class SlingshotProjectile
{
    public float X;
    public float Y;
    public float Vx;
    public float Vy;
    public float Radius = 9f;
}

public sealed class SlingshotGame
{
    public float AnchorX { get; private set; } = 130f;
    public float AnchorY { get; private set; } = 820f;
    public bool IsAiming { get; private set; }
    public float PullX { get; private set; }
    public float PullY { get; private set; }
    public int CurrentScore { get; private set; }
    public string LastHitBanner { get; private set; } = "";
    public float BannerTimer { get; private set; }

    public List<BellTarget> Targets { get; } = new();
    public List<SlingshotProjectile> Projectiles { get; } = new();

    private float _time;

    public event Action<int, int>? BellHit; // (currentScore, pointsAdded)

    public void ResetSession(float monitorWidth, float groundY)
    {
        CurrentScore = 0;
        AnchorX = 135f;
        AnchorY = groundY - 76f;
        Targets.Clear();
        Projectiles.Clear();
        SpawnTargets(monitorWidth, groundY);
    }

    public void EnsureInitialized(float monitorWidth, float groundY)
    {
        AnchorX = 135f;
        AnchorY = groundY - 76f;
        if (Targets.Count == 0)
            SpawnTargets(monitorWidth, groundY);
    }

    private void SpawnTargets(float monitorWidth, float groundY)
    {
        for (int i = 0; i < 4; i++)
        {
            float tx = monitorWidth * (0.42f + i * 0.14f);
            float ty = groundY * (0.28f + (i % 2) * 0.22f);
            Targets.Add(new BellTarget
            {
                BaseX = tx,
                BaseY = ty,
                X = tx,
                Y = ty,
                Phase = i * 1.4f,
                Points = 100 + i * 25
            });
        }
    }

    public bool IsHoveringAnchor(float x, float y)
    {
        float dx = x - AnchorX;
        float dy = y - AnchorY;
        return dx * dx + dy * dy <= 55f * 55f;
    }

    public bool TryBeginAim(float x, float y)
    {
        if (!IsHoveringAnchor(x, y)) return false;
        IsAiming = true;
        PullX = x;
        PullY = y;
        return true;
    }

    public void UpdateAim(float x, float y)
    {
        if (!IsAiming) return;
        float dx = x - AnchorX;
        float dy = y - AnchorY;
        float dist = MathF.Sqrt(dx * dx + dy * dy);
        const float maxPull = 115f;
        if (dist > maxPull)
        {
            dx = dx / dist * maxPull;
            dy = dy / dist * maxPull;
        }
        PullX = AnchorX + dx;
        PullY = AnchorY + dy;
    }

    public void ReleaseAim()
    {
        if (!IsAiming) return;
        IsAiming = false;

        float dx = AnchorX - PullX;
        float dy = AnchorY - PullY;
        if (dx * dx + dy * dy < 100f) return;

        Projectiles.Add(new SlingshotProjectile
        {
            X = PullX,
            Y = PullY,
            Vx = dx * 9.5f,
            Vy = dy * 9.5f
        });
    }

    public void Update(float dt, float monitorWidth, float groundY, ParticlePool pool)
    {
        _time += dt;
        AnchorY = groundY - 76f;
        if (BannerTimer > 0f) BannerTimer = MathF.Max(0f, BannerTimer - dt);

        foreach (var t in Targets)
        {
            t.X = t.BaseX + MathF.Sin(_time * 1.4f + t.Phase) * 32f;
            t.Y = t.BaseY + MathF.Cos(_time * 1.9f + t.Phase) * 18f;
            if (t.HitFlash > 0f) t.HitFlash = MathF.Max(0f, t.HitFlash - dt * 2.5f);
        }

        for (int i = Projectiles.Count - 1; i >= 0; i--)
        {
            var p = Projectiles[i];
            p.Vy += 640f * dt;
            p.X += p.Vx * dt;
            p.Y += p.Vy * dt;

            bool hit = false;
            foreach (var t in Targets)
            {
                float dx = p.X - t.X;
                float dy = p.Y - t.Y;
                float r = p.Radius + t.Radius;
                if (dx * dx + dy * dy <= r * r)
                {
                    CurrentScore += t.Points;
                    t.HitFlash = 1.0f;
                    LastHitBanner = $"+{t.Points} BELL HIT!";
                    BannerTimer = 1.5f;
                    pool.SpawnConfettiBurst(t.X, t.Y, 18);
                    // Relocate target for ongoing fun
                    t.BaseX = monitorWidth * (0.35f + Random.Shared.NextSingle() * 0.55f);
                    t.BaseY = groundY * (0.18f + Random.Shared.NextSingle() * 0.48f);
                    BellHit?.Invoke(CurrentScore, t.Points);
                    hit = true;
                    break;
                }
            }

            if (hit || p.X < -60f || p.X > monitorWidth + 60f || p.Y > groundY + 40f)
            {
                Projectiles.RemoveAt(i);
            }
        }
    }
}

public sealed class CollectibleItem
{
    public string Name = "Golden Snowflake";
    public float X;
    public float Y;
    public float BaseY;
    public float Phase;
    public float Life;
    public float MaxLife = 28f;
    public SKColor Color = new(255, 215, 90);
}

public sealed class CollectiblesSystem
{
    public CollectibleItem? ActiveItem { get; private set; }
    private float _spawnTimer = 25f;

    public event Action<string>? CollectibleFound;

    public void Update(float dt, float monitorWidth, float groundY, WeatherEffectType effect, bool enabled)
    {
        if (!enabled)
        {
            ActiveItem = null;
            return;
        }

        if (ActiveItem is null)
        {
            _spawnTimer -= dt;
            if (_spawnTimer <= 0f)
            {
                SpawnForEffect(monitorWidth, groundY, effect);
                _spawnTimer = 55f + Random.Shared.NextSingle() * 45f;
            }
        }
        else
        {
            ActiveItem.Life += dt;
            ActiveItem.Phase += dt * 2.2f;
            ActiveItem.Y = ActiveItem.BaseY + MathF.Sin(ActiveItem.Phase) * 12f;
            if (ActiveItem.Life >= ActiveItem.MaxLife)
                ActiveItem = null;
        }
    }

    public bool HitTest(float x, float y)
    {
        if (ActiveItem is null) return false;
        float dx = x - ActiveItem.X;
        float dy = y - ActiveItem.Y;
        return dx * dx + dy * dy <= 28f * 28f;
    }

    public bool TryCollect(float x, float y, ParticlePool pool)
    {
        if (!HitTest(x, y) || ActiveItem is null) return false;
        var item = ActiveItem;
        ActiveItem = null;
        pool.SpawnConfettiBurst(item.X, item.Y, 22);
        CollectibleFound?.Invoke(item.Name);
        return true;
    }

    private void SpawnForEffect(float monitorWidth, float groundY, WeatherEffectType effect)
    {
        var (name, color) = effect switch
        {
            WeatherEffectType.WinterSnow => ("Golden Snowflake", new SKColor(255, 224, 115)),
            WeatherEffectType.RainMonsoon => ("Rainbow Raindrop", new SKColor(120, 225, 255)),
            WeatherEffectType.AutumnLeaves => ("Gilded Acorn", new SKColor(245, 165, 65)),
            WeatherEffectType.SpringBlossoms => ("Crystal Sakura", new SKColor(255, 170, 210)),
            WeatherEffectType.Fireworks => ("Starlight Ember", new SKColor(255, 200, 95)),
            _ => ("Seasonal Charm", new SKColor(255, 215, 110))
        };

        float y = groundY * (0.22f + Random.Shared.NextSingle() * 0.52f);
        ActiveItem = new CollectibleItem
        {
            Name = name,
            Color = color,
            X = monitorWidth * (0.15f + Random.Shared.NextSingle() * 0.7f),
            Y = y,
            BaseY = y
        };
    }
}

public static class AchievementCatalog
{
    public static readonly (string Id, string Title, string Description)[] All =
    {
        ("snow_architect", "Snow Architect", "Build your first desktop snowman."),
        ("snowball_pro", "Snowball Champion", "Throw 10 snowballs across the desktop."),
        ("fox_whisperer", "Fox Whisperer", "Pet Ember the Desktop Fox 5 times."),
        ("bell_ringer", "Festive Bell Ringer", "Score 500+ points in the Slingshot mini-game."),
        ("gift_opener", "Holiday Spirit", "Open a Daily Christmas Gift."),
        ("tree_decorator", "Master Decorator", "Place and decorate a desktop Christmas tree."),
        ("treasure_hunter", "Seasonal Explorer", "Discover 3 hidden seasonal collectibles."),
        ("fireworks_maestro", "Fireworks Maestro", "Launch manual fireworks across your desktop.")
    };
}
