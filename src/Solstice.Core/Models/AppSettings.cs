namespace Solstice.Core.Models;

public sealed class AppSettings
{
    public int SchemaVersion { get; set; } = 1;

    // Master Controls
    public bool EffectsEnabled { get; set; } = true;
    public bool IsPaused { get; set; } = false;
    public WeatherEffectType ActiveEffect { get; set; } = WeatherEffectType.WinterSnow;
    public SeasonType ActiveSeason { get; set; } = SeasonType.Winter;

    // Individual Weather Configs
    public SnowEffectConfig Snow { get; set; } = new();
    public RainEffectConfig Rain { get; set; } = new();
    public AutumnEffectConfig Autumn { get; set; } = new();
    public SpringEffectConfig Spring { get; set; } = new();
    public FireworksEffectConfig Fireworks { get; set; } = new();

    // Characters
    public FoxConfig Fox { get; set; } = new();

    // Christmas Mode
    public ChristmasConfig Christmas { get; set; } = new();

    // Mini-Games
    public MiniGameMode ActiveMiniGame { get; set; } = MiniGameMode.None;
    public bool CollectiblesEnabled { get; set; } = true;

    // Audio (off by default per spec)
    public AudioConfig Audio { get; set; } = new();

    // Performance & Power
    public PerformanceConfig Performance { get; set; } = new();

    // Desktop & App Behavior
    public bool StartWithWindows { get; set; } = false;
    public bool MinimizeToTray { get; set; } = true;
    public bool StartMinimized { get; set; } = false;
    public bool InteractWithWindows { get; set; } = true;
    public bool InteractWithTaskbar { get; set; } = true;
    public List<string> DisabledMonitorIds { get; set; } = new();
    public string PauseHotkey { get; set; } = "Ctrl+Shift+Alt+P";
    public AppThemeMode Theme { get; set; } = AppThemeMode.System;

    // Seasonal Automation
    public SeasonalAutomationConfig SeasonalAutomation { get; set; } = new();
}

public sealed class SnowEffectConfig
{
    public float Intensity { get; set; } = 0.65f;
    public float WindSpeed { get; set; } = 0.25f; // -1.0 to 1.0
    public float ParticleDensity { get; set; } = 0.7f;
    public float AnimationSpeed { get; set; } = 1.0f;
    public bool AccumulationEnabled { get; set; } = true;
    public float AccumulationRate { get; set; } = 0.6f;
    public bool MeltingEnabled { get; set; } = true;
    public bool InteractiveParticles { get; set; } = true;
    public float SoundVolume { get; set; } = 0.6f;
}

public sealed class RainEffectConfig
{
    public RainPreset Preset { get; set; } = RainPreset.Normal;
    public float Intensity { get; set; } = 0.65f;
    public float WindSpeed { get; set; } = 0.15f;
    public float ParticleDensity { get; set; } = 0.7f;
    public float AnimationSpeed { get; set; } = 1.0f;
    public bool SplashesEnabled { get; set; } = true;
    public bool GlassDropletsEnabled { get; set; } = true;
    public bool LightningEnabled { get; set; } = true;
    public bool ThunderSoundEnabled { get; set; } = true;
    public float SoundVolume { get; set; } = 0.65f;
}

public sealed class AutumnEffectConfig
{
    public AutumnTheme Theme { get; set; } = AutumnTheme.ClassicGold;
    public float Intensity { get; set; } = 0.6f;
    public float WindSpeed { get; set; } = 0.35f;
    public float ParticleDensity { get; set; } = 0.65f;
    public float AnimationSpeed { get; set; } = 1.0f;
    public bool AccumulationEnabled { get; set; } = true;
    public bool MouseScatterEnabled { get; set; } = true;
    public float SoundVolume { get; set; } = 0.5f;
}

public sealed class SpringEffectConfig
{
    public SpringTheme Theme { get; set; } = SpringTheme.SoftSakura;
    public float Intensity { get; set; } = 0.6f;
    public float WindSpeed { get; set; } = 0.3f;
    public float ParticleDensity { get; set; } = 0.65f;
    public float AnimationSpeed { get; set; } = 1.0f;
    public bool AccumulationEnabled { get; set; } = true;
    public bool MouseScatterEnabled { get; set; } = true;
    public float SoundVolume { get; set; } = 0.55f;
}

public sealed class FireworksEffectConfig
{
    public FireworkPattern Pattern { get; set; } = FireworkPattern.Mixed;
    public float Intensity { get; set; } = 0.65f;
    public float WindSpeed { get; set; } = 0.05f;
    public float ParticleDensity { get; set; } = 0.75f;
    public float AnimationSpeed { get; set; } = 1.0f;
    public bool AutoLaunchEnabled { get; set; } = true;
    public int AutoLaunchIntervalSeconds { get; set; } = 4;
    public bool ScheduledModeEnabled { get; set; } = false;
    public int ScheduledHour { get; set; } = 21;
    public float SoundVolume { get; set; } = 0.65f;
}

public sealed class FoxConfig
{
    public bool Visible { get; set; } = true;
    public float WalkSpeed { get; set; } = 1.0f;
    public bool FollowMouse { get; set; } = true;
    public bool SeasonalAnimations { get; set; } = true;
    public FoxAccessory Accessory { get; set; } = FoxAccessory.Scarf;
    public float Scale { get; set; } = 1.0f;
}

public sealed class ChristmasConfig
{
    public bool Enabled { get; set; } = true;
    public bool SantaAutoAppear { get; set; } = true;
    public int SantaIntervalMinutes { get; set; } = 15;
    public bool SantaBellsSound { get; set; } = true;
    public bool SnowploughEnabled { get; set; } = true;
    public bool DailyGiftEnabled { get; set; } = true;
    public bool ShowTrees { get; set; } = true;
}

public sealed class AudioConfig
{
    public bool Enabled { get; set; } = false; // No audio by default unless enabled
    public bool Muted { get; set; } = false;
    public float MasterVolume { get; set; } = 0.5f;
}

public sealed class PerformanceConfig
{
    public QualityPreset Quality { get; set; } = QualityPreset.High;
    public int TargetFps { get; set; } = 144;
    public int MaxParticles { get; set; } = 600;
    public bool PauseOnFullscreen { get; set; } = true;
    public bool ReduceOnBatterySaver { get; set; } = true;
    public bool ReduceOnIdle { get; set; } = true;
    public int IdleTimeoutSeconds { get; set; } = 180;
}

public sealed class SeasonalAutomationConfig
{
    public bool Enabled { get; set; } = false;
    public bool ManualOverride { get; set; } = false;
    public int WinterStartMonth { get; set; } = 12;
    public int SpringStartMonth { get; set; } = 3;
    public int SummerStartMonth { get; set; } = 6;
    public int AutumnStartMonth { get; set; } = 9;
    public int ChristmasStartMonth { get; set; } = 12;
    public int ChristmasStartDay { get; set; } = 1;
    public int ChristmasEndMonth { get; set; } = 12;
    public int ChristmasEndDay { get; set; } = 31;
}
