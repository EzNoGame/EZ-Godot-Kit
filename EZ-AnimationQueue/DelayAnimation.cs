using System;
using System.Diagnostics;
using Godot;

namespace MonsterBuilder_Prototype.addons.EZ_Godot_Kit.EZ_AnimationQueue;

public class DelayAnimation : IAnimation
{
    public event Action OnStart;
    public event Action OnEnd;
    
    private float _duration;
    
    private SceneTreeTimer _timer;

    public DelayAnimation(float duration)
    {
        _duration = duration;
    }
    
    public void Start()
    {
        var sceneTree = Engine.GetMainLoop() as SceneTree;
        _timer = sceneTree.CreateTimer(_duration);
        _timer.Timeout += Stop;
    }

    public void Stop()
    {
        _timer.Timeout -= Stop;
        OnEnd?.Invoke();
    }
}