using System;
using EZecs.Common;
using EZBootLoader.BootLoader;
using Godot;

namespace EZMenuSystem;

/// <summary>
/// Reusable main-menu controller. Drop into any project; wire the blanks below.<br/>
/// HOW TO USE (all blanks are optional and left empty in this template):<br/>
/// 1. Add this script to your MainMenu scene's Control root (see scenes/MainMenu.tscn)<br/>
///    and assign the four Button nodes + the OptionsPanel in the Inspector.<br/>
/// 2. Per button you may EITHER assign a SceneKey in code (PlayScene, ContinueScene,<br/>
///    CreditsScene) to navigate via GameBootLoader, OR set the matching Action<br/>
///    (OnPlayPressed, OnContinuePressed, OnOptionsPressed, OnCreditsPressed) and handle it<br/>
///    yourself. Both fire; do whichever you need.<br/>
/// 3. Set HasSavePredicate to gate the Continue button (returns true when a save exists).<br/>
///    Left null = Continue stays disabled. Call RefreshContinueState() after saves change.<br/>
/// 4. Options is shown as an overlay child (OptionsPanel); no scene swap.<br/>
/// All game-specific behavior is injected — this addon has no project dependencies.<br/>
/// </summary>
public partial class MainMenuController : Controller<MainMenuController>
{
    [Export] public Button PlayButton { get; set; }
    [Export] public Button ContinueButton { get; set; }
    [Export] public Button OptionsButton { get; set; }
    [Export] public Button CreditsButton { get; set; }
    [Export] public Button QuitButton { get; set; }
    [Export] public OptionsPanelController OptionsPanel { get; set; }

    // Injected in code by the consuming game. Left null in the template.
    public SceneKey PlayScene { get; set; }
    public SceneKey ContinueScene { get; set; }
    public SceneKey CreditsScene { get; set; }

    // Returns true when a resumable save exists. Null => Continue disabled.
    public Func<bool> HasSavePredicate { get; set; }

    // Set by the consuming game to react in code. Left null in the template.
    public Action OnPlayPressed { get; set; }
    public Action OnContinuePressed { get; set; }
    public Action OnOptionsPressed { get; set; }
    public Action OnCreditsPressed { get; set; }

    // Set by the consuming game to override quit behavior. Null => quits the game.
    public Action OnQuitPressed { get; set; }

    public override void _Ready()
    {
        base._Ready();

        if (PlayButton != null) PlayButton.Pressed += OnPlayButtonPressed;
        else GD.PrintErr("[MainMenuController] PlayButton is not assigned.");

        if (ContinueButton != null) ContinueButton.Pressed += OnContinueButtonPressed;
        else GD.PrintErr("[MainMenuController] ContinueButton is not assigned.");

        if (OptionsButton != null) OptionsButton.Pressed += OnOptionsButtonPressed;
        else GD.PrintErr("[MainMenuController] OptionsButton is not assigned.");

        if (CreditsButton != null) CreditsButton.Pressed += OnCreditsButtonPressed;
        else GD.PrintErr("[MainMenuController] CreditsButton is not assigned.");

        if (QuitButton != null) QuitButton.Pressed += OnQuitButtonPressed;
        else GD.PrintErr("[MainMenuController] QuitButton is not assigned.");

        if (OptionsPanel != null)
        {
            OptionsPanel.Visible = false;
            OptionsPanel.OnBackPressed += HideOptions;
        }

        RefreshContinueState();

        // GameSettings loads off disk a frame or two after boot, so the first refresh above can
        // run before HideContinueWhenUnavailable is known. Re-run once it lands.
        if (GameSettings.Instance is { IsLoaded: false } settings)
        {
            settings.Loaded += RefreshContinueState;
        }
    }

    /// <summary>Re-evaluate whether Continue is enabled, and whether it shows at all. Call after a
    /// save is created/deleted, or after SettingsData.HideContinueWhenUnavailable changes.</summary>
    public void RefreshContinueState()
    {
        if (ContinueButton == null) return;

        var hasSave = HasSavePredicate?.Invoke() ?? false;
        ContinueButton.Disabled = !hasSave;
        ContinueButton.Visible = hasSave || !HideContinueWhenUnavailable;
    }

    // Opt-in, and false whenever settings are absent or not loaded yet, so the default is the
    // shown-but-disabled menu this addon has always had.
    private static bool HideContinueWhenUnavailable =>
        GameSettings.Instance?.Current?.HideContinueWhenUnavailable ?? false;

    private void OnPlayButtonPressed() => Activate(PlayScene, OnPlayPressed, "Play");
    private void OnContinueButtonPressed() => Activate(ContinueScene, OnContinuePressed, "Continue");
    private void OnCreditsButtonPressed() => Activate(CreditsScene, OnCreditsPressed, "Credits");

    private void OnQuitButtonPressed()
    {
        if (OnQuitPressed != null) OnQuitPressed.Invoke();
        else GetTree().Quit();
    }

    private void OnOptionsButtonPressed()
    {
        OnOptionsPressed?.Invoke();

        if (OptionsPanel != null) OptionsPanel.Visible = true;
        else if (OnOptionsPressed == null)
            GD.PrintErr("[MainMenuController] 'Options' pressed but no OptionsPanel assigned and no OnOptionsPressed handler set.");
    }

    private void HideOptions()
    {
        if (OptionsPanel != null) OptionsPanel.Visible = false;
    }

    private void Activate(SceneKey scene, Action handler, string label)
    {
        handler?.Invoke();

        if (scene != null)
        {
            if (GameBootLoader.Instance != null)
                _ = GameBootLoader.Instance.ChangeScene(scene);
            else
                GD.PrintErr($"[MainMenuController] '{label}' has a SceneKey but GameBootLoader.Instance is null.");
        }
        else if (handler == null)
        {
            GD.PrintErr($"[MainMenuController] '{label}' pressed but no SceneKey assigned and no handler set.");
        }
    }
}
