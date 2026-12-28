# EZ-Bootloader
- **EZ-Bootloader is an autoload-based threaded scene switcher that loads grouped `PackedScene`s asynchronously into a persistent root node while coordinating pause state and loading-screen fade transitions.**

## Dependencies
- **EZ-Common** (`EZecs.Common`) — `GameBootLoader` inherits `GameAutoload<GameBootLoader>`.

## Files
### GameBootLoader.cs (`EZBootLoader.BootLoader`)
- `GameAutoload<GameBootLoader>` singleton that manages scene transitions via `ChangeScene(SceneKey sceneKey, bool showLoadingScreen = true)`.
- Exports `Array<SceneWorldResource> SceneWorlds` and `AbstractLoadingScreen _loadingScreen` (readable via `LoadingScreen`).
- Exposes `Action OnSceneChanged`, invoked after a transition completes and the loading screen finishes fading out.

### SceneWorldResource.cs (`EZBootLoader.BootLoader`)
- `[GlobalClass]` Godot `Resource` mapping a `string SceneID` to an `Array<PackedScene> Scenes`.
- Lets a single logical destination load multiple additive scenes at once (e.g., gameplay level + HUD + audio).

### SceneKey.cs (`EZBootLoader.BootLoader`)
- Strongly-typed `SceneKey` wrapper around a `string ID`, plus `public static partial class Scenes` for autocomplete-friendly scene keys.
- Ships with `MainMenu`, `GameScene`, and `Arsenal`, and is `partial` so your game can add keys in its own file without editing the addon.

### AbstractLoadingScreen.cs (`EZBootLoader.BootLoader`)
- Abstract `Control` base class for your project's loading screen UI.
- Declares `[Signal] OnFadeInAnimationComplete` and `[Signal] OnFadeOutAnimationComplete`, plus abstract `ShowLoadingScreen()` and `HideLoadingScreen()`.

---

## How to use

### Recommended Project Structure
```text
res://
├── addons/
│   ├── EZ-Common/
│   └── EZ-Bootloader/
├── Boot/
│   ├── GameRoot.tscn             # Project's Main Scene (simple Node that triggers initial ChangeScene)
│   ├── GameRoot.cs
│   ├── BootLoaderAutoload.tscn   # Registered as Autoload (holds GameBootLoader + LoadingScreen)
│   ├── MyLoadingScreen.cs        # Inherits AbstractLoadingScreen
│   ├── Scenes.Game.cs            # Partial extension of EZBootLoader.BootLoader.Scenes
│   └── Worlds/
│       ├── MainMenuWorld.tres    # SceneWorldResource (SceneID = "MainMenu")
│       └── GameSceneWorld.tres   # SceneWorldResource (SceneID = "GameScene")
```

---

### Step 1: Implement a Loading Screen
Create a `Control` script inheriting `AbstractLoadingScreen` and emit both completion signals when your animations finish. **Set the loading screen node's `ProcessMode` to `Always`** so animations still run while `GameBootLoader` pauses the tree during loading.

```csharp
using EZBootLoader.BootLoader;
using Godot;

namespace MyGame.Boot;

public partial class FadeLoadingScreen : AbstractLoadingScreen
{
    [Export] private ColorRect _overlay;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
    }

    public override void ShowLoadingScreen()
    {
        Visible = true;
        var tween = CreateTween();
        tween.TweenProperty(_overlay, "modulate:a", 1f, 0.25f);
        tween.Finished += () => EmitSignal(SignalName.OnFadeInAnimationComplete);
    }

    public override void HideLoadingScreen()
    {
        var tween = CreateTween();
        tween.TweenProperty(_overlay, "modulate:a", 0f, 0.25f);
        tween.Finished += () =>
        {
            Visible = false;
            EmitSignal(SignalName.OnFadeOutAnimationComplete);
        };
    }
}
```

---

### Step 2: Create `SceneWorldResource` Assets and Keys
1. In the Godot Inspector, create a `.tres` resource of type `SceneWorldResource` for each logical scene (e.g., `MainMenuWorld.tres`).
2. Set `SceneID` (e.g., `"MainMenu"`) and add one or more `PackedScene`s to `Scenes`.
3. Add matching `SceneKey`s in a `partial` class in your project:

