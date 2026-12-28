using System;
using System.IO;
using System.Threading.Tasks;
using EZecs.Common;
using EZSaveSystem.SaveSystem;
using Godot;

namespace EZMenuSystem;

/// <summary>
/// Autoload that owns the global "Settings" section of the save system.<br/>
/// Registers the Settings section on SaveManager, pins it to a dedicated
/// "Settings" profile, and loads on ready. Call SaveSettings() to persist.<br/>
/// NOTE: SaveManager has a single current profile, and SaveSettings() leaves it
/// on "Settings". That no longer cross-writes: the section is registered PINNED
/// to that profile, so a whole-profile Save()/Load() here touches Settings alone
/// and the game's own sections never land in the settings folder. A consuming
/// game should still SelectProfile back to its own profile before gameplay IO.
/// </summary>
public partial class GameSettings : GameAutoload<GameSettings>
{
    /// <summary>The save section and the profile it is pinned to. Public so a consuming game can
    /// name them when it does whole-save housekeeping (pruning, migration) at boot.</summary>
    public const string SectionName = "Settings";
    public const string ProfileName = "Settings";

    public SettingsData Current { get; private set; } = new();

    /// <summary>True once the persisted values have been read off disk into Current.</summary>
    public bool IsLoaded { get; private set; }

    /// <summary>Fired once Current holds the persisted values. A consumer that subscribes after
    /// boot must check IsLoaded itself - the load completes within a frame or two of startup.</summary>
    public Action Loaded { get; set; }

    public override async void _Ready()
    {
        base._Ready();

        if (SaveManager.Instance == null) SaveManager.Initialize();
        SaveManager.Instance.RegisterSection(SectionName, 1, new SettingsData(), typeof(SettingsData), profile: ProfileName);

        var profilePath = ProjectSettings.GlobalizePath($"user://saves/{ProfileName}/");
        if (Directory.Exists(profilePath)) SaveManager.Instance.SelectProfile(ProfileName);
        else await SaveManager.Instance.CreateProfile(ProfileName);

        await SaveManager.Instance.Load();
        Current = SaveManager.Instance.Get<SettingsData>(SectionName);

        IsLoaded = true;
        Loaded?.Invoke();
    }

    public async Task SaveSettings()
    {
        SaveManager.Instance.SelectProfile(ProfileName);
        SaveManager.Instance.Set(SectionName, Current);
        await SaveManager.Instance.Save();
    }
}
