using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using EZecs.Common;
using Godot;

namespace EZMenuSystem;

/// <summary>
/// Autoload that owns global player settings and persists them directly to a JSON file
/// (default: <c>user://settings.json</c>), completely decoupled from per-profile gameplay saves.
/// </summary>
public partial class GameSettings : GameAutoload<GameSettings>
{
    public const string DefaultSettingsPath = "user://settings.json";

    [Export] public string SettingsPath { get; set; } = DefaultSettingsPath;

    public SettingsData Current { get; private set; } = new();

    /// <summary>True once the persisted values have been read off disk (or defaults initialized) into Current.</summary>
    public bool IsLoaded { get; private set; }

    /// <summary>Awaitable task representing the initial load started in _Ready().</summary>
    public Task Initialization { get; private set; } = Task.CompletedTask;

    /// <summary>Fired once Current holds the loaded values. A consumer that subscribes after
    /// boot must check IsLoaded itself (or await Initialization).</summary>
    public Action Loaded { get; set; }

    private readonly SemaphoreSlim _ioLock = new(1, 1);

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.General)
    {
        WriteIndented = true,
        IncludeFields = true
    };

    private string GlobalSettingsPath =>
        ProjectSettings.GlobalizePath(string.IsNullOrWhiteSpace(SettingsPath) ? DefaultSettingsPath : SettingsPath);

    public override void _Ready()
    {
        base._Ready();
        Initialization = LoadSettingsAsync();
    }

    private async Task LoadSettingsAsync()
    {
        await _ioLock.WaitAsync();
        try
        {
            var path = GlobalSettingsPath;

            if (!File.Exists(path))
            {
                Current = new SettingsData();
                await WriteSettingsUnsafeAsync(path, CancellationToken.None);
            }
            else
            {
                var json = await File.ReadAllTextAsync(path);
                var loaded = JsonSerializer.Deserialize<SettingsData>(json, JsonOptions);
                if (loaded == null)
                {
                    GD.PushWarning($"[GameSettings] Settings file '{path}' was empty or invalid. Using defaults.");
                    Current = new SettingsData();
                }
                else
                {
                    Current = loaded;
                }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            GD.PushWarning($"[GameSettings] Failed to load settings: {e.Message}. Using defaults.");
            Current = new SettingsData();
        }
        finally
        {
            _ioLock.Release();
            IsLoaded = true;
            Loaded?.Invoke();
        }
    }

    public async Task SaveSettings(CancellationToken ct = default)
    {
        await _ioLock.WaitAsync(ct);
        try
        {
            Current ??= new SettingsData();
            await WriteSettingsUnsafeAsync(GlobalSettingsPath, ct);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            GD.PushError($"[GameSettings] Failed to save settings: {e.Message}");
        }
        finally
        {
            _ioLock.Release();
        }
    }

    private async Task WriteSettingsUnsafeAsync(string path, CancellationToken ct)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        var tempPath = path + ".tmp";
        var json = JsonSerializer.Serialize(Current, JsonOptions);
        await File.WriteAllTextAsync(tempPath, json, ct);
        File.Move(tempPath, path, overwrite: true);
    }
}
