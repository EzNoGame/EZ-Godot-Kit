using System;

namespace EZItemSystem.ItemSystem;

public abstract partial class AbstractItem
{
    public InstanceID InstanceID { get; private set; } = EZItemSystem.ItemSystem.InstanceID.None;

    protected AbstractItem()
    {
    }

    public void SetInstanceID(InstanceID id)
    {
        InstanceID = id;
    }

    public abstract (string, string) GetID();
    public abstract IItemState GetState();
}

/// <summary>
/// This is the base class for all item logic.<br/>
/// This is mutable, and can have multiple instances. <br/>
/// </summary>
public abstract partial class AbstractItem<T> : AbstractItem where T : AbstractMetadataResource
{
    public T Metadata { get; }

    public AbstractItem(T metadata)
    {
        Metadata = metadata ?? throw new ArgumentNullException(nameof(metadata));
    }

    public AbstractItem()
    {
        if(GalleryAutoLoad.Instance == null)
        {
            throw new Exception("GalleryAutoLoad instance is not available. Make sure it is added to the scene.");
        }
        
        var (itemClass, id) = GetID();
        var metadata = GalleryAutoLoad.Instance.GetMetadata(itemClass, id) as T;
        Metadata = metadata ?? throw new Exception($"Metadata not found for ItemClass: {itemClass}, ID: {id}");
    }
    
    public override (string, string) GetID()
    {
        var itemType = GetType();
        var itemAttribute = (ItemAttribute) Attribute.GetCustomAttribute(itemType, typeof(ItemAttribute));
        if (itemAttribute == null)
        {
            throw new Exception($"Item class {itemType.Name} does not have an ItemAttribute.");
        }
        return (itemAttribute.ItemClass, itemAttribute.ID);
    }
    
    public abstract override IItemState GetState();
}
