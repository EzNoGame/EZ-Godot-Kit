namespace EZItemSystem.ItemSystem;

public interface IItemState
{
    InstanceID InstanceID { get; }
    (string, string) MetadataID { get; }
}
