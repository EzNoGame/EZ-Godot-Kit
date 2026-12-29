using System;
using Godot;

namespace MonsterBuilder_Prototype.addons.EZ_Godot_Kit.EZ_AnimationQueue;

public class DelayAnimation : IAnimation
{
    public AnimationState State => _state;
    private AnimationState _state = AnimationState.Idle;
    
    public event Action<IAnimation> OnStart;
    public event Action<IAnimation> OnEnd;
    
    private readonly float _duration;
    
    private SceneTreeTimer _timer;

    public DelayAnimation(float duration)
    {
        _duration = duration;
    }
    
    public void Start()
    {
        if (_state != AnimationState.Idle)
        {
            GD.PrintErr("DelayAnimation state is " + _state.ToString());
            return;
        }
        
        _state = AnimationState.Running;
        OnStart?.Invoke(this);

        if (_duration <= 0)
        {
            End();
            return;
        }

        if (Engine.GetMainLoop() is not SceneTree sceneTree)
        {
            GD.PrintErr("DelayAnimation could not access SceneTree.");
            End();
            return;
        }

        _timer = sceneTree.CreateTimer(_duration, processAlways: false);
        _timer.Timeout += End;
    }

    private void End()
    {
        if (_state != AnimationState.Running)
        {
            GD.PrintErr("DelayAnimation state is " + _state.ToString());
            return;
        }

        _state = AnimationState.End;
        Cleanup();
        OnEnd?.Invoke(this);
    }

    public void ForceStop()
    {
        if (_state != AnimationState.Running) return;

        _state = AnimationState.End;
        Cleanup();
        OnEnd?.Invoke(this);
    }

    private void Cleanup()
    {
        if (_timer != null)
        {
            _timer.Timeout -= End;
            _timer = null;
        }
    }
}