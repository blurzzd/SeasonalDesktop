using SkiaSharp;
using Solstice.Core.Models;

namespace Solstice.Engine.Simulation;

public sealed class SantaSleighState
{
    public bool Active;
    public float X;
    public float Y;
    public float BaseY;
    public float Speed;
    public bool MovingRight;
    public float WavePhase;
    public float WaveAmplitude;
}

public sealed class SnowploughState
{
    public bool Active;
    public float X;
    public float Speed = 135f;
    public bool MovingRight = true;
    public float WheelAngle;
    public float BeaconPhase;
}

public readonly record struct DailyGiftReward(string Title, string Message, string Emoji);

/// <summary>
/// Manages the Christmas Experience:
/// - Animated Santa & reindeer sleigh flights (manual + scheduled)
/// - Up to 3 draggable, customizable Christmas trees with twinkling lights
/// - Daily Christmas Gift near the taskbar with 24 original seasonal cards
/// - Taskbar Snowplough that automatically clears deep accumulated snow
/// </summary>
public sealed class ChristmasSystem
{
    private static readonly DailyGiftReward[] GiftCatalog =
    {
        new("Winter Starlight", "May your desktop glow with quiet wonder and warm cocoa all season long.", "★"),
        new("Frosty Greeting", "Wishing you crisp mornings, cozy evenings, and joyful moments!", "❄"),
        new("Fireside Cheer", "Take a deep breath, enjoy the falling snow, and celebrate the little things.", "🔥"),
        new("Sleigh Bell Song", "Listen closely—the festive bells are ringing across the winter sky!", "🔔"),
        new("Pinecone Promise", "Every snowflake is unique, just like the memories you're making this winter.", "🌲"),
        new("Golden Lantern", "May bright ideas and peaceful focus light your path today.", "✨"),
        new("Ember's Gift", "Ember the Fox tucked a warm wool scarf under the tree just for you!", "🦊"),
        new("Midnight Aurora", "Look up! Even the darkest winter nights carry shimmering ribbons of light.", "🌌"),
        new("Cinnamon & Spice", "Sending you the cozy scent of spiced cider and freshly baked gingerbread.", "🍪"),
        new("Snowglobe Magic", "Shake off the stress—there's magic drifting right across your screen.", "🔮"),
        new("North Star Wish", "May your biggest goals shine clear and steady in the year ahead.", "🌠"),
        new("Festive Harmony", "Peace, warmth, and cheerful melodies to brighten your workspace.", "🎵")
    };

    public SantaSleighState Santa { get; } = new();
    public SnowploughState Plough { get; } = new();
    public ChristmasTreeState? DraggedTree { get; private set; }
    public float AnimTime { get; private set; }

    private float _santaAutoTimer = 180f;
    private float _ploughCooldown = 15f;

    public event Action? SantaSummoned;
    public event Action<DailyGiftReward>? DailyGiftOpened;
    public event Action? TreesChanged;

    public void SummonSanta(float monitorWidth, float monitorHeight)
    {
        bool right = Random.Shared.NextSingle() > 0.45f;
        Santa.Active = true;
        Santa.MovingRight = right;
        Santa.X = right ? -260f : monitorWidth + 260f;
        Santa.BaseY = monitorHeight * (0.14f + Random.Shared.NextSingle() * 0.28f);
        Santa.Y = Santa.BaseY;
        Santa.Speed = 195f + Random.Shared.NextSingle() * 85f;
        Santa.WavePhase = Random.Shared.NextSingle() * MathF.Tau;
        Santa.WaveAmplitude = 22f + Random.Shared.NextSingle() * 26f;
        SantaSummoned?.Invoke();
    }

    public void TriggerSnowplough(float monitorWidth)
    {
        if (Plough.Active) return;
        Plough.Active = true;
        Plough.MovingRight = true;
        Plough.X = -90f;
        Plough.Speed = 145f;
    }

