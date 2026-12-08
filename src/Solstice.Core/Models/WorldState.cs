namespace Solstice.Core.Models;

public sealed class WorldState
{
    public int SchemaVersion { get; set; } = 1;
    public float FoxPositionXRatio { get; set; } = 0.25f;
    public List<SnowmanState> Snowmen { get; set; } = new();
    public List<ChristmasTreeState> ChristmasTrees { get; set; } = new();
    public DailyGiftState DailyGifts { get; set; } = new();
    public MiniGameStats MiniGames { get; set; } = new();
    public WallpaperState Wallpapers { get; set; } = new();
}

public sealed class SnowmanState
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string MonitorId { get; set; } = "PRIMARY";
    public float XRatio { get; set; } = 0.5f;
    public float Scale { get; set; } = 1.0f;
    public string ScarfColorHex { get; set; } = "#E63946";
    public SnowmanHatStyle HatStyle { get; set; } = SnowmanHatStyle.TopHat;
    public string ButtonColorHex { get; set; } = "#2B2D42";
    public bool HasCarrotNose { get; set; } = true;
}

public sealed class ChristmasTreeState
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string MonitorId { get; set; } = "PRIMARY";
    public float XRatio { get; set; } = 0.82f;
    public float Scale { get; set; } = 1.0f;
    public TreeStyle Style { get; set; } = TreeStyle.ClassicPine;
    public bool HasLights { get; set; } = true;
    public bool HasBaubles { get; set; } = true;
    public bool HasBells { get; set; } = true;
    public bool HasStar { get; set; } = true;
    public bool HasGarland { get; set; } = true;
}

public sealed class DailyGiftState
{
    public List<string> OpenedDates { get; set; } = new(); // yyyy-MM-dd
    public List<string> UnlockedMessages { get; set; } = new();
    public int TotalOpened => OpenedDates.Count;

    public bool IsOpenedToday(DateTime now) =>
        OpenedDates.Contains(now.ToString("yyyy-MM-dd"));
}

public sealed class MiniGameStats
{
    public int SnowballsThrown { get; set; }
    public int SnowmenBuilt { get; set; }
    public int SlingshotHighScore { get; set; }
    public int SlingshotBellsHit { get; set; }
    public int FoxPetCount { get; set; }
    public int CollectiblesFound { get; set; }
    public List<string> UnlockedAchievements { get; set; } = new();
}

public sealed class WallpaperState
{
    public string? ActiveWallpaperId { get; set; }
    public List<string> FavoriteIds { get; set; } = new();
    public List<CustomWallpaperEntry> CustomWallpapers { get; set; } = new();
    public Dictionary<string, string> PerMonitorWallpapers { get; set; } = new();
}

public sealed class CustomWallpaperEntry
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Title { get; set; } = "Custom Wallpaper";
    public string Category { get; set; } = "Custom";
    public string FilePath { get; set; } = "";
}

public sealed class WallpaperItem
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Category { get; set; } = "";
    public string Description { get; set; } = "";
    public string FilePath { get; set; } = "";
    public bool IsCustom { get; set; }
    public bool IsFavorite { get; set; }
}
