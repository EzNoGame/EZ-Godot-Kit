using System;
using Godot;

namespace EZMenuSystem;

/// <summary>
/// Options panel shell. Shown as an overlay child of the main menu.<br/>
/// Binds audio / display / localization / menu controls to the persisted SettingsData
/// owned by the GameSettings autoload. Values are loaded in whenever the panel
/// becomes visible and written back (and saved) when Back is pressed.<br/>
/// Nothing is applied to the live game here — the consuming game reads
/// GameSettings.Instance.Current and applies it however it wants.<br/>
/// Editing a control writes straight through to GameSettings.Current and invokes
/// OnSettingsChanged, so a game can apply live without waiting for Back.<br/>
/// Invokes OnBackPressed after saving; the MainMenuController hides the panel.
/// </summary>
public partial class OptionsPanelController : Control
{
    [Export] public Button BackButton { get; set; }

    // Audio
    [Export] public HSlider MasterSlider { get; set; }
    [Export] public HSlider SfxSlider { get; set; }
    [Export] public HSlider MusicSlider { get; set; }

    // Display
    [Export] public OptionButton ResolutionOption { get; set; }
    [Export] public CheckButton VSyncCheck { get; set; }
    [Export] public OptionButton MonitorOption { get; set; }
    [Export] public OptionButton WindowModeOption { get; set; }

    // Localization
    [Export] public OptionButton LocaleOption { get; set; }

    // Menu. Optional like every control here - leave it unassigned and the setting keeps its
    // default (Continue shown disabled).
    [Export] public CheckButton HideContinueCheck { get; set; }

    // Set by the consuming game (or the MainMenuController) to react in code.
    public Action OnBackPressed { get; set; }

    // Fired after any control edit has been written into GameSettings.Current (not saved yet).
    public Action OnSettingsChanged { get; set; }

    // RefreshFromSettings drives the controls, which re-fires their changed signals; without this
    // a refresh would echo back as a player edit.
    private bool _isRefreshing;

    private static readonly Vector2I[] Resolutions =
    {
        new(1280, 720), new(1600, 900), new(1920, 1080), new(2560, 1440), new(3840, 2160)
    };

    private static readonly string[] WindowModes = { "Borderless", "Fullscreen", "Window" };

    public override void _Ready()
    {
        base._Ready();

        if (BackButton != null) BackButton.Pressed += OnBackButtonPressed;
        else GD.PrintErr("[OptionsPanelController] BackButton is not assigned.");

        PopulateDropdowns();
        RefreshFromSettings();
        BindChangeSignals();

        // GameSettings reads off disk a frame or two after boot, so the refresh above can paint
        // defaults over the player's real settings - and any edit then writes those defaults back.
        // Re-read once the load lands.
        if (GameSettings.Instance is { IsLoaded: false } settings)
        {
            settings.Loaded += RefreshFromSettings;
        }

        VisibilityChanged += OnVisibilityChanged;
    }

    private void BindChangeSignals()
    {
        if (MasterSlider != null) MasterSlider.ValueChanged += _ => OnControlChanged();
        if (SfxSlider != null) SfxSlider.ValueChanged += _ => OnControlChanged();
        if (MusicSlider != null) MusicSlider.ValueChanged += _ => OnControlChanged();

        if (ResolutionOption != null) ResolutionOption.ItemSelected += _ => OnControlChanged();
        if (VSyncCheck != null) VSyncCheck.Toggled += _ => OnControlChanged();
        if (MonitorOption != null) MonitorOption.ItemSelected += _ => OnControlChanged();
        if (WindowModeOption != null) WindowModeOption.ItemSelected += _ => OnControlChanged();

        if (LocaleOption != null) LocaleOption.ItemSelected += _ => OnControlChanged();

        if (HideContinueCheck != null) HideContinueCheck.Toggled += _ => OnControlChanged();
    }

    private void OnControlChanged()
    {
        if (_isRefreshing) return;

        WriteToSettings();
        OnSettingsChanged?.Invoke();
    }

