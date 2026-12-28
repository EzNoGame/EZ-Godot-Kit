using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Godot;

namespace EZAnimationQueue.AnimationQueue;

public interface IAnim
{
    Task Play(CancellationToken ct);
}

public class SequenceAnimation : IAnim
{
    private readonly IAnim[] _anims;

    public SequenceAnimation(params IAnim[] anims)
    {
        _anims = anims;
    }

    public async Task Play(CancellationToken ct)
    {
        foreach (var anim in _anims)
        {
            ct.ThrowIfCancellationRequested();
            await anim.Play(ct);
        }
    }
}

public class DelayAnimation : IAnim
{
    private readonly float _seconds;

    public DelayAnimation(float seconds)
    {
        _seconds = seconds;
    }

    public async Task Play(CancellationToken ct)
    {
        await Task.Delay((int)(_seconds * 1000), ct);
    }
}

public enum ParallelMode
{
    WaitAll,
    WaitAny,
}
public class ParallelAnimation : IAnim
{
    private ParallelMode _mode;
    private readonly IAnim[] _anims;

    public ParallelAnimation(ParallelMode mode, params IAnim[] anims)
    {
        _anims = anims;
        _mode = mode;
    }

    public async Task Play(CancellationToken ct)
    {
        var tasks = new Task[_anims.Length];
        for (int i = 0; i < _anims.Length; i++)
        {
            tasks[i] = PlayChild(_anims[i], ct);
        }

        switch (_mode)
        {
            case ParallelMode.WaitAll:
                await Task.WhenAll(tasks);
                break;
            case ParallelMode.WaitAny:
                await Task.WhenAny(tasks);
                break;
        }
    }

    private static async Task PlayChild(IAnim anim, CancellationToken ct)
    {
        // Capture synchronous failures as tasks so WaitAll still waits for its other children.
        ct.ThrowIfCancellationRequested();
        await anim.Play(ct);
    }
}

public class CallbackAnimation : IAnim
{
    private readonly Action _action;

    public CallbackAnimation(Action action)
    {
        _action = action;
    }

    public Task Play(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        _action?.Invoke();
        return Task.CompletedTask;
    }
}

public readonly record struct NamedAnimEntry(string Name, IAnim Anim);

public class ParallelWaitSpecificAnim : IAnim
{
    private readonly NamedAnimEntry[] _anims;
    private string _nameToWaitFor;

    public ParallelWaitSpecificAnim(string name, params NamedAnimEntry[] anims)
    {
        _anims = anims;
        _nameToWaitFor = name;
    }

    public async Task Play(CancellationToken ct)
    {
        using var frameCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var frameCt = frameCts.Token;
        var tasks = new Dictionary<string, Task>(_anims.Length);
        foreach (var child in _anims)
        {
            tasks[child.Name] = child.Anim.Play(frameCt);
        }
        
        if (tasks.TryGetValue(_nameToWaitFor, out var waitTask))
        {
            await waitTask;
        }
        
        _ = Observe(tasks.Values);
    }
    
    private static async Task Observe(IEnumerable<Task> tasks)
    {
        try { await Task.WhenAll(tasks); }
        catch (Exception ex) { GD.PushError(ex.ToString()); }
    }
}

//test changes

public static class Anim
{
    public static IAnim Seq(params IAnim[] anims) => new SequenceAnimation(anims);
    public static IAnim Delay(float seconds) => new DelayAnimation(seconds);
    public static IAnim Para(ParallelMode mode, params IAnim[] anims) => new ParallelAnimation(mode, anims);
    public static IAnim Do(Action action) => new CallbackAnimation(action);
    public static IAnim ParaSpec(string name, params NamedAnimEntry[] anims) => new ParallelWaitSpecificAnim(name, anims);
    public static IAnim Tree(AnimationPlayer player, string name, float customBlend = -1f) => new TreeAnim(player, name, customBlend);
}


