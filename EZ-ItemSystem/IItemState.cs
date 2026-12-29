namespace EZItemSystem.ItemSystem;

/// <summary>
/// A detached, immutable snapshot of an <see cref="AbstractItem"/>'s runtime state,
/// returned by <see cref="AbstractItem.GetState"/> for UI, visual cues, saving, and debugging.
/// </summary>
public interface IItemState
{
    InstanceID InstanceID { get; }
    (string, string) MetadataID { get; }
}
