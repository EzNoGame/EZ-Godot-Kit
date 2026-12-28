# EZ-Menus
- **EZ-Menus provides reusable, game-agnostic Main Menu and Options Panel controllers plus a persisted `SettingsData` model and example `.tscn` scenes, with all game-specific navigation, save checks, and setting application injected by the consuming project.**

## Dependencies
- **EZ-Common** (`EZecs.Common`) — `MainMenuController` inherits `Controller<MainMenuController>`; `GameSettings` inherits `GameAutoload<GameSettings>`.
- **EZ-Bootloader** (`EZBootLoader.BootLoader`) — `MainMenuController` uses `SceneKey` and `GameBootLoader.Instance.ChangeScene(...)` for optional button navigation.
- **EZ-SaveSystem** (`EZSaveSystem.SaveSystem`) — `SettingsData` implements `ISaveData`, and `GameSettings` persists it. *(See the compatibility note in [Gotchas to Remember](#gotchas-to-remember) regarding `SaveManager` vs. `SaveService<TProfile>`.)*

## Files
### scripts/MainMenuController.cs (`EZMenuSystem`)
- `Controller<MainMenuController>` (inherits `Node`) that wires up `PlayButton`, `ContinueButton`, `OptionsButton`, `CreditsButton`, `QuitButton`, and an overlay `OptionsPanel` (`OptionsPanelController`).
- Supports injecting `SceneKey` targets (`PlayScene`, `ContinueScene`, `CreditsScene`) and/or `Action` callbacks (`OnPlayPressed`, `OnContinuePressed`, `OnOptionsPressed`, `OnCreditsPressed`, `OnQuitPressed`).
- Gates `ContinueButton` via `Func<bool> HasSavePredicate` and `RefreshContinueState()`, respecting `SettingsData.HideContinueWhenUnavailable`.

### scripts/OptionsPanelController.cs (`EZMenuSystem`)
- `Control` overlay panel binding UI widgets directly to `GameSettings.Instance.Current`:
  - **Audio:** `MasterSlider`, `SfxSlider`, `MusicSlider` (`HSlider`, `0..1`)
  - **Display:** `ResolutionOption` (`1280x720`, `1600x900`, `1920x1080`, `2560x1440`, `3840x2160`), `VSyncCheck`, `MonitorOption` (populated from `DisplayServer.GetScreenCount()`), `WindowModeOption` (`Borderless`, `Fullscreen`, `Window`)
  - **Localization:** `LocaleOption` (populated from `TranslationServer.GetLoadedLocales()`, fallback `"en"`)
  - **Menu:** `HideContinueCheck` (`CheckButton`)
  - **Navigation:** `BackButton`
- Writes edits straight to `GameSettings.Instance.Current` and invokes `OnSettingsChanged` for live preview; saves via `GameSettings.Instance.SaveSettings()` and invokes `OnBackPressed` when Back is pressed.
- **Does not apply settings to Godot subsystems**—your game reads `GameSettings.Instance.Current` and applies audio/display/locale changes however it prefers.

### scripts/SettingsData.cs (`EZMenuSystem`)
- Plain C# `ISaveData` DTO holding raw player settings (`Version`, `MasterVolume`, `SfxVolume`, `MusicVolume`, `ResolutionIndex`, `VSync`, `MonitorIndex`, `WindowMode`, `Locale`, `HideContinueWhenUnavailable`) with sensible defaults in its parameterless constructor.

### scripts/GameSettings.cs (`EZMenuSystem`)
- `GameAutoload<GameSettings>` singleton owning `SettingsData Current`, `bool IsLoaded`, `Action Loaded`, and `Task SaveSettings()`.

### scenes/MainMenu_Example.tscn & scenes/OptionMenu_Example.tscn
- Reference scenes demonstrating the node hierarchy and Inspector wiring for `MainMenuController` (attached to a child `Node` inside a `Control` root) and `OptionsPanelController` (attached to the `OptionMenu_Example` `Control` root).

---

## How to use

### Step 1: Register `GameSettings` as an Autoload
Register `GameSettings.cs` in **Project Settings -> Globals -> Autoload** so `GameSettings.Instance` is available before your Main Menu loads.

*(Note: check the `EZ-SaveSystem` compatibility note below before compiling `GameSettings.cs` with the current `SaveService<TProfile>` version of `EZ-SaveSystem`.)*

---

### Step 2: Build Your Main Menu and Options Scenes
Use `scenes/MainMenu_Example.tscn` and `scenes/OptionMenu_Example.tscn` as templates (or build your own UI layout):

1. **Options Panel:** Attach `OptionsPanelController.cs` to a `Control` root and assign `BackButton` plus whichever setting controls you want in the Inspector (every setting control is optional—unassigned controls are safely skipped).
2. **Main Menu:** Add your Options Panel scene as a child of your Main Menu `Control`, add a child `Node` with `MainMenuController.cs` attached, and assign `PlayButton`, `ContinueButton`, `OptionsButton`, `CreditsButton`, `QuitButton`, and `OptionsPanel` in the Inspector.

```text
MainMenu (Control)
├── VBoxContainer
│   ├── PlayButton
│   ├── ContinueButton
│   ├── OptionsButton
│   ├── CreditsButton
│   └── QuitButton
├── OptionsPanel (Control, script: OptionsPanelController.cs)
└── MainMenuController (Node, script: MainMenuController.cs)
```

---

### Step 3: Inject Game-Specific Behavior from a Menu Binder Script
`MainMenuController` has no hard-coded project references. Wire its scenes, predicates, and callbacks from your game's Main Menu script (or after `GameBootLoader` loads the menu):

```csharp
using EZBootLoader.BootLoader;
using EZMenuSystem;
using Godot;

namespace MyGame.UI;

public partial class GameMainMenuBinder : Node
{
    public override void _Ready()
    {
        var menu = MainMenuController.Instance;

        // Option A: Let MainMenuController call GameBootLoader.Instance.ChangeScene(...)
        menu.PlayScene = Scenes.GameScene;
        menu.ContinueScene = Scenes.GameScene;
        menu.CreditsScene = Scenes.Credits;

        // Option B: React in code (both Action and SceneKey fire if both are set)
        menu.OnPlayPressed += () => GD.Print("Starting new game...");
        menu.OnContinuePressed += () => GD.Print("Loading saved run...");
        // Leave OnQuitPressed null to use the default GetTree().Quit()

        // Gate the Continue button
        menu.HasSavePredicate = () => HasResumableSave();
        menu.RefreshContinueState();

        // Apply settings live whenever the player edits a control in OptionsPanel
        if (menu.OptionsPanel != null)
        {
            menu.OptionsPanel.OnSettingsChanged += () =>
            {
                ApplySettings(GameSettings.Instance.Current);
                menu.RefreshContinueState(); // In case HideContinueWhenUnavailable toggled
            };
        }
    }

    private bool HasResumableSave() => false;
    private void ApplySettings(SettingsData data) { /* Apply AudioServer / DisplayServer / TranslationServer */ }
}
```

---

### Step 4: Apply Persisted Settings on Boot
`GameSettings` loads asynchronously in `_Ready()`. Check `IsLoaded` and subscribe to `Loaded` to apply saved settings as soon as they finish reading from disk:

```csharp
using EZMenuSystem;

if (GameSettings.Instance.IsLoaded)
{
    ApplySettings(GameSettings.Instance.Current);
}
else
{
    GameSettings.Instance.Loaded += () => ApplySettings(GameSettings.Instance.Current);
}
```

---

### Gotchas to Remember
- **`GameSettings.cs` currently targets the legacy `SaveManager` API.** The current `EZ-SaveSystem` in this kit uses generic `SaveService<TProfile>` + `IProfile` instead of `SaveManager` (`RegisterSection`, `CreateProfile`, `Load`). If you use `EZ-Menus` alongside the current `EZ-SaveSystem`, update `GameSettings.cs` to back `SettingsData` with a `SaveService<SettingsProfile>` (or your own JSON file).
- **`MainMenuController` inherits `Node` (via `Controller<T>`), not `Control`.** Attach it to a child `Node` inside your Main Menu scene (as in `MainMenu_Example.tscn`), not directly to the root `Control`.
- **Check `ext_resource` paths in the example `.tscn` files.** `MainMenu_Example.tscn` and `OptionMenu_Example.tscn` reference `res://Menus/...`; if you place this folder under `res://addons/EZ-Menus/`, re-link those script/scene references or copy them as starting templates.
- **Both `Action` callbacks and `SceneKey` navigation execute.** If you assign both `OnPlayPressed` and `PlayScene`, `OnPlayPressed` runs first and then `GameBootLoader.Instance.ChangeScene(PlayScene)` is called.
- **Settings are not automatically applied to Godot.** `OptionsPanelController` only syncs UI controls with `GameSettings.Instance.Current` and saves on Back; subscribe to `OnSettingsChanged` and `GameSettings.Instance.Loaded` to apply audio bus volumes, window mode, resolution, VSync, monitor, and locale.
- **Call `RefreshContinueState()` after creating/deleting saves or toggling `HideContinueWhenUnavailable`.** Leaving `HasSavePredicate` `null` keeps `ContinueButton` disabled (or hidden if `HideContinueWhenUnavailable` is `true`).
