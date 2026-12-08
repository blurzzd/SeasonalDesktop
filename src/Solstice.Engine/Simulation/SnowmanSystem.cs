using SkiaSharp;
using Solstice.Core.Models;

namespace Solstice.Engine.Simulation;

public sealed class ActiveSnowball
{
    public float X;
    public float Y;
    public float Vx;
    public float Vy;
    public float Radius = 12f;
    public bool IsHeld;
    public bool Landed;
}

public sealed class SnowmanBuildPile
{
    public float X;
    public int StackedCount; // 1 or 2; reaching 3 builds a Snowman!
}

/// <summary>
/// Manages interactive snowballs (pickup, drag, throw, impact splash) and customizable snowmen
/// (build by stacking 3 snowballs or via button, customize scarf/hat/buttons/nose, drag, remove).
/// </summary>
public sealed class SnowmanSystem
{
    private static readonly string[] ScarfPalette = { "#E63946", "#2A9D8F", "#457B9D", "#F4A261", "#9B5DE5", "#E9C46A" };
    private static readonly string[] ButtonPalette = { "#2B2D42", "#1D3557", "#6D597A", "#B56576" };

    public List<ActiveSnowball> Snowballs { get; } = new();
    public List<SnowmanBuildPile> BuildPiles { get; } = new();
    public ActiveSnowball? HeldSnowball { get; private set; }
    public SnowmanState? DraggedSnowman { get; private set; }

    public float AnimTime { get; private set; }

    public event Action? SnowballThrown;
    public event Action<SnowmanState>? SnowmanCreated;
    public event Action? SnowmenChanged;

    public void SpawnThrowableSnowball(float x, float y)
    {
        var sb = new ActiveSnowball { X = x, Y = y, Radius = 13f, IsHeld = true };
        Snowballs.Add(sb);
        HeldSnowball = sb;
    }

    public bool TryBeginInteraction(
        float x, float y, float monitorWidth, float groundY,
        List<SnowmanState> snowmen, SnowAccumulationSystem accumulation, bool snowballMode, bool rightClick)
    {
        // Check existing snowmen first
        for (int i = snowmen.Count - 1; i >= 0; i--)
        {
            var sm = snowmen[i];
            if (GetSnowmanHitBox(sm, monitorWidth, groundY).Contains(x, y))
            {
                if (rightClick)
                {
                    snowmen.RemoveAt(i);
                    SnowmenChanged?.Invoke();
                    return true;
                }
                DraggedSnowman = sm;
                return true;
            }
        }

        if (rightClick) return false;

        // Check existing ground snowballs to pick up
        for (int i = Snowballs.Count - 1; i >= 0; i--)
        {
            var sb = Snowballs[i];
            float dx = sb.X - x;
            float dy = sb.Y - y;
            if (dx * dx + dy * dy <= (sb.Radius + 14f) * (sb.Radius + 14f))
            {
                sb.IsHeld = true;
                sb.Landed = false;
                HeldSnowball = sb;
                return true;
            }
        }

        // Scoop from accumulated snow OR pick up snowball when Snowball Mini-Game is active
        if (snowballMode || accumulation.TryScoopSnow(x, y))
        {
            SpawnThrowableSnowball(x, y);
            return true;
        }

        return false;
    }

    public void UpdateDrag(float x, float y, float monitorWidth)
    {
        if (HeldSnowball is not null)
        {
            HeldSnowball.X = x;
            HeldSnowball.Y = y;
        }
        else if (DraggedSnowman is not null)
        {
            DraggedSnowman.XRatio = Math.Clamp(x / Math.Max(1f, monitorWidth), 0.05f, 0.95f);
        }
    }

    public void EndInteraction(float releaseVx, float releaseVy, bool wasClickOnly, ParticlePool pool, float monitorWidth, float groundY)
    {
        if (HeldSnowball is not null)
        {
            HeldSnowball.IsHeld = false;
            HeldSnowball.Vx = Math.Clamp(releaseVx * 0.65f, -950f, 950f);
            HeldSnowball.Vy = Math.Clamp(releaseVy * 0.65f, -950f, 350f);
            HeldSnowball = null;
            SnowballThrown?.Invoke();
        }
        else if (DraggedSnowman is not null)
        {
            if (wasClickOnly)
            {
                CycleCustomization(DraggedSnowman);
                float sx = DraggedSnowman.XRatio * monitorWidth;
                for (int i = 0; i < 6; i++)
                    pool.SpawnSparkle(sx, groundY - 50f * DraggedSnowman.Scale, new SKColor(200, 240, 255));
            }
            DraggedSnowman = null;
            SnowmenChanged?.Invoke();
        }
    }

    public void CycleCustomization(SnowmanState sm)
    {
        int scarfIdx = Array.IndexOf(ScarfPalette, sm.ScarfColorHex);
        sm.ScarfColorHex = ScarfPalette[(scarfIdx + 1) % ScarfPalette.Length];
        sm.HatStyle = (SnowmanHatStyle)(((int)sm.HatStyle + 1) % 4);
        int btnIdx = Array.IndexOf(ButtonPalette, sm.ButtonColorHex);
        sm.ButtonColorHex = ButtonPalette[(btnIdx + 1) % ButtonPalette.Length];
        sm.HasCarrotNose = true;
    }

