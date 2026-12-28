using Godot;
using System.Collections.Generic;
using System.Linq;
using EZecs.Common;

public partial class AbstractGameplayEntity : Node2D, IEntity
{
	public List<IComponent> Components { get; private set; }
	public T GetComponent<T>() where T : class, IComponent
	{
		foreach (var component in Components)
		{
			if (component is T tComponent)
			{
				return tComponent;
			}
		}
		return null;
	}

	public override void _Ready()
	{
		base._Ready();
		Components = new List<IComponent>();
		foreach (var child in GetChildren())
		{
			if (child is IComponent component)
			{
				Components.Add(component);
				component.Init(this);
			}
		}
	}

	public override void _Process(double delta)
	{
		base._Process(delta);
		foreach (var component in Components.ToList())
		{
			component.Update(delta);
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		base._PhysicsProcess(delta);
		foreach (var component in Components.ToList())
		{
			component.FixedUpdate(delta);
		}
	}
}