    public void Update(
        float dt,
        float monitorWidth,
        float monitorHeight,
        float groundY,
        ChristmasConfig config,
        SnowAccumulationSystem accumulation,
        ParticlePool pool)
    {
        AnimTime += dt;
        if (!config.Enabled) return;

        // Santa scheduled flight
        if (config.SantaAutoAppear && !Santa.Active)
        {
            _santaAutoTimer -= dt;
            if (_santaAutoTimer <= 0f)
            {
                SummonSanta(monitorWidth, monitorHeight);
                _santaAutoTimer = Math.Max(60f, config.SantaIntervalMinutes * 60f);
            }
        }

        if (Santa.Active)
        {
            float dir = Santa.MovingRight ? 1f : -1f;
            Santa.X += dir * Santa.Speed * dt;
            Santa.WavePhase += dt * 2.1f;
            Santa.Y = Santa.BaseY + MathF.Sin(Santa.WavePhase) * Santa.WaveAmplitude;

            if (Random.Shared.NextSingle() < dt * 28f)
            {
                pool.SpawnSparkle(
                    Santa.X - dir * 70f + (Random.Shared.NextSingle() - 0.5f) * 20f,
                    Santa.Y + (Random.Shared.NextSingle() - 0.5f) * 14f,
                    new SKColor(255, 232, 140));
            }

            if ((Santa.MovingRight && Santa.X > monitorWidth + 320f) ||
                (!Santa.MovingRight && Santa.X < -320f))
            {
                Santa.Active = false;
            }
        }

        // Snowplough auto-trigger when taskbar snow gets deep
        if (config.SnowploughEnabled)
        {
            if (!Plough.Active)
            {
                _ploughCooldown -= dt;
                if (_ploughCooldown <= 0f && accumulation.TaskbarAverageSnowDepth >= 9.5f)
                {
                    TriggerSnowplough(monitorWidth);
                    _ploughCooldown = 40f;
                }
            }
            else
            {
                float dir = Plough.MovingRight ? 1f : -1f;
                Plough.X += dir * Plough.Speed * dt;
                Plough.WheelAngle += dir * dt * 8f;
                Plough.BeaconPhase += dt * 7f;

                float bladeX = Plough.X + dir * 44f;
                accumulation.ClearTaskbarSnowAt(bladeX, 26f, dir, pool);

                if (Plough.MovingRight && Plough.X > monitorWidth + 95f)
                {
                    Plough.Active = false;
                }
            }
        }
    }

    public SKRect GetDailyGiftHitBox(float monitorWidth, float groundY)
    {
        float cx = monitorWidth - 96f;
        return new SKRect(cx - 26f, groundY - 48f, cx + 26f, groundY + 2f);
    }

    public static SKRect GetTreeHitBox(ChristmasTreeState tree, float monitorWidth, float groundY)
    {
        float cx = tree.XRatio * monitorWidth;
        float s = tree.Scale;
        return new SKRect(cx - 48f * s, groundY - 148f * s, cx + 48f * s, groundY + 4f);
    }

    public bool IsHoveringInteractive(
        float x, float y, float monitorWidth, float groundY,
        ChristmasConfig config, List<ChristmasTreeState> trees, DailyGiftState giftState)
    {
        if (!config.Enabled) return false;

        if (config.DailyGiftEnabled && !giftState.IsOpenedToday(DateTime.Now))
        {
            if (GetDailyGiftHitBox(monitorWidth, groundY).Contains(x, y))
                return true;
        }

        if (config.ShowTrees)
        {
            foreach (var t in trees)
            {
                if (GetTreeHitBox(t, monitorWidth, groundY).Contains(x, y))
                    return true;
            }
        }
        return false;
    }

    public bool TryBeginInteraction(
        float x, float y, float monitorWidth, float groundY,
        ChristmasConfig config, List<ChristmasTreeState> trees, DailyGiftState giftState, ParticlePool pool)
    {
        if (!config.Enabled) return false;

        if (config.DailyGiftEnabled && !giftState.IsOpenedToday(DateTime.Now))
        {
            if (GetDailyGiftHitBox(monitorWidth, groundY).Contains(x, y))
            {
                OpenDailyGift(giftState, monitorWidth - 96f, groundY - 24f, pool);
                return true;
            }
        }

        if (config.ShowTrees)
        {
            for (int i = trees.Count - 1; i >= 0; i--)
            {
                if (GetTreeHitBox(trees[i], monitorWidth, groundY).Contains(x, y))
                {
                    DraggedTree = trees[i];
                    return true;
                }
            }
        }
        return false;
    }

    public void UpdateDrag(float x, float monitorWidth)
    {
        if (DraggedTree is not null)
        {
            DraggedTree.XRatio = Math.Clamp(x / Math.Max(1f, monitorWidth), 0.06f, 0.94f);
        }
    }

    public void EndDrag()
    {
        if (DraggedTree is not null)
        {
            DraggedTree = null;
            TreesChanged?.Invoke();
        }
    }

    public DailyGiftReward OpenDailyGift(DailyGiftState giftState, float fx, float fy, ParticlePool pool)
    {
        string today = DateTime.Now.ToString("yyyy-MM-dd");
        int index = (DateTime.Now.DayOfYear + giftState.TotalOpened) % GiftCatalog.Length;
        var reward = GiftCatalog[index];

        if (!giftState.OpenedDates.Contains(today))
        {
            giftState.OpenedDates.Add(today);
            giftState.UnlockedMessages.Add($"{today}: {reward.Title} — {reward.Message}");
        }

        pool.SpawnConfettiBurst(fx, fy, 32);
        DailyGiftOpened?.Invoke(reward);
        return reward;
    }
}
