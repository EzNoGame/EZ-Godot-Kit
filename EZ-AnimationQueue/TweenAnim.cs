using System;
using System.Threading;
using System.Threading.Tasks;
using Godot;

namespace EZAnimationQueue.AnimationQueue;

/// <summary>
/// A finite, code-driven tween bound to its owner. Start playback on Godot's main thread.
/// Cancellation may be requested from any thread; tween cleanup stays on the main thread.
/// </summary>
public abstract class TweenAnim : IAnim
{
    protected Node Owner { get; }

    protected TweenAnim(Node owner)
    {
        Owner = owner ?? throw new ArgumentNullException(nameof(owner));
    }

    /// <summary>Declare finite tween steps. Do not kill or replace the supplied tween.</summary>
    protected abstract void Build(Tween tween);

    public async Task Play(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (OS.GetThreadCallerId() != OS.GetMainThreadId() || SynchronizationContext.Current == null)
            throw new InvalidOperationException("Tween playback requires Godot's main-thread synchronization context.");
        if (!GodotObject.IsInstanceValid(Owner) || !Owner.IsInsideTree() || Owner.IsQueuedForDeletion())
            throw new OperationCanceledException("The tween owner is leaving the scene tree.");

        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var tween = Owner.CreateTween();
        void OnFinished() => completion.TrySetResult();
        void OnOwnerExiting() => completion.TrySetCanceled();
        tween.Finished += OnFinished;
        Owner.TreeExiting += OnOwnerExiting;

        // This callback touches managed state only. The awaited continuation handles Godot cleanup.
        using var registration = ct.Register(() => completion.TrySetCanceled(ct));
        try
        {
            ct.ThrowIfCancellationRequested();
            Build(tween);
            await completion.Task;
            ct.ThrowIfCancellationRequested();
        }
        finally
        {
            if (GodotObject.IsInstanceValid(Owner)) Owner.TreeExiting -= OnOwnerExiting;
            if (GodotObject.IsInstanceValid(tween))
            {
                tween.Finished -= OnFinished;
                if (tween.IsValid()) tween.Kill();
            }
        }
    }
}
