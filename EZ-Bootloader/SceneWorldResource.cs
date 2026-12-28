using Godot;
using Godot.Collections;

namespace EZBootLoader.BootLoader;

[GlobalClass]
public partial class SceneWorldResource : Resource
{
    [Export]
    public string SceneID { get; set; }
    
    [Export]
    public Array<PackedScene> Scenes { get; set; }
}