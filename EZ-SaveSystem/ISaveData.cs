using System.Diagnostics;

namespace EZSaveSystem.SaveSystem;

/// <summary>
/// When implementing the save data, the migration function should be its own standalone class with a static function.
/// </summary>
public interface ISaveData
{
    public int Version { get; set; }
}