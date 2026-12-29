using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Godot;

namespace EZActionStack.ActionStack;

/// <summary>
/// LIFO stack of <see cref="ActionBlock{TContext}"/>s where steps inside each block execute FIFO.
/// Supports pre-commit cancellation (<see cref="IAction{TContext}.MutateState"/> == false) and
/// nested reaction/interrupt blocks pushed during execution.
/// </summary>
public class ActionStack<TContext>
{
    private readonly Stack<ActionBlock<TContext>> _stack = new();
    private IAction<TContext> _currentAction;
    private bool _isResolving;

    public int MaxSteps { get; }
    public bool IsResolving => _isResolving;
    public bool ContainsPendingActions => _stack.Count > 0 || _currentAction != null;

    public ActionStack(int maxSteps = 500)
    {
        if (maxSteps <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxSteps), "MaxSteps must be positive.");

        MaxSteps = maxSteps;
    }

    public void PushBlock(ActionBlock<TContext> block)
    {
        ArgumentNullException.ThrowIfNull(block);
        _stack.Push(block);
    }

    public void Clear()
    {
        if (_isResolving)
            throw new InvalidOperationException("Cannot clear ActionStack while it is resolving.");

        _stack.Clear();
    }

    /// <summary>
    /// Resolves all queued blocks until empty.
    /// Returns <c>true</c> if resolution completed, or <c>false</c> if cancelled before any state mutation committed.
    /// </summary>
    public async Task<bool> Resolve(TContext ctx, CancellationToken ct = default)
    {
        if (_isResolving)
            throw new InvalidOperationException("ActionStack is already resolving.");

        _isResolving = true;
        int step = 0;
        bool hasMutatedState = false;

        try
        {
            while (_stack.Count > 0)
            {
                ct.ThrowIfCancellationRequested();

                var topBlock = _stack.Peek();
                if (topBlock.IsEmpty)
                {
                    _stack.Pop();
                    continue;
                }

                step++;
                if (step > MaxSteps)
                    throw new InvalidOperationException($"ActionStack exceeded {MaxSteps} steps; possible infinite loop.");

                var action = topBlock.DequeueAction();
                _currentAction = action;
                ActionOutcome outcome;
                try
                {
                    outcome = await action.Execute(ctx, topBlock, ct, hasMutatedState);
                }
                finally
                {
                    _currentAction = null;
                }

                if (outcome == ActionOutcome.Cancelled)
                {
                    if (hasMutatedState)
                        throw new InvalidOperationException("Cannot cancel after state has committed.");

                    _stack.Clear();
                    return false;
                }

                if (outcome == ActionOutcome.Fizzled)
                    continue;

                if (outcome == ActionOutcome.Failure)
                {
                    GD.PushWarning(
                        $"{action.GetType().Name} failed. Reserve ActionOutcome.Failure for unexpected/invalid state; return ActionOutcome.Fizzled for normal gameplay no-ops.");
                }

                if (action.MutateState)
                    hasMutatedState = true;
            }

            return true;
        }
        finally
        {
            _currentAction = null;
            _isResolving = false;
        }
    }
}
