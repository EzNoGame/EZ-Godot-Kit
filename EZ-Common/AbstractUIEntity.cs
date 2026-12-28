using System.Collections.Generic;
using System.Linq;
using Godot;

namespace EZecs.Common;

public partial class AbstractUIEntity : Control, IEntity
{
	// A UI entity's root is a plain Control so every entity can share this base regardless of
	// which container its layout needs. That wrapper must stay invisible to the parent
	// container, so sizing is forwarded both ways to the single Control child below it.
	private Control _layoutChild;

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

		BindLayoutChild();
	}

	public override Vector2 _GetMinimumSize()
	{
		return _layoutChild == null ? Vector2.Zero : _layoutChild.GetCombinedMinimumSize();
	}

	private void BindLayoutChild()
	{
		foreach (var child in GetChildren())
		{
			if (child is Control control)
			{
				_layoutChild = control;
				break;
			}
		}

		if (_layoutChild == null)
		{
			return;
		}

		_layoutChild.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		_layoutChild.MinimumSizeChanged += UpdateMinimumSize;
		UpdateMinimumSize();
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
