using SkiaSharp;
using Solstice.Core.Models;
using Solstice.Core.Services;
using Solstice.Engine.Simulation;
using Xunit;

namespace Solstice.Tests;

public sealed class EngineAndCoreTests
{
    [Fact]
    public void ParticlePool_AllocatesWithinBudget_AndClearsCleanly()
    {
        var pool = new ParticlePool(maxWeather: 100);
        for (int i = 0; i < 50; i++)
        {
            int idx = pool.AllocateWeather(50);
            Assert.True(idx >= 0);
            pool.Weather[idx].Active = true;
        }
        Assert.Equal(-1, pool.AllocateWeather(50));

        pool.ClearAll();
        Assert.Equal(0, pool.AllocateWeather(50));
    }

    [Theory]
    [InlineData(WeatherEffectType.WinterSnow)]
    [InlineData(WeatherEffectType.RainMonsoon)]
    [InlineData(WeatherEffectType.AutumnLeaves)]
    [InlineData(WeatherEffectType.SpringBlossoms)]
    [InlineData(WeatherEffectType.Fireworks)]
    public void WeatherSimulation_AllFiveEffects_RunWithoutErrors(WeatherEffectType effect)
    {
        var sim = new WeatherSimulation();
        var settings = new AppSettings { ActiveEffect = effect };
        var surfaces = new List<SurfaceRect>
        {
            new(new nint(1), 100, 300, 600, 500, 0, 0, false),
            new(new nint(2), 0, 1032, 1920, 1080, 0, 0, true)
        };

        if (effect == WeatherEffectType.Fireworks)
            sim.LaunchFirework(960, 1080, FireworkPattern.Chrysanthemum);

        for (int f = 0; f < 60; f++)
            sim.Update(0.016f, 1920, 1080, settings, surfaces, 500, 500, 10, 5, 1.0f);

        if (effect == WeatherEffectType.Fireworks)
            Assert.True(sim.Pool.Rockets.Any(r => r.Active) || sim.Pool.Sparks.Any(s => s.Active));
        else
            Assert.True(sim.Pool.ActiveWeatherCount > 0);
    }

    [Fact]
    public void SnowAccumulation_Deposits_AndSlidesOffWhenWindowMoves()
    {
        var pool = new ParticlePool();
        var accum = new SnowAccumulationSystem();
        var staticWindow = new List<SurfaceRect> { new(new nint(42), 200, 400, 600, 700, 0, 0, false) };

        accum.SyncSurfaces(staticWindow, WeatherEffectType.WinterSnow, false, pool, 0.016f);
        for (int i = 0; i < 40; i++)
            accum.TryDeposit(300 + i * 2, 400, WeatherEffectType.WinterSnow, 2.0f, SKColors.White, 20f);

        float before = accum.Tracks.First().AverageHeight();
        Assert.True(before > 0.5f);

        // Move window fast -> snow slides off and spawns tumbling snow clumps
        var movingWindow = new List<SurfaceRect> { new(new nint(42), 260, 420, 660, 720, 350f, 120f, false) };
        for (int f = 0; f < 10; f++)
            accum.SyncSurfaces(movingWindow, WeatherEffectType.WinterSnow, false, pool, 0.016f);

        float after = accum.Tracks.First().AverageHeight();
        Assert.True(after < before);
        Assert.Contains(pool.Clumps, c => c.Active);
    }

    [Fact]
    public void SnowAccumulation_WindowResizeSmaller_SpillsSnowClumps()
    {
        var pool = new ParticlePool();
        var accum = new SnowAccumulationSystem();
        var wide = new List<SurfaceRect> { new(new nint(99), 100, 400, 700, 700, 0, 0, false) };

        accum.SyncSurfaces(wide, WeatherEffectType.WinterSnow, false, pool, 0.016f);
        for (int x = 120; x < 680; x += 8)
            accum.TryDeposit(x, 400, WeatherEffectType.WinterSnow, 5.0f, SKColors.White, 20f);

        // Shrink window right edge inward by 200px -> overhanging snow must spill as cohesive snow slabs!
        var smaller = new List<SurfaceRect> { new(new nint(99), 100, 400, 500, 700, 0, 0, false) };
        accum.SyncSurfaces(smaller, WeatherEffectType.WinterSnow, false, pool, 0.016f);

        Assert.Contains(pool.Clumps, c => c.Active && c.SlabWidth > 0f && c.X >= 500f);
    }

