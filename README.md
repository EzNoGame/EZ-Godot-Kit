# EZ-Godot-Kit

A modular collection of reusable **C# subsystems and editor tooling for Godot 4 (.NET)**. Drop the whole kit into `res://addons/` or pick only the modules you need to bootstrap scene loading, double-buffered saves, menus, item databases, entity-component architecture, and composable `async`/`await` animations.

---

## Requirements

- **Godot 4 (.NET / C#)** (`.uid` files included for Godot 4.4+)
- **.NET 8 / C# 11+** (uses features such as `static abstract` interface members and `record struct`)

---

## Modules

| Module | Dependencies | Documentation |
| --- | --- | --- |
| **EZ-Common** | None | [README](EZ-Common/README.md) |
| **EZ-Bootloader** | `EZ-Common` | [README](EZ-Bootloader/README.md) |
| **EZ-SaveSystem** | `EZ-Common` | [README](EZ-SaveSystem/README.md) |
| **EZ-Menus** | `EZ-Common`, `EZ-Bootloader`, `EZ-SaveSystem` | [README](EZ-Menus/README.md) |
| **EZ-ItemSystem** | `EZ-Common` *(pairs with `EZ-ItemGenerator`)* | [README](EZ-ItemSystem/README.md) |
| **EZ-ItemGenerator** | `EZ-ItemSystem` | [README](EZ-ItemGenerator/README.md) |
| **EZ-AnimationQueue** | `EZ-Common` | [README](EZ-AnimationQueue/README.md) |

### Module Dependencies

```mermaid
flowchart TD
    Common["EZ-Common"]
    Bootloader["EZ-Bootloader"]
    Save["EZ-SaveSystem"]
    Menus["EZ-Menus"]
    ItemSystem["EZ-ItemSystem"]
    ItemGen["EZ-ItemGenerator (EditorPlugin)"]
    AnimQueue["EZ-AnimationQueue"]

    Bootloader --> Common
    Save --> Common
    AnimQueue --> Common
    ItemSystem --> Common
    ItemGen --> ItemSystem
    Menus --> Common
    Menus --> Bootloader
    Menus --> Save
```

---

## Installation

1. Copy the desired `EZ-*` module folders into your Godot project's `res://addons/` directory (or clone/submodule this repository and copy the folders you need):

   ```text
   res://
   └── addons/
       ├── EZ-Common/            # Required by all runtime modules
       ├── EZ-Bootloader/
       ├── EZ-SaveSystem/
       ├── EZ-Menus/
       ├── EZ-ItemSystem/
       ├── EZ-ItemGenerator/     # Optional EditorPlugin
       └── EZ-AnimationQueue/
   ```

2. Build your C# solution in Godot (`Build` in the top-right toolbar or `dotnet build`).
3. Register the autoloads for the modules you use in **Project Settings -> Globals -> Autoload**.
4. *(If using `EZ-ItemGenerator`)* Create an empty `res://Generated/` folder, enable **ItemGenerator** in **Project Settings -> Plugins**, and click **Init** in the **Item Generator** dock once.

---

## Quick Start: Typical Boot Flow

When combining multiple modules together, register your autoloads and coordinate async startup inside a lightweight `GameRoot.tscn` set as your project's **Main Scene**:

1. **Register Autoloads** (**Project Settings -> Globals -> Autoload**):
   - Your `SaveAutoload.cs` (initializes `SaveService<PlayerProfile>`)
   - `GalleryAutoLoad.cs` (loads `EZ-ItemSystem` metadata asynchronously)
   - `AnimationQueueManager.cs` (global FIFO animation queue)
   - `BootLoaderAutoload.tscn` (scene with `GameBootLoader.cs` + your `AbstractLoadingScreen`)
   - `GameSettings.cs` *(if using `EZ-Menus`; see note below)*

2. **Await Async Startup in `GameRoot.cs` before entering the Main Menu**:

   ```csharp
   using EZBootLoader.BootLoader;
   using EZItemSystem.ItemSystem;
   using EZSaveSystem.SaveSystem;
   using Godot;

   namespace MyGame.Boot;

   public partial class GameRoot : Node
   {
       public override async void _Ready()
       {
           await SaveService<PlayerProfile>.Instance.Initialization;
           await GalleryAutoLoad.Instance.WaitUntilReadyAsync();

           await GameBootLoader.Instance.ChangeScene(Scenes.MainMenu);
       }
   }
   ```

Refer to each module's `README.md` for full setup instructions, code examples, and gotchas.

---

## Current Notes

- **`EZ-Menus` & `EZ-SaveSystem` compatibility:** `EZ-Menus/scripts/GameSettings.cs` currently targets an earlier `SaveManager` API rather than the generic `SaveService<TProfile>` API in `EZ-SaveSystem`. If you include `EZ-Menus` in your build, update `GameSettings.cs` to use `SaveService<TProfile>` (or your own persistence layer). See [EZ-Menus/README.md](EZ-Menus/README.md) for details.
- **`EZ-ItemSystem` requires `ItemRegistry` at compile time:** `GalleryAutoLoad` references `EZItemSystem.ItemSystem.ItemRegistry.RegisterAllItem(...)`. Either run `EZ-ItemGenerator`'s **Init** action to generate `res://Generated/ItemRegistry.g.cs` or provide your own `ItemRegistry` class before compiling.

---

## License

This project is licensed under the **[PolyForm Shield License 1.0.0](https://polyformproject.org/licenses/shield/1.0.0)** — see [LICENSE](LICENSE) for full terms.

You are free to use and modify EZ-Godot-Kit in your own projects (including commercial games), provided you do not use it to offer a competing product (such as reselling or repackaging the kit itself as a Godot template/addon).

Required Notice: Copyright (c) 2026 Eddie Zhang (https://github.com/EzNoGame/EZ-Godot-Kit)
