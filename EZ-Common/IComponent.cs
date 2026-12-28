namespace EZecs.Common;

/// <summary>
/// An Component can inherit from any node class you want. <br/>
/// An Component should not use Process or PhysicsProcess, but use Update and FixedUpdate instead, and call it in the Entity that owns it. <br/>
/// </summary>
#nullable enable
public interface IComponent
{
    public IEntity Parent{get; set;}
    public void Init(IEntity parent)
    {
        Parent = parent;
    }
    
    public void Update(double delta){}
    public void FixedUpdate(double delta){}
}