using System;
using System.Diagnostics;
using Godot;

namespace MonsterBuilder_Prototype.addons.EZ_Godot_Kit.EZ_AnimationQueue;

public class DelayAnimation : IAnimation
{
    public AnimationState State => _state;
    private AnimationState _state = AnimationState.Idle;
    
    public event Action<IAnimation> OnStart;
    public event Action<IAnimation> OnEnd;
    
    private float _duration;
    
    private SceneTreeTimer _timer;

    public DelayAnimation(float duration)
    {
        _duration = duration;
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

        if (_duration <= 0)
        {
            End();
            return;
        }
        
        var sceneTree = Engine.GetMainLoop() as SceneTree;
        _timer = sceneTree.CreateTimer(_duration);
        _timer.Timeout += End;
    }

    private void End()
    {
        if (_state != AnimationState.Running)
        {
            GD.PrintErr("Delay animation state is " + _state.ToString());
            return;
        }
        _state = AnimationState.End;
        _timer.Timeout -= End;
        OnEnd?.Invoke(this);
    }

    public void ForceStop()
    {
        _timer.Timeout -= End;
        _state = AnimationState.End;
        OnEnd?.Invoke(this);
    }
}