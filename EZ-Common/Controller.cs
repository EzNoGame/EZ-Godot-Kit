using Godot;

namespace EZecs.Common;

/// <summary>
/// A Controller must has name end with the word "Controller".<br/>
/// A Controller is a Singleton class that inherits from Godot's Node class.<br/>
/// A Controller can only be used in scenes, as nodes.<br/>
/// A good example of this will be any UI Manager.
/// </summary>
/// <typeparam name="T"></typeparam>
public partial class Controller<T> : Node where T : Controller<T>, new()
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