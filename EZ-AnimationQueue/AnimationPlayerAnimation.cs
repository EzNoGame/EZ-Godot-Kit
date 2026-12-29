using System;
using Godot;

namespace MonsterBuilder_Prototype.addons.EZ_Godot_Kit.EZ_AnimationQueue;

public class AnimationPlayerAnimation : IAnimation
{
    public AnimationState State => _state;
    private AnimationState _state = AnimationState.Idle;
    
    public event Action<IAnimation> OnStart;
    public event Action<IAnimation> OnEnd;

    private readonly AnimationPlayer _player;
    private readonly string _animationName;
    
    public AnimationPlayerAnimation(AnimationPlayer animationPlayer, string animationName)
    {
        _player = animationPlayer;
        _animationName = animationName;
    }
    
    public void Start()
    {
        if (_state != AnimationState.Idle)
        {
            GD.PrintErr("AnimationPlayerAnimation state is " + _state.ToString());
            return;
        }
        
        _state = AnimationState.Running;
        OnStart?.Invoke(this);

        if (!GodotObject.IsInstanceValid(_player) || !_player.IsInsideTree())
        {
            GD.PrintErr("AnimationPlayerAnimation player is invalid or not inside scene tree.");
            End();
            return;
        }

        var anim = _player.GetAnimation(_animationName);

        if (anim == null)
        {
            GD.PrintErr("Animation player animation not found: " + _animationName);
            End();
            return;
        }
        
        if (anim.LoopMode != Animation.LoopModeEnum.None)
        {
            GD.PrintErr("AnimationPlayerAnimation does not support looping animation: " + _animationName);
            End();
            return;
        }
        
        _player.AnimationFinished += Stop;
        _player.TreeExiting += OnPlayerTreeExiting;
        _player.Play(_animationName);
    }

    private void Stop(StringName animName)
    {
        if (animName != _animationName) return;
        End();
    }

    private void OnPlayerTreeExiting()
    {
        if (_state == AnimationState.Running)
        {
            ForceStop();
        }
    }

    private void End()
    {
        if (_state != AnimationState.Running)
        {
            GD.PrintErr("AnimationPlayerAnimation state is " + _state.ToString());
            return;
        }
        
        _state = AnimationState.End;
        Cleanup(stopPlayer: false);
        OnEnd?.Invoke(this);
    }

    public void ForceStop()
    {
        if (_state != AnimationState.Running) return;

        _state = AnimationState.End;
        Cleanup(stopPlayer: true);
        OnEnd?.Invoke(this);
    }

    private void Cleanup(bool stopPlayer)
    {
        if (GodotObject.IsInstanceValid(_player))
        {
            _player.AnimationFinished -= Stop;
            _player.TreeExiting -= OnPlayerTreeExiting;
            if (stopPlayer)
            {
                _player.Stop(true); // keep consistent with tween animation, force stop should keep current state
            }
        }
    }
}