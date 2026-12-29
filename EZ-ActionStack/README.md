# EZ-ActionStack
- **EZ-ActionStack is a generic, `async`/`await`-based transactional action stack (LIFO blocks of FIFO steps) for turn-based gameplay, reactions/interrupts, and cancelable multi-step input flows in Godot C#.**

## Dependencies
- None (standalone module).

## Files
### IAction.cs (`EZActionStack.ActionStack`)
- Defines `IAction<TContext>` and `ActionOutcome` (`Success`, `Fizzled`, `Cancelled`, `Failure`):
  - `bool MutateState => true` — override to `false` for non-mutating prefix steps (such as target selection or confirmation prompts) that may be safely cancelled before any game state commits.
  - `Task<ActionOutcome> Execute(TContext ctx, ActionBlock<TContext> block, CancellationToken ct, bool hasMutatedState)` — executes the step against the shared `ctx` and its owning `block`.

### ActionBlock.cs (`EZActionStack.ActionStack`)
- FIFO queue of `IAction<TContext>` steps paired with a per-block typed blackboard (`SetContext<T>`, `TryGetContext<T>`, `GetContext<T>`, `HasContext`, `RemoveContext`) so earlier steps (e.g., selecting a target or socket) can pass values to later steps in the same block without circular references.

### ActionStack.cs (`EZActionStack.ActionStack`)
- LIFO stack of `ActionBlock<TContext>`s resolved via `await stack.Resolve(ctx, ct)`:
  - Any executing action or trigger listener can `PushBlock(reactionBlock)` onto the stack; the reaction block resolves completely (FIFO) before the interrupted block resumes.
  - Returning `ActionOutcome.Cancelled` before any `MutateState == true` action runs clears the stack and returns `false` from `Resolve(...)`.
  - Returning `ActionOutcome.Cancelled` *after* state has committed throws `InvalidOperationException`.
  - Guards against infinite loops (`MaxSteps`, default `500`) and accidental re-entrant `Resolve(...)` calls.

---

## How to use

### Step 1: Implement Actions Against Your Context Type
```csharp
using System.Threading;
using System.Threading.Tasks;
using EZActionStack.ActionStack;

namespace MyGame.Combat;

public sealed class SelectTargetAction : IAction<CombatContext>
{
    public bool MutateState => false; // Can be cancelled before state commits

    public async Task<ActionOutcome> Execute(
        CombatContext ctx,
        ActionBlock<CombatContext> block,
        CancellationToken ct,
        bool hasMutatedState)
    {
        var target = await ctx.Input.RequestTarget(canCancel: !hasMutatedState, ct);
        if (target == null)
            return ActionOutcome.Cancelled;

        block.SetContext("target", target);
        return ActionOutcome.Success;
    }
}

public sealed class DealDamageAction(int amount) : IAction<CombatContext>
{
    public Task<ActionOutcome> Execute(
        CombatContext ctx,
        ActionBlock<CombatContext> block,
        CancellationToken ct,
        bool hasMutatedState)
    {
        if (!block.TryGetContext<Unit>("target", out var target))
            return Task.FromResult(ActionOutcome.Failure);

        target.ApplyDamage(amount);
        return Task.FromResult(ActionOutcome.Success);
    }
}
```

### Step 2: Push Blocks and Resolve
```csharp
var stack = new ActionStack<CombatContext>();

var block = new ActionBlock<CombatContext>();
block.EnqueueAction(new SelectTargetAction());
block.EnqueueAction(new DealDamageAction(5));
stack.PushBlock(block);

bool committed = await stack.Resolve(combatContext, ct);
if (!committed)
{
    // Player cancelled before state mutated — re-prompt for a new command!
}
```

---

## Gotchas to Remember
- **Cancel is only valid before state commits.** Once any action with `MutateState == true` finishes, `hasMutatedState` becomes `true` for the rest of `Resolve(...)`, and returning `ActionOutcome.Cancelled` throws `InvalidOperationException`.
- **Reserve `ActionOutcome.Failure` for invalid/unexpected states.** Normal gameplay no-ops (e.g., an AOE finding no valid targets, or a target removed by an earlier trigger before the action resolves) should return `ActionOutcome.Fizzled` — it skips the action quietly without logging a warning or marking state as mutated.
- **Do not call `Resolve(...)` recursively from inside an action.** To run follow-up or reactive effects immediately, call `stack.PushBlock(reactionBlock)` instead—the active `Resolve` loop will execute the new block next before resuming the current one.
