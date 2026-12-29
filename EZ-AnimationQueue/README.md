# EZ-AnimationQueue
An event-driven, DAG-based animation system for Godot C#. Compose `Tween`s, `AnimationPlayer` clips, delays, custom animations, and nested sub-graphs into complex dependency graphs using `AnimationBuilder`.

Namespace: `MonsterBuilder_Prototype.addons.EZ_Godot_Kit.EZ_AnimationQueue`

---

## 1. Creating Animations

Every animation implements `IAnimation` and follows a one-shot lifecycle: `Idle → Running → End`.

### Built-in Leaf Animations

#### `TweenAnimation`
Runs a Godot `Tween` bound to an owning `Node`. Automatically cleans up if the owner exits the scene tree.

```csharp
var lunge = new TweenAnimation(attackerNode, tween =>
{
    tween.TweenProperty(attackerNode, "global_position", targetPos, 0.2f)
         .SetTrans(Tween.TransitionType.Cubic)
         .SetEase(Tween.EaseType.Out);
});
```

#### `AnimationPlayerAnimation`
Plays a finite (non-looping) clip on an `AnimationPlayer` and finishes when that specific clip completes.

```csharp
var slash = new AnimationPlayerAnimation(attackerAnimPlayer, "slash");
```

#### `DelayAnimation`
Waits for a duration in seconds using Godot's `SceneTreeTimer` (pause-aware; `<= 0` finishes immediately).

```csharp
var pause = new DelayAnimation(0.15f);
```

#### Custom `IAnimation`
Implement `IAnimation` for custom actions (instant callbacks, particle triggers, shaders, etc.):
- `AnimationState State { get; }` (`Idle`, `Running`, `End`)
- `event Action<IAnimation> OnStart;` / `event Action<IAnimation> OnEnd;`
- `void Start()` — guard `State == AnimationState.Idle`, transition to `Running`, invoke `OnStart`, and eventually transition to `End` and invoke `OnEnd`.
- `void ForceStop()` — guard `State == AnimationState.Running`, cancel any pending work, transition to `End`, and invoke `OnEnd`.

*(Tip: `AnimationGraph` itself implements `IAnimation`, so any built graph can be nested inside another `AnimationBuilder`.)*

---

## 2. Building Graphs with `AnimationBuilder`

Use `AnimationBuilder` to wire animations together without touching internal graph structures.

### Quick One-Liners (`Sequence` & `Parallel`)

```csharp
// Play A -> B -> C in order
AnimationGraph seq = AnimationBuilder.Sequence(windup, slash, recoil);

// Play all at once and finish when all complete
AnimationGraph para = AnimationBuilder.Parallel(hitFlash, screenShake, damagePop);
```

### Custom Dependency Graphs

| Method | Purpose |
| --- | --- |
| `Start()` | Reset the builder to start constructing a new graph. |
| `AddAnimation(anim, mode = WaitMode.ALL, isBlocking = true)` | Add an animation and return its `GraphNodeHandle`. `WaitMode.ALL` waits for all incoming links; `WaitMode.ANY` starts as soon as any incoming link finishes. Set `isBlocking: false` for fire-and-forget effects that shouldn't delay graph completion. |
| `AddConnection(target, incoming)` | Make `target` wait for `incoming` (`incoming → target`). |
| `Chain(params GraphNodeHandle[] nodes)` | Link handles sequentially (`nodes[0] → nodes[1] → ...`). |
| `CreateAndGate(params GraphNodeHandle[] handles)` | Create a zero-duration join that completes when **all** given handles finish. |
| `CreateOrGate(params GraphNodeHandle[] handles)` | Create a zero-duration join that completes when **any** given handle finishes. |
| `Build()` | Return the constructed `AnimationGraph`. |

### Full Example

```csharp
var builder = new AnimationBuilder();
builder.Start();

var windup   = builder.AddAnimation(new TweenAnimation(attacker, t => t.TweenProperty(attacker, "position", windupPos, 0.15f)));
var slash    = builder.AddAnimation(new AnimationPlayerAnimation(attackerPlayer, "slash"));
var hitVfx   = builder.AddAnimation(new AnimationPlayerAnimation(vfxPlayer, "blood_burst"), isBlocking: false);
var hitShake = builder.AddAnimation(new TweenAnimation(camera, t => t.TweenProperty(camera, "offset", Vector2.Zero, 0.2f)));
var timeout  = builder.AddAnimation(new DelayAnimation(0.5f));
var recoil   = builder.AddAnimation(new TweenAnimation(attacker, t => t.TweenProperty(attacker, "position", startPos, 0.2f)), WaitMode.ANY);

// windup -> slash, and windup -> hitVfx (non-blocking)
builder.Chain(windup, slash);
builder.AddConnection(hitVfx, windup);
builder.AddConnection(hitShake, slash);

// Mixed logic: start recoil when (slash AND hitShake) OR timeout finishes
var impactDone = builder.CreateAndGate(slash, hitShake);
builder.AddConnection(recoil, impactDone);
builder.AddConnection(recoil, timeout);

AnimationGraph attackGraph = builder.Build();
```

---

## 3. Running and Stopping a Graph

```csharp
attackGraph.OnStart += _ => GD.Print("Attack started");
attackGraph.OnEnd   += _ => GD.Print("Attack finished");

// Start all root animations (nodes with no incoming connections)
attackGraph.Start();

// Cancel mid-flight: stops all currently running animations and prevents downstream ones from starting
attackGraph.ForceStop();
```

---

## Gotchas to Remember
- **Animations and graphs are one-shot.** Once `State` reaches `End`, calling `Start()` again does nothing—create a fresh graph to replay.
- **Keep leaf animations finite.** `AnimationPlayerAnimation` rejects looping clips, and `TweenAnimation` should not use infinite `SetLoops()`.
- **Natural end vs. `ForceStop()`.** A graph finishes naturally once every `isBlocking: true` animation ends (any still-running `isBlocking: false` animations continue on their own). `ForceStop()` disconnects downstream triggers, immediately force-stops all currently running animations, and fires `OnEnd`.
- **Cycles are rejected.** If a graph contains a cycle, `Start()` logs an error, transitions immediately to `End`, and fires `OnEnd` without starting any nodes.
- **Godot node validity.** `TweenAnimation` and `AnimationPlayerAnimation` must run on Godot's main thread while their target nodes are valid and inside the scene tree; if a target node exits the tree mid-animation, the leaf force-stops cleanly so the graph won't hang.
