using System;

namespace MonsterBuilder_Prototype.addons.EZ_Godot_Kit.EZ_AnimationQueue;

public interface IAnimation
{
    public AnimationState State { get; }
    public event Action<IAnimation> OnStart;
    public event Action<IAnimation> OnEnd;
    
    public void Start();
    public void ForceStop();
}

public enum AnimationState
{
    Idle,
    Running,
    End
}