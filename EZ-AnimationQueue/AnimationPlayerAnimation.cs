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
            GD.PrintErr("Delay animation state is " + _state.ToString());
            return;
        }
        
        _state = AnimationState.Running;
        OnStart?.Invoke(this);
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
        
        _player.Play(_animationName);
        _player.AnimationFinished += Stop;
    }

    private void Stop(StringName animName)
    {
        _player.AnimationFinished -= Stop;
        End();
    }

    private void End()
    {
        if (_state != AnimationState.Running)
        {
            GD.PrintErr("Delay animation state is " + _state.ToString());
            return;
        }
        
        _state = AnimationState.End;
        OnEnd?.Invoke(this);
    }

    public void ForceStop()
    {
        _player.Stop(true); // keep consistent with tween animation, force stop should keep current state
        _state = AnimationState.End;
        OnEnd?.Invoke(this);
    }
}