```csharp
namespace EZBootLoader.BootLoader;

public static partial class Scenes
{
    public static readonly SceneKey Credits = new SceneKey("Credits");
    public static readonly SceneKey Shop = new SceneKey("Shop");
}
```

---

### Step 3: Set Up the `GameBootLoader` Autoload Scene
Create a `.tscn` scene (e.g., `res://Boot/BootLoaderAutoload.tscn`):
```text
GameBootLoader (Node, script: GameBootLoader.cs)
└── CanvasLayer (layer = 100)
    └── FadeLoadingScreen (Control, script: FadeLoadingScreen.cs, ProcessMode = Always)
```
1. Assign `SceneWorlds` (all your `SceneWorldResource` `.tres` files) and `_loadingScreen` on the `GameBootLoader` node in the Inspector.
2. Register `BootLoaderAutoload.tscn` in **Project Settings -> Globals -> Autoload**.

---

### Step 4: Create a Simple Main Scene (`GameRoot.tscn`)
Set your project's **Main Scene** to a lightweight `Node` (not your MainMenu directly!). `GameBootLoader` keeps `GetTree().CurrentScene` alive and swaps all of its children on every `ChangeScene` call.

```csharp
using EZBootLoader.BootLoader;
using Godot;

namespace MyGame.Boot;

public partial class GameRoot : Node
{
    public override async void _Ready()
    {
        // Await any async boot systems here (e.g., SaveService, GalleryAutoLoad)
        await GameBootLoader.Instance.ChangeScene(Scenes.MainMenu);
    }
}
```

---

### Step 5: Switch Scenes Anywhere in Gameplay or UI
```csharp
using EZBootLoader.BootLoader;

// With loading screen (default)
await GameBootLoader.Instance.ChangeScene(Scenes.GameScene);

// Without loading screen
await GameBootLoader.Instance.ChangeScene(Scenes.MainMenu, showLoadingScreen: false);

// Listen for completed transitions
GameBootLoader.Instance.OnSceneChanged += () => GD.Print("Scene transition complete!");
```

---

### How `ChangeScene` Executes
1. Resolves `GetTree().CurrentScene` as the persistent root container.
2. Sets `GetTree().Paused = true`.
3. If `showLoadingScreen` is `true` **and** a scene has already been loaded previously (`_currentScene != null`), calls `ShowLoadingScreen()` and awaits `OnFadeInAnimationComplete`.
4. Threaded-loads all distinct `PackedScene`s listed in the matching `SceneWorldResource` via `ResourceLoader.LoadThreadedRequest(...)`, polling once per process frame.
5. On success, `QueueFree()`s every existing child under `CurrentScene` and instantiates each loaded `PackedScene` as a child of `CurrentScene`.
6. Sets `GetTree().Paused = false`.
7. If `showLoadingScreen` is `true`, calls `HideLoadingScreen()` and awaits `OnFadeOutAnimationComplete`.
8. Records `_currentScene` and invokes `OnSceneChanged`.

---

### Gotchas to Remember
- **Your loading screen must have `ProcessMode = Always`.** `ChangeScene` pauses the `SceneTree` before calling `ShowLoadingScreen()`, so a loading screen with default `Inherit` mode will freeze and never emit `OnFadeInAnimationComplete`.
- **Both signals must always be emitted.** Failing to emit `OnFadeInAnimationComplete` or `OnFadeOutAnimationComplete` will cause `ChangeScene` to hang indefinitely.
- **The very first `ChangeScene` skips `ShowLoadingScreen()`.** On boot (`_currentScene == null`), only `HideLoadingScreen()` runs. Either start your loading screen visible on boot or pass `showLoadingScreen: false` for the initial load.
- **Never store persistent nodes as children of `CurrentScene`.** Every child of `GetTree().CurrentScene` is `QueueFree()`'d on each `ChangeScene`. Put persistent nodes in Autoloads instead.
- **Register a `.tscn` scene (not just `GameBootLoader.cs`) as the Autoload** so Inspector exports (`SceneWorlds` and `_loadingScreen`) are populated before `_Ready()`.
- **`SceneKey.ID` must match `SceneWorldResource.SceneID` exactly** (case-sensitive).
