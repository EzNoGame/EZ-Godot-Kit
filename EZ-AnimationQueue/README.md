# EZ-AnimationQueue
- **EZ-AnimationQueue is a composable, `async`/`await`-based animation queue and combinator DSL for Godot C#, supporting serial FIFO playback, immediate playback, `Tween`s, `AnimationPlayer` clips, and clean cancellation.**

## Dependencies
- **EZ-Common** (`EZecs.Common`) — `AnimationQueueManager` inherits `GameAutoload<AnimationQueueManager>`.

## Files
### Anim.cs (`EZAnimationQueue.AnimationQueue`)
- Defines `IAnim` (`Task Play(CancellationToken ct)`), `ParallelMode` (`WaitAll`, `WaitAny`), `NamedAnimEntry(string Name, IAnim Anim)`, and the built-in combinators & leaf animations:
  - `SequenceAnimation` — plays children strictly one after another.
  - `ParallelAnimation` — starts all children together and awaits `Task.WhenAll` (`WaitAll`) or `Task.WhenAny` (`WaitAny`).
  - `ParallelWaitSpecificAnim` — starts all named children together, completes as soon as the specified named animation finishes, and observes the remaining tasks so errors are logged via `GD.PushError`.
  - `DelayAnimation` — waits for a duration in seconds via `Task.Delay`.
  - `CallbackAnimation` — executes a synchronous `Action`.
- Provides the `Anim` static factory class:
  - `Anim.Seq(params IAnim[] anims)`
  - `Anim.Para(ParallelMode mode, params IAnim[] anims)`
  - `Anim.ParaSpec(string name, params NamedAnimEntry[] anims)`
  - `Anim.Delay(float seconds)`
  - `Anim.Do(Action action)`
  - `Anim.Tree(AnimationPlayer player, string name, float customBlend = -1f)`

### TweenAnim.cs (`EZAnimationQueue.AnimationQueue`)
- Abstract `IAnim` base class for finite, code-driven Godot `Tween` animations bound to a Godot `Node` (`Owner`).
- Enforces main-thread execution, validates `Owner` is alive and inside the scene tree, cancels automatically if `Owner` exits the tree or `ct` is cancelled, and kills the `Tween` in `finally`.

### TreeAnim.cs (`EZAnimationQueue.AnimationQueue`)
- `IAnim` wrapper around `AnimationPlayer.Play(name, customBlend)` that completes only when `AnimationFinished` fires for that specific clip name.
- Stops the `AnimationPlayer` and cancels the task if `ct` is cancelled; throws `ArgumentException` if the clip does not exist.

### AnimationQueueManager.cs (`EZAnimationQueue.AnimationQueue`)
- `GameAutoload<AnimationQueueManager>` singleton providing a global FIFO animation queue:
  - `Enqueue(IAnim anim, CancellationToken ct = default)` — fire-and-forget; errors are logged via `GD.PushError`, cancellations are ignored.
  - `EnqueueAsync(IAnim anim, CancellationToken ct = default)` — returns a `Task` that completes after the queued animation finishes (or propagates cancellation/exceptions).
  - `PlayNow(IAnim anim, CancellationToken ct = default)` — runs an `IAnim` immediately, bypassing the queue.
- Cancels all active and queued entries automatically on `_ExitTree()`.

---

## How to use

### Step 1: Register `AnimationQueueManager` as an Autoload
Register `AnimationQueueManager.cs` in **Project Settings -> Globals -> Autoload**.

---

### Step 2: Create Custom `TweenAnim` Subclasses
Subclass `TweenAnim` and override `Build(Tween tween)` to declare finite tween steps:

```csharp
using EZAnimationQueue.AnimationQueue;
using Godot;

namespace MyGame.Animations;

public sealed class MoveToAnim : TweenAnim
{
    private readonly Node2D _target;
    private readonly Vector2 _destination;
    private readonly float _duration;

    public MoveToAnim(Node2D target, Vector2 destination, float duration) : base(target)
    {
        _target = target;
        _destination = destination;
        _duration = duration;
    }

    protected override void Build(Tween tween)
    {
        tween.TweenProperty(_target, "global_position", _destination, _duration)
             .SetTrans(Tween.TransitionType.Cubic)
             .SetEase(Tween.EaseType.Out);
    }
}
```

---

### Step 3: Compose Animations with `Anim`
Combine custom `TweenAnim`s, `AnimationPlayer` clips, callbacks, delays, and parallel groups into a single `IAnim` tree:

```csharp
using EZAnimationQueue.AnimationQueue;
using Godot;

var attackSequence = Anim.Seq(
    new MoveToAnim(attacker, targetPos, 0.2f),
    Anim.Para(
        ParallelMode.WaitAll,
        Anim.Tree(attackerAnimPlayer, "slash"),
        Anim.Do(() => AudioManager.PlaySlashSfx())
    ),
    Anim.Delay(0.15f),
    new MoveToAnim(attacker, startPos, 0.25f)
);
```

When you want several animations to start simultaneously but proceed as soon as one specific animation finishes (e.g., continue gameplay after the hit impact while lingering VFX finish on their own):

```csharp
var impact = Anim.ParaSpec(
    "hit",
    new NamedAnimEntry("hit", Anim.Tree(enemyAnimPlayer, "hit_flash")),
    new NamedAnimEntry("particles", new FadeOutParticlesAnim(vfxNode, 1.2f))
);
```

---

### Step 4: Queue or Play Immediately
```csharp
var queue = AnimationQueueManager.Instance;

// Fire-and-forget: runs after any previously queued animations complete
queue.Enqueue(attackSequence);

// Awaitable: completes when this queued animation finishes
await queue.EnqueueAsync(attackSequence, cancellationToken);

// Bypass the queue and play immediately (e.g., ambient UI feedback)
await queue.PlayNow(new MoveToAnim(banner, bannerPos, 0.3f), cancellationToken);
```

---

### Gotchas to Remember
- **Always submit/start animations on Godot's main thread.** `Enqueue`, `EnqueueAsync`, `PlayNow`, and `TweenAnim.Play` throw `InvalidOperationException` if called off the main thread. (`TweenAnim` *does* allow cancellation to be requested from another thread.)
- **Keep `TweenAnim.Build(Tween)` finite.** Do not call `tween.SetLoops()` without a finite count, and do not `Kill()` or replace the supplied `Tween`, or `Play()` will hang forever.
- **`Anim.Delay` uses `Task.Delay` (real wall-clock time).** It ignores `Engine.TimeScale` and `SceneTree.Paused`. If you need pause-aware or time-scaled delays, create a `TweenAnim` using `tween.TweenInterval(seconds)`.
- **`ParallelMode.WaitAny` and `Anim.ParaSpec` do not cancel sibling animations.** Unfinished siblings keep running to completion in the background.
- **Cancel `TreeAnim` on the main thread.** `TreeAnim`'s cancellation callback invokes `_player.Stop()` directly.
- **Queued roots run strictly one at a time.** If you want multiple animations to overlap inside the queue, wrap them in `Anim.Para(...)` or `Anim.ParaSpec(...)` inside a single enqueued root—or use `PlayNow(...)`.
