using Godot;

namespace EZecs.Common;

/// <summary>
/// A GameAutoload must has name end with the word "Game*".<br/>
/// A GameAutoload is a Singleton class that inherits from Godot's Node class.<br/>
/// A GameAutoload can only be used as an autoload in Godot, and should not be instanced manually.<br/>
/// A good example of this will be the Scene Manager.
/// </summary>
/// <typeparam name="T"></typeparam>
public partial class GameAutoload<T> : Node where T : GameAutoload<T>, new()
{
	public static T Instance { get; private set; }

	public override void _EnterTree()
	{
		if (Instance != null)
		{
			GD.PrintErr($"An instance of {typeof(T).Name} already exists. Destroying the new one.");
			QueueFree();
			return;
		}

		Instance = (T)this;
	}

	public override void _ExitTree()
	{
		if (Instance == this)
		{
			Instance = null;
		}
		else
		{
			GD.PrintErr($"Instance of {typeof(T).Name} is not this node. This should not happen.");
		}
	}
}