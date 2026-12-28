using System;

namespace MonsterBuilder_Prototype.addons.EZ_Godot_Kit.EZ_AnimationQueue;

public interface IAnimation
{
    public event Action OnStart;
    public event Action OnEnd;
    
    public void Start();
    public void Stop();
}

public enum AnimationState
{
    Idle,
    Running,
    End
}