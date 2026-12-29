using System;
using Godot;

namespace MonsterBuilder_Prototype.addons.EZ_Godot_Kit.EZ_AnimationQueue;

public class TweenAnimation : IAnimation
{
    public AnimationState State => _state;
    private AnimationState _state = AnimationState.Idle;
    
    public event Action<IAnimation> OnStart;
    public event Action<IAnimation> OnEnd;

    private Node _tweenOwner;
    private Action<Tween> _aniamtion;
    private Tween _tween;

    public TweenAnimation(Node tweenOwner, Action<Tween> aniamtion)
    {
        _tweenOwner = tweenOwner;
        _aniamtion = aniamtion;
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
        _tween = _tweenOwner.CreateTween();
        _aniamtion?.Invoke(_tween);

        if (!_tween.HasTweeners())
        {
            End();
            return;
        }

        _tween.Finished += End;
    }

    private void End()
    {
        if (_state != AnimationState.Running)
        {
            GD.PrintErr("Delay animation state is " + _state.ToString());
            return;
        }

        _state = AnimationState.End;
        _tween.Finished -= End;
        OnEnd?.Invoke(this);
    }

    public void ForceStop()
    {
        _tween.Kill();
        _state = AnimationState.End;
        _tween.Finished -= End;
        OnEnd?.Invoke(this);
    }
}