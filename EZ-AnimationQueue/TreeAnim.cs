using System;
using System.Threading;
using System.Threading.Tasks;
using Godot;

namespace EZAnimationQueue.AnimationQueue;

/// <summary>
/// Plays a named animation on an <see cref="AnimationPlayer"/> and completes only
/// once that animation has finished (or the task is cancelled).
/// </summary>
public class TreeAnim : IAnim
{
    private readonly AnimationPlayer _player;
    private readonly string _name;
    private readonly float _customBlend;

    public TreeAnim(AnimationPlayer player, string name, float customBlend = -1f)
    {
        _player = player ?? throw new ArgumentNullException(nameof(player));
        _name = name ?? throw new ArgumentNullException(nameof(name));
        _customBlend = customBlend;
    }

    public async Task Play(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        if (!_player.HasAnimation(_name))
            throw new ArgumentException($"AnimationPlayer has no animation '{_name}'.");

        var tcs = new TaskCompletionSource();

        void OnFinished(StringName finishedName)
        {
            // The player fires AnimationFinished for every clip it plays; only ours should complete the task.
            if (finishedName == _name)
                tcs.TrySetResult();
        }

        _player.AnimationFinished += OnFinished;

        // Cancellation stops the player and unblocks the awaiter.
        using var reg = ct.Register(() =>
        {
            _player.Stop();
            tcs.TrySetCanceled(ct);
        });

        try
        {
            _player.Play(_name, _customBlend);
            await tcs.Task;
        }
        finally
        {
            _player.AnimationFinished -= OnFinished;
        }
    }
}