    [Fact]
    public void SnowAccumulation_WindowResizeBiggerLeft_KeepsOriginalSnowInWorldPlace()
    {
        var pool = new ParticlePool();
        var accum = new SnowAccumulationSystem();
        var initial = new List<SurfaceRect> { new(new nint(77), 300, 400, 600, 700, 0, 0, false) };

        accum.SyncSurfaces(initial, WeatherEffectType.WinterSnow, false, pool, 0.016f);
        for (int x = 320; x < 580; x += 8)
            accum.TryDeposit(x, 400, WeatherEffectType.WinterSnow, 6.0f, SKColors.White, 20f);

        // Expand left edge outward by 160px (20 buckets) -> newly exposed left area should have 0 snow, original stays at x>=300!
        var widerLeft = new List<SurfaceRect> { new(new nint(77), 140, 400, 600, 700, 0, 0, false) };
        accum.SyncSurfaces(widerLeft, WeatherEffectType.WinterSnow, false, pool, 0.016f);

        var track = accum.Tracks.First();
        Assert.Equal(0f, track.Heights[0]);
        Assert.Equal(0f, track.Heights[10]);
        Assert.True(track.Heights[30] > 3f);
    }

    [Fact]
    public void SnowmanSystem_BuildsAndCustomizesSnowman()
    {
        var sys = new SnowmanSystem();
        var snowmen = new List<SnowmanState>();
        var sm = sys.CreateSnowman("PRIMARY", 0.5f, snowmen);

        Assert.Single(snowmen);
        var origHat = sm.HatStyle;
        sys.CycleCustomization(sm);
        Assert.NotEqual(origHat, sm.HatStyle);
    }

    [Fact]
    public void DesktopFox_PettingSpawnsHeartsAndRaisesEvent()
    {
        var fox = new DesktopFoxEntity { X = 300, Y = 900 };
        var pool = new ParticlePool();
        bool petted = false;
        fox.Petted += () => petted = true;

        fox.OnPet(pool, 1.0f);
        Assert.True(petted);
        Assert.Equal(FoxBehaviorState.HappyPetted, fox.State);
        Assert.Contains(pool.Effects, e => e.Active && e.Kind == 0);
    }

    [Fact]
    public void ChristmasSystem_DailyGiftTracksOpenedDate()
    {
        var christmas = new ChristmasSystem();
        var giftState = new DailyGiftState();
        var pool = new ParticlePool();

        Assert.False(giftState.IsOpenedToday(DateTime.Now));
        var reward = christmas.OpenDailyGift(giftState, 1800, 1000, pool);
        Assert.False(string.IsNullOrWhiteSpace(reward.Title));
        Assert.True(giftState.IsOpenedToday(DateTime.Now));
        Assert.Equal(1, giftState.TotalOpened);
    }

    [Fact]
    public void SeasonalAutomation_ResolvesSeasonsAndChristmasCorrectly()
    {
        var svc = new SeasonalAutomationService();
        var cfg = new SeasonalAutomationConfig { Enabled = true };

        Assert.Equal(SeasonType.Winter, svc.ResolveSeason(new DateTime(2026, 12, 15), cfg));
        Assert.Equal(SeasonType.Spring, svc.ResolveSeason(new DateTime(2026, 4, 10), cfg));
        Assert.Equal(SeasonType.Summer, svc.ResolveSeason(new DateTime(2026, 7, 20), cfg));
        Assert.Equal(SeasonType.Autumn, svc.ResolveSeason(new DateTime(2026, 10, 5), cfg));
        Assert.True(svc.IsChristmasSeason(new DateTime(2026, 12, 24), cfg));
        Assert.False(svc.IsChristmasSeason(new DateTime(2026, 6, 15), cfg));
    }

    [Fact]
    public void SettingsService_PersistsAndReloadsAtomically()
    {
        string tmp = Path.Combine(Path.GetTempPath(), $"solstice_test_{Guid.NewGuid():N}.json");
        try
        {
            var svc1 = new SettingsService(tmp);
            svc1.Current.ActiveEffect = WeatherEffectType.SpringBlossoms;
            svc1.Current.Snow.Intensity = 0.88f;
            svc1.Save();

            var svc2 = new SettingsService(tmp);
            Assert.Equal(WeatherEffectType.SpringBlossoms, svc2.Current.ActiveEffect);
            Assert.Equal(0.88f, svc2.Current.Snow.Intensity, 2);
        }
        finally
        {
            if (File.Exists(tmp)) File.Delete(tmp);
        }
    }
}