    public SnowmanState CreateSnowman(string monitorId, float xRatio, List<SnowmanState> snowmen)
    {
        var sm = new SnowmanState
        {
            MonitorId = monitorId,
            XRatio = Math.Clamp(xRatio, 0.08f, 0.92f),
            Scale = 0.95f + Random.Shared.NextSingle() * 0.15f,
            ScarfColorHex = ScarfPalette[Random.Shared.Next(ScarfPalette.Length)],
            HatStyle = (SnowmanHatStyle)Random.Shared.Next(0, 3),
            ButtonColorHex = ButtonPalette[Random.Shared.Next(ButtonPalette.Length)],
            HasCarrotNose = true
        };
        snowmen.Add(sm);
        SnowmanCreated?.Invoke(sm);
        SnowmenChanged?.Invoke();
        return sm;
    }

    public void Update(
        float dt,
        float monitorWidth,
        float groundY,
        string monitorId,
        IReadOnlyList<SurfaceRect> surfaces,
        List<SnowmanState> snowmen,
        ParticlePool pool)
    {
        AnimTime += dt;

        for (int i = Snowballs.Count - 1; i >= 0; i--)
        {
            var sb = Snowballs[i];
            if (sb.IsHeld) continue;

            sb.Vy += 680f * dt;
            sb.X += sb.Vx * dt;
            sb.Y += sb.Vy * dt;

            // Bounce/burst off desktop windows
            bool hitWindow = false;
            for (int s = 0; s < surfaces.Count; s++)
            {
                var surf = surfaces[s];
                if (surf.IsTaskbar) continue;
                if (sb.X >= surf.Left && sb.X <= surf.Right && sb.Y + sb.Radius >= surf.Top && sb.Y - sb.Radius <= surf.Top + 14f && sb.Vy > 0f)
                {
                    SpawnSnowBurst(sb.X, surf.Top, pool);
                    hitWindow = true;
                    break;
                }
            }

            if (hitWindow)
            {
                Snowballs.RemoveAt(i);
                continue;
            }

            // Land on taskbar ground -> stack snowballs into a Snowman!
            if (sb.Y + sb.Radius >= groundY)
            {
                float speed = MathF.Sqrt(sb.Vx * sb.Vx + sb.Vy * sb.Vy);
                SpawnSnowBurst(sb.X, groundY, pool);

                // If thrown gently or onto an existing pile, stack to build a snowman
                if (speed < 520f && snowmen.Count < 6)
                {
                    var pile = BuildPiles.FirstOrDefault(p => MathF.Abs(p.X - sb.X) < 42f);
                    if (pile is null)
                    {
                        BuildPiles.Add(new SnowmanBuildPile { X = sb.X, StackedCount = 1 });
                    }
                    else
                    {
                        pile.StackedCount++;
                        if (pile.StackedCount >= 3)
                        {
                            BuildPiles.Remove(pile);
                            CreateSnowman(monitorId, pile.X / Math.Max(1f, monitorWidth), snowmen);
                            pool.SpawnConfettiBurst(pile.X, groundY - 40f, 16);
                        }
                    }
                }

                Snowballs.RemoveAt(i);
                continue;
            }

            if (sb.X < -60f || sb.X > monitorWidth + 60f || sb.Y > groundY + 120f)
            {
                Snowballs.RemoveAt(i);
            }
        }
    }

    public bool IsHoveringInteractive(float x, float y, float monitorWidth, float groundY, List<SnowmanState> snowmen)
    {
        foreach (var sm in snowmen)
        {
            if (GetSnowmanHitBox(sm, monitorWidth, groundY).Contains(x, y))
                return true;
        }
        foreach (var sb in Snowballs)
        {
            float dx = sb.X - x;
            float dy = sb.Y - y;
            if (dx * dx + dy * dy <= (sb.Radius + 14f) * (sb.Radius + 14f))
                return true;
        }
        return false;
    }

    public static SKRect GetSnowmanHitBox(SnowmanState sm, float monitorWidth, float groundY)
    {
        float cx = sm.XRatio * monitorWidth;
        float s = sm.Scale;
        return new SKRect(cx - 32f * s, groundY - 102f * s, cx + 32f * s, groundY + 4f);
    }

    private static void SpawnSnowBurst(float x, float y, ParticlePool pool)
    {
        for (int i = 0; i < 12; i++)
        {
            int idx = pool.AllocateSplash();
            if (idx < 0) break;
            float angle = -MathF.PI * Random.Shared.NextSingle();
            float speed = 40f + Random.Shared.NextSingle() * 130f;
            pool.Splashes[idx] = new SplashParticle
            {
                Active = true,
                X = x,
                Y = y - 4f,
                Vx = MathF.Cos(angle) * speed,
                Vy = MathF.Sin(angle) * speed,
                Size = 2.5f + Random.Shared.NextSingle() * 3f,
                Life = 0f,
                MaxLife = 0.6f + Random.Shared.NextSingle() * 0.35f,
                Color = SKColors.White
            };
        }
    }
}
