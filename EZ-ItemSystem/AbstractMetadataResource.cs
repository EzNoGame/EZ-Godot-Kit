using Godot;

namespace EZItemSystem.ItemSystem;

/// <summary>
/// This is the base class for all metadata <br/>
/// </summary>
[GlobalClass]
public abstract partial class AbstractMetadataResource : Resource
{
    [Export] public string ItemClass;
    
    [Export] public string ItemID;
}