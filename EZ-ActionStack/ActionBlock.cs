using System;
using System.Collections.Generic;

namespace EZActionStack.ActionStack;

/// <summary>
/// A FIFO sequence of <see cref="IAction{TContext}"/> steps paired with a per-block typed blackboard
/// for passing intermediate values (e.g., selected targets, socket indices) between steps.
/// </summary>
public class ActionBlock<TContext>
{
    private uint _contextBatchSequence = 0;
    private readonly Dictionary<string, object> _contexts = new();
    private readonly Queue<IAction<TContext>> _actions = new();

    public bool IsEmpty => _actions.Count == 0;
    public int Count => _actions.Count;

    public void EnqueueAction(IAction<TContext> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        _actions.Enqueue(action);
    }

    public IAction<TContext> DequeueAction()
    {
        return _actions.Dequeue();
    }

    public void SetContext<T>(string key, T value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        _contexts[key] = value;
    }

    public bool TryGetContext<T>(string key, out T value)
    {
        if (key != null && _contexts.TryGetValue(key, out var raw) && raw is T typed)
        {
            value = typed;
            return true;
        }

        value = default;
        return false;
    }

    public uint TakeBatchSequence()
    {
        _contextBatchSequence++;
        return _contextBatchSequence;
    }

    public T GetContext<T>(string key, T defaultValue = default)
    {
        return TryGetContext<T>(key, out var value) ? value : defaultValue;
    }

    public T GetContext<T>(uint batchSequence, int selectionNumber)
    {
        return GetContext<T>("Batch_"+batchSequence+"_Selection_"+selectionNumber);
    }

    public bool HasContext(string key) => key != null && _contexts.ContainsKey(key);

    public bool RemoveContext(string key) => key != null && _contexts.Remove(key);
}
