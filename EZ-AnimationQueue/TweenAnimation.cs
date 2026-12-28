using System;
using Godot;

namespace MonsterBuilder_Prototype.addons.EZ_Godot_Kit.EZ_AnimationQueue;

public class TweenAnimation : IAnimation
{
    public event Action OnStart;
    public event Action OnEnd;

    private Node _tweenOwner;
    private Action<Tween> _aniamtion;

    public TweenAnimation(Node tweenOwner, Action<Tween> aniamtion)
    {
        _tweenOwner = tweenOwner;
        _aniamtion = aniamtion;
    }
    
    public void Start()
    {
        OnStart?.Invoke();
        var tween = _tweenOwner.CreateTween();
        _aniamtion?.Invoke(tween);

        if (!tween.HasTweeners())
        {
            Stop();
            return;
        }

        tween.Finished += Stop;
    }

    public void Stop()
    {
        OnEnd?.Invoke();
    }
}