using System.Text.Json;
using System.Text.Json.Serialization;
using Solstice.Core.Models;

namespace Solstice.Core.Services;

public sealed class JsonStore<T> where T : class, new()
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _filePath;
    private readonly object _lock = new();

    public JsonStore(string filePath)
    {
        _filePath = filePath;
    }

    public T Load()
    {
        lock (_lock)
        {
            try
            {
                AppPaths.EnsureDirectories();
                if (!File.Exists(_filePath))
                    return new T();

                var json = File.ReadAllText(_filePath);
                return JsonSerializer.Deserialize<T>(json, Options) ?? new T();
            }
            catch (Exception ex)
            {
                AppLogger.Error($"Failed to load {_filePath}; backing up corrupt file and using defaults.", ex);
                try
                {
                    if (File.Exists(_filePath))
                        File.Copy(_filePath, _filePath + ".bak", overwrite: true);
                }
                catch { }
                return new T();
            }
        }
    }

    public void Save(T data)
    {
        lock (_lock)
        {
            try
            {
                AppPaths.EnsureDirectories();
                var tempPath = _filePath + ".tmp";
                var json = JsonSerializer.Serialize(data, Options);
                File.WriteAllText(tempPath, json);
                File.Move(tempPath, _filePath, overwrite: true);
            }
            catch (Exception ex)
            {
                AppLogger.Error($"Failed to save {_filePath}", ex);
            }
        }
    }
}

public sealed class SettingsService
{
    private readonly JsonStore<AppSettings> _store;
    public AppSettings Current { get; private set; }
    public event Action<AppSettings>? SettingsChanged;

    public SettingsService(string? customPath = null)
    {
        _store = new JsonStore<AppSettings>(customPath ?? AppPaths.SettingsFile);
        Current = _store.Load();
    }

    public void Save()
    {
        _store.Save(Current);
        SettingsChanged?.Invoke(Current);
    }

    public void ResetToDefaults()
    {
        Current = new AppSettings();
        Save();
    }

    public void NotifyChanged() => SettingsChanged?.Invoke(Current);
}

public sealed class WorldStateService
{
    private readonly JsonStore<WorldState> _store;
    public WorldState Current { get; private set; }
    public event Action<WorldState>? StateChanged;

    public WorldStateService(string? customPath = null)
    {
        _store = new JsonStore<WorldState>(customPath ?? AppPaths.WorldStateFile);
        Current = _store.Load();
    }

    public void Save()
    {
        _store.Save(Current);
        StateChanged?.Invoke(Current);
    }

    public bool UnlockAchievement(string id)
    {
        if (Current.MiniGames.UnlockedAchievements.Contains(id))
            return false;
        Current.MiniGames.UnlockedAchievements.Add(id);
        Save();
        return true;
    }
}
