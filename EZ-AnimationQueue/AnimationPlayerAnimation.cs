using System;
using Godot;

namespace MonsterBuilder_Prototype.addons.EZ_Godot_Kit.EZ_AnimationQueue;

public class AnimationPlayerAnimation : IAnimation
{
    public event Action OnStart;
    public event Action OnEnd;

    private readonly AnimationPlayer _player;
    private readonly string _animationName;
    
    public AnimationPlayerAnimation(AnimationPlayer animationPlayer, string animationName)
    {
        _player = animationPlayer;
        _animationName = animationName;
    }
    
    public void Start()
    {
        OnStart?.Invoke();
        var anim = _player.GetAnimation(_animationName);

        if (anim == null)
        {
            GD.PrintErr("Animation player animation not found: " + _animationName);
            Stop();
            return;
        }
        
        if (anim.LoopMode != Animation.LoopModeEnum.None)
        {
            GD.PrintErr("AnimationPlayerAnimation does not support looping animation: " + _animationName);
            Stop();
            return;
        }
        
        _player.Play(_animationName);
        _player.AnimationFinished += Stop;
    }

    private void Stop(StringName animName)
    {
        _player.AnimationFinished -= Stop;
        Stop();
    }

    public void Stop()
    {
        OnEnd?.Invoke();
    }
}