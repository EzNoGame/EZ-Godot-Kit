using EZSaveSystem.SaveSystem;

namespace EZMenuSystem;

/// <summary>
/// Persisted player settings. Global (one Settings profile), not per-save.
/// Values are stored raw; the consuming game decides how to apply them.
/// </summary>
public class SettingsData : ISaveData
{
    public int Version { get; set; }

    // Audio (0..1)
    public float MasterVolume { get; set; }
    public float SfxVolume { get; set; }
    public float MusicVolume { get; set; }

    // Display
    public int ResolutionIndex { get; set; }
    public bool VSync { get; set; }
    public int MonitorIndex { get; set; }
    public int WindowMode { get; set; } // 0 = Borderless, 1 = Fullscreen, 2 = Window

    // Localization
    public string Locale { get; set; }

    // Menu. Hide the Continue button outright when there is nothing to resume, instead of showing
    // it disabled. Read by MainMenuController.RefreshContinueState.
    public bool HideContinueWhenUnavailable { get; set; }

    public SettingsData()
    {
        Version = 1;
        MasterVolume = 1f;
        SfxVolume = 1f;
        MusicVolume = 1f;
        ResolutionIndex = 0;
        VSync = true;
        MonitorIndex = 0;
        WindowMode = 2;
        Locale = "en";
        // Shown-disabled is the pre-existing behavior, so hiding is opt-in.
        HideContinueWhenUnavailable = false;
    }
}