    private void OnVisibilityChanged()
    {
        if (Visible) RefreshFromSettings();
    }

    private void PopulateDropdowns()
    {
        if (ResolutionOption != null)
        {
            ResolutionOption.Clear();
            foreach (var r in Resolutions) ResolutionOption.AddItem($"{r.X} x {r.Y}");
        }

        if (WindowModeOption != null)
        {
            WindowModeOption.Clear();
            foreach (var m in WindowModes) WindowModeOption.AddItem(m);
        }

        if (MonitorOption != null)
        {
            MonitorOption.Clear();
            var screens = DisplayServer.GetScreenCount();
            for (var i = 0; i < screens; i++) MonitorOption.AddItem($"Monitor {i + 1}");
        }

        if (LocaleOption != null)
        {
            LocaleOption.Clear();
            var locales = TranslationServer.GetLoadedLocales();
            if (locales.Length == 0) LocaleOption.AddItem("en");
            else foreach (var l in locales) LocaleOption.AddItem(l);
        }
    }

    /// <summary>Push the persisted settings into the controls.</summary>
    public void RefreshFromSettings()
    {
        var data = GameSettings.Instance?.Current;
        if (data == null) return;

        _isRefreshing = true;

        if (MasterSlider != null) MasterSlider.Value = data.MasterVolume;
        if (SfxSlider != null) SfxSlider.Value = data.SfxVolume;
        if (MusicSlider != null) MusicSlider.Value = data.MusicVolume;

        if (ResolutionOption != null) ResolutionOption.Selected = ClampIndex(data.ResolutionIndex, ResolutionOption.ItemCount);
        if (VSyncCheck != null) VSyncCheck.ButtonPressed = data.VSync;
        if (MonitorOption != null) MonitorOption.Selected = ClampIndex(data.MonitorIndex, MonitorOption.ItemCount);
        if (WindowModeOption != null) WindowModeOption.Selected = ClampIndex(data.WindowMode, WindowModeOption.ItemCount);

        if (LocaleOption != null) LocaleOption.Selected = LocaleIndex(data.Locale);

        if (HideContinueCheck != null) HideContinueCheck.ButtonPressed = data.HideContinueWhenUnavailable;

        _isRefreshing = false;
    }

    /// <summary>Read the controls back into the persisted settings.</summary>
    private void WriteToSettings()
    {
        var data = GameSettings.Instance?.Current;
        if (data == null) return;

        if (MasterSlider != null) data.MasterVolume = (float)MasterSlider.Value;
        if (SfxSlider != null) data.SfxVolume = (float)SfxSlider.Value;
        if (MusicSlider != null) data.MusicVolume = (float)MusicSlider.Value;

        if (ResolutionOption != null) data.ResolutionIndex = ResolutionOption.Selected;
        if (VSyncCheck != null) data.VSync = VSyncCheck.ButtonPressed;
        if (MonitorOption != null) data.MonitorIndex = MonitorOption.Selected;
        if (WindowModeOption != null) data.WindowMode = WindowModeOption.Selected;

        if (LocaleOption != null && LocaleOption.Selected >= 0)
            data.Locale = LocaleOption.GetItemText(LocaleOption.Selected);

        if (HideContinueCheck != null) data.HideContinueWhenUnavailable = HideContinueCheck.ButtonPressed;
    }

    private static int ClampIndex(int index, int count) => count == 0 ? -1 : Mathf.Clamp(index, 0, count - 1);

    private int LocaleIndex(string locale)
    {
        if (LocaleOption == null) return -1;
        for (var i = 0; i < LocaleOption.ItemCount; i++)
            if (LocaleOption.GetItemText(i) == locale) return i;
        return LocaleOption.ItemCount > 0 ? 0 : -1;
    }

    private async void OnBackButtonPressed()
    {
        WriteToSettings();
        if (GameSettings.Instance != null) await GameSettings.Instance.SaveSettings();
        OnBackPressed?.Invoke();
    }
}
