using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using EZecs.Common;
using Godot;

namespace EZAnimationQueue.AnimationQueue;

/// <summary>Submit on Godot's main thread. Each queued root completes before the next starts.</summary>
public partial class AnimationQueueManager : GameAutoload<AnimationQueueManager>
{
    private readonly Queue<Entry> _queue = new();
    private readonly CancellationTokenSource _lifetime = new();
    private bool _isDraining;

    public void Enqueue(IAnim anim, CancellationToken ct = default)
        => _ = Observe(EnqueueAsync(anim, ct));

    /// <summary>Completes after playback and cleanup, or propagates cancellation/failure.</summary>
    public Task EnqueueAsync(IAnim anim, CancellationToken ct = default)
    {
        RequireMainThread();
        ArgumentNullException.ThrowIfNull(anim);
        if (!IsInsideTree() || _lifetime.IsCancellationRequested)
            throw new InvalidOperationException("The animation queue must be inside the scene tree.");
        if (ct.IsCancellationRequested) return Task.FromCanceled(ct);

        var entry = new Entry(anim, CancellationTokenSource.CreateLinkedTokenSource(ct, _lifetime.Token));
        _queue.Enqueue(entry);
        if (!_isDraining)
        {
            _isDraining = true;
            _ = DrainLoop();
        }
        return entry.Completion.Task;
    }

    public Task PlayNow(IAnim anim, CancellationToken ct = default)
    {
        RequireMainThread();
        ct.ThrowIfCancellationRequested();
        return anim.Play(ct);
    }

    public override void _ExitTree()
    {
        _lifetime.Cancel();
        while (_queue.TryDequeue(out var entry))
        {
            entry.Completion.TrySetCanceled(entry.Cancellation.Token);
            entry.Cancellation.Dispose();
        }
        _lifetime.Dispose();
        base._ExitTree();
    }

    private async Task DrainLoop()
    {
        try
        {
            while (_queue.TryDequeue(out var entry))
            {
                var ct = entry.Cancellation.Token;
                try
                {
                    ct.ThrowIfCancellationRequested();
                    await entry.Anim.Play(ct);
                    ct.ThrowIfCancellationRequested();
                    entry.Completion.TrySetResult();
                }
                catch (OperationCanceledException)
                {
                    entry.Completion.TrySetCanceled(ct);
                }
                catch (Exception ex)
                {
                    entry.Completion.TrySetException(ex);
                }
                finally
                {
                    entry.Cancellation.Dispose();
                }
            }
        }
        finally
        {
            _isDraining = false;
        }
    }

    private static async Task Observe(Task task)
    {
        try { await task; }
        catch (OperationCanceledException) { }
        catch (Exception ex) { GD.PushError(ex.ToString()); }
    }

    private static void RequireMainThread()
    {
        if (OS.GetThreadCallerId() != OS.GetMainThreadId())
            throw new InvalidOperationException("Animation playback must start on Godot's main thread.");
    }

    private sealed class Entry(IAnim anim, CancellationTokenSource cancellation)
    {
        public IAnim Anim { get; } = anim;
        public CancellationTokenSource Cancellation { get; } = cancellation;
        public TaskCompletionSource Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
