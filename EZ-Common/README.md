# EZ-Common
- **EZ-Common is the shared architectural foundation for the EZ-Godot-Kit subsystems, providing three singleton base patterns (`GameAutoload<T>`, `Controller<T>`, `Service<T>`) and a lightweight node-based Entity-Component system.**

## Files
### GameAutoload.cs (`EZecs.Common`)
- Generic `Node` singleton (`GameAutoload<T> where T : GameAutoload<T>, new()`) intended to be registered in **Project Settings -> Globals -> Autoload**.
- Sets `Instance` in `_EnterTree()`, frees duplicate instances via `QueueFree()`, and clears `Instance` in `_ExitTree()`.
- Naming convention: `Game*` (or `*Autoload`).

### Controller.cs (`EZecs.Common`)
- Generic `Node` singleton (`Controller<T> where T : Controller<T>, new()`) scoped to a single scene (e.g., UI managers, level controllers, `MainMenuController`).
- Sets `Instance` when entering the scene tree, frees duplicates, and clears `Instance` when leaving the scene tree.
- Naming convention: ends with `Controller`.

### Service.cs (`EZecs.Common`)
- Pure C# (non-`Node`) singleton base (`Service<T> where T : Service<T>, new()`) for systems that do not need Godot scene-tree callbacks (e.g., `SaveService<TProfile>`).
- Provides `Initialize()`, `Initialize(T instance)`, `Free()`, and an overridable `protected virtual void Init()` hook.
- Naming convention: ends with `Service`.

### IEntity.cs (`EZecs.Common`)
- Interface for entities that own child components: exposes `List<IComponent> Components` and `T GetComponent<T>() where T : class, IComponent`.

### IComponent.cs (`EZecs.Common`)
- Interface for components attached as direct child nodes of an `IEntity`.
- Exposes `IEntity Parent { get; set; }`, default `Init(IEntity parent)`, and default empty `Update(double delta)` / `FixedUpdate(double delta)` hooks.
- Components can inherit from any Godot `Node` type and should use `Update` / `FixedUpdate` rather than `_Process` / `_PhysicsProcess`.

### AbstractGameplayEntity.cs *(global namespace)*
- Base `Node2D` implementing `IEntity`.
- In `_Ready()`, discovers all direct child nodes implementing `IComponent` and calls `Init(this)`.
- Drives every component's `Update(delta)` in `_Process` and `FixedUpdate(delta)` in `_PhysicsProcess`.

### AbstractUIEntity.cs (`EZecs.Common`)
- Base `Control` implementing `IEntity` with the same direct-child `IComponent` discovery and `Update` / `FixedUpdate` dispatch as `AbstractGameplayEntity`.
- Automatically binds the first direct `Control` child (`_layoutChild`) to `LayoutPreset.FullRect` and forwards `_GetMinimumSize()` / `MinimumSizeChanged` so the entity wrapper stays transparent to parent Godot `Container`s.

---

## How to use

### Choosing the Right Singleton Base
| Base Class | Inherits `Node`? | Lifetime | Use Case |
| --- | --- | --- | --- |
| `GameAutoload<T>` | Yes | Entire game (Godot Autoload) | `GameBootLoader`, `GalleryAutoLoad`, `AnimationQueueManager` |
| `Controller<T>` | Yes | Active scene | `MainMenuController`, HUD manager, combat controller |
| `Service<T>` | No | Manual (`Initialize()` / `Free()`) | `SaveService<TProfile>`, data/math/IO services |

---

### Step 1: Creating Singletons

#### Autoload (`GameAutoload<T>`)
Register the script (or a `.tscn` scene with this script attached) in **Project Settings -> Globals -> Autoload**:

```csharp
using EZecs.Common;

namespace MyGame;

public partial class GameAudio : GameAutoload<GameAudio>
{
    public override void _Ready()
    {
        base._Ready();
        // Access anywhere via GameAudio.Instance
    }
}
```

#### Scene Controller (`Controller<T>`)
Attach to a `Node` inside a specific scene:

```csharp
using EZecs.Common;

namespace MyGame.UI;

public partial class HudController : Controller<HudController>
{
    public void SetHealth(int hp) { /* ... */ }
}
```

#### Pure C# Service (`Service<T>`)
Initialize explicitly (typically from a boot autoload) and clean up with `Free()` if needed:

```csharp
using EZecs.Common;

namespace MyGame.Services;

public class AudioRoutingService : Service<AudioRoutingService>
{
    protected override void Init()
    {
        base.Init();
        // One-time setup
    }
}

// Startup:
AudioRoutingService.Initialize();
// Access:
var service = AudioRoutingService.Instance;
```

---

### Step 2: Building Entities and Components

#### 1. Create a Component
Inherit from whichever Godot `Node` type fits the component, and implement `IComponent`:

```csharp
using EZecs.Common;
using Godot;

namespace MyGame.Components;

public partial class HealthComponent : Node, IComponent
{
    [Export] public int MaxHp { get; set; } = 100;
    public int CurrentHp { get; private set; }

    public IEntity Parent { get; set; }

    public void Init(IEntity parent)
    {
        Parent = parent;
        CurrentHp = MaxHp;
    }

    public void Update(double delta)
    {
        // Driven by the owning entity's _Process
    }
}
```

#### 2. Attach Components Under a Gameplay or UI Entity
In your scene tree, place `IComponent` nodes as **direct children** of a node inheriting `AbstractGameplayEntity` (2D) or `AbstractUIEntity` (UI):

```text
Player (PlayerEntity : AbstractGameplayEntity)
├── HealthComponent (Node, IComponent)
├── MovementComponent (Node, IComponent)
└── Sprite2D
```

```csharp
using MyGame.Components;

public partial class PlayerEntity : AbstractGameplayEntity
{
    public override void _Ready()
    {
        base._Ready(); // Discovers & initializes all direct IComponent children
        var health = GetComponent<HealthComponent>();
    }
}
```

For UI entities, place your layout root (`PanelContainer`, `VBoxContainer`, etc.) as the first `Control` child under `AbstractUIEntity`, alongside any non-`Control` `IComponent` nodes:

```text
ItemCard (ItemCardEntity : AbstractUIEntity)
├── PanelContainer                  # First Control child -> auto FullRect & min-size forwarding
│   └── ...
└── HoverEffectComponent (Node, IComponent)
```

---

### Gotchas to Remember
- **Always call `base._EnterTree()`, `base._ExitTree()`, and `base._Ready()`** when overriding them in subclasses, otherwise `Instance` registration or component discovery won't run.
- **`AbstractGameplayEntity` is in the global namespace** (not `EZecs.Common`), whereas `AbstractUIEntity` and all other classes in this folder are in `EZecs.Common`.
- **Only direct children are registered as components** during `_Ready()`. Grandchildren or components added dynamically at runtime won't be picked up automatically.
- **Avoid `_Process` / `_PhysicsProcess` inside `IComponent` nodes**—put per-frame logic in `Update(double delta)` and `FixedUpdate(double delta)` so the entity owns the update order.
- **`GameAutoload<T>`, `Controller<T>`, and `Service<T>` require a public parameterless constructor** (`where T : ..., new()`). For `Service<T>` with custom construction, pass a constructed instance to `Initialize(T instance)`.
