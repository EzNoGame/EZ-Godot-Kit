using System;

namespace MonsterBuilder_Prototype.addons.EZ_Godot_Kit.EZ_AnimationQueue;

public class AnimationGraph : IAnimation
{
    public event Action OnStart;
    public event Action OnEnd;
    
    private WaitMode _waitMode = WaitMode.ALL;

    public AnimationGraph(WaitMode mode)
    {
        _waitMode = mode;
    }
    
    public void Start()
    {
        
    }

    public void Stop()
    {
    }
}

public enum WaitMode
{
    ALL,
    ANY
}