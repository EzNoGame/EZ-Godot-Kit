using System;
using Godot;

namespace MonsterBuilder_Prototype.addons.EZ_Godot_Kit.EZ_AnimationQueue;

public class TweenAnimation : IAnimation
{
    public AnimationState State => _state;
    private AnimationState _state = AnimationState.Idle;
    
    public event Action<IAnimation> OnStart;
    public event Action<IAnimation> OnEnd;

    private readonly Node _tweenOwner;
    private readonly Action<Tween> _animation;
    private Tween _tween;

    public TweenAnimation(Node tweenOwner, Action<Tween> animation)
    {
        _tweenOwner = tweenOwner;
        _animation = animation;
    }
    
    public void Start()
    {
        if (_state != AnimationState.Idle)
        {
            GD.PrintErr("TweenAnimation state is " + _state.ToString());
            return;
        }
        
        _state = AnimationState.Running;
        OnStart?.Invoke(this);

        if (!GodotObject.IsInstanceValid(_tweenOwner) || !_tweenOwner.IsInsideTree())
        {
            GD.PrintErr("TweenAnimation owner is invalid or not inside scene tree.");
            End();
            return;
        }

        _tween = _tweenOwner.CreateTween();
        _animation?.Invoke(_tween);

        if (!_tween.HasTweeners())
        {
            _tween.Kill();
            _tween = null;
            End();
            return;
        }

        _tween.Finished += End;
        _tweenOwner.TreeExiting += OnOwnerTreeExiting;
    }

    private void OnOwnerTreeExiting()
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
            GD.PrintErr("TweenAnimation state is " + _state.ToString());
            return;
        }

        _state = AnimationState.End;
        Cleanup(killTween: false);
        OnEnd?.Invoke(this);
    }

    public void ForceStop()
    {
        if (_state != AnimationState.Running) return;

        _state = AnimationState.End;
        Cleanup(killTween: true);
        OnEnd?.Invoke(this);
    }

    private void Cleanup(bool killTween)
    {
        if (GodotObject.IsInstanceValid(_tweenOwner))
        {
            _tweenOwner.TreeExiting -= OnOwnerTreeExiting;
        }

        if (GodotObject.IsInstanceValid(_tween))
        {
            _tween.Finished -= End;
            if (killTween)
            {
                _tween.Kill();
            }
        }

        _tween = null;
    }
}