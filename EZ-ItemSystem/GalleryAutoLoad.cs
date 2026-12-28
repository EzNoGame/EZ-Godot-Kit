using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using EZecs.Common;
using Godot;

namespace EZItemSystem.ItemSystem;

public partial class GalleryAutoLoad : GameAutoload<GalleryAutoLoad>
{
    [Export] private string _galleryPath = "res://Resources/Items/";
    
    private List<AbstractMetadataResource> _gallery = new();
    
    private Dictionary<AbstractMetadataResource, Type> _itemCache = new();
    
    private Dictionary<(string, string), AbstractMetadataResource> _metadataTable = new();
    
    private Dictionary<(string, string), Type> _itemTypeTable = new();

    private readonly TaskCompletionSource _readySource = new();

    /// <summary>
    /// True once the gallery has finished loading and every lookup table is populated.
    /// </summary>
    public bool IsReady => _readySource.Task.IsCompleted;

    /// <summary>
    /// Await the initial gallery load. <see cref="_EnterTree"/> is async and the loader yields a
    /// frame every N resources, so the autoload exists - and Instance is non-null - for several
    /// frames before the metadata is usable. Callers that resolve metadata during startup must
    /// await this first, otherwise GetMetadata/GetItemType return null on an empty table.
    /// Completes immediately once the load has already finished.
    /// </summary>
    public Task WaitUntilReadyAsync() => _readySource.Task;

    public override async void _EnterTree()
    {
        base._EnterTree();
        _gallery =
            await GalleryResourceLoaderAsync.LoadAllUnderPathAsync<AbstractMetadataResource>(this, _galleryPath);

        ItemRegistry.RegisterAllItem(out _itemTypeTable);

        foreach (var metadata in _gallery)
        {
            if(_itemTypeTable.TryGetValue((metadata.ItemClass, metadata.ItemID), out var itemType))
            {
                _itemCache[metadata] = itemType;
            }
            else
            {
                GD.Print($"No item class found for metadata with ItemClass: {metadata.ItemClass}, ItemID: {metadata.ItemID}");
            }
            
            _metadataTable[(metadata.ItemClass, metadata.ItemID)] = metadata;
        }

        // Released only after every table is filled - this is what WaitUntilReadyAsync gates on.
        _readySource.TrySetResult();
    }
    
    public Type GetInstanceType(string itemClass, string id)
    {
        if (_itemTypeTable.TryGetValue((itemClass, id), out var itemType))
        {
            return itemType;
        }
        
        GD.PrintErr($"Item type not found for ItemClass: {itemClass}, ID: {id}");
        return null;
    }

    public TItem CreateItem<TItem, TMetadata>(string itemClass, string itemID)
        where TItem : AbstractItem<TMetadata>
        where TMetadata : AbstractMetadataResource
    {
        var itemType = GetInstanceType(itemClass, itemID)
            ?? throw new ArgumentException($"No item type registered for ItemClass: {itemClass}, ID: {itemID}");

        if (!typeof(TItem).IsAssignableFrom(itemType))
        {
            throw new InvalidOperationException(
                $"Registered type {itemType.FullName} is not assignable to {typeof(TItem).FullName} " +
                $"with metadata type {typeof(TMetadata).FullName}.");
        }

        var metadata = GetMetadata(itemClass, itemID)
            ?? throw new ArgumentException($"No metadata registered for ItemClass: {itemClass}, ID: {itemID}");

        if (metadata is not TMetadata typedMetadata)
        {
            throw new InvalidOperationException(
                $"Metadata for ItemClass: {itemClass}, ID: {itemID} is {metadata.GetType().FullName}, " +
                $"but {typeof(TMetadata).FullName} was expected.");
        }

        return (TItem)Activator.CreateInstance(itemType, new object[] { typedMetadata });
    }
    
    public Type GetInstanceType(AbstractMetadataResource metadata)
    {
        if (_itemCache.TryGetValue(metadata, out var itemType))
        {
            return itemType;
        }
        
        GD.PrintErr($"Item type not found for metadata with ItemClass: {metadata.ItemClass}, ID: {metadata.ItemID}");
        return null;
    }

    public AbstractMetadataResource GetMetadata(string itemClass, string id)
    {
        if (_metadataTable.TryGetValue((itemClass, id), out var metadata))
        {
            return metadata;
        }
        
        GD.PrintErr($"Metadata not found for ItemClass: {itemClass}, ID: {id}");
        return null;
    }

    public T GetMetadata<T>(string itemClass, string id) where  T : AbstractMetadataResource
    {
        if (_metadataTable.TryGetValue((itemClass, id), out var metadata))
        {
            if (metadata is T output)
            {
                return output;
            }
        }

        return null;
    }
    
    public List<Type> GetInstanceTypes (Predicate<Type> filter)
    {
        var result = new List<Type>();
        foreach (var itemType in _itemCache.Values)
        {
            if (filter(itemType))
            {
                result.Add(itemType);
            }
        }
        return result;
    }
    
    public List<T> GetAllMetadata<T>() where T : AbstractMetadataResource
    {
        var result = new List<T>();
        foreach (var metadata in _gallery)
        {
            if (metadata is T typedMetadata)
            {
                result.Add(typedMetadata);
            }
        }
        return result;
    }
    
    public List<T> GetAllMetadata<T>(Predicate<T> filter) where T : AbstractMetadataResource
    {
        var result = new List<T>();
        foreach (var metadata in _gallery)
        {
            if (metadata is T typedMetadata && filter(typedMetadata))
            {
                result.Add(typedMetadata);
            }
        }
        return result;
    }
    
    public List<T> GetRandomMetadata<T>(int count, Predicate<T> predicate) where T : AbstractMetadataResource
    {
        var allMetadata = GetAllMetadata(predicate);
        if(allMetadata.Count <= count)
        {
            return allMetadata;
        }
        
        var random = new Random();
        var result = new List<T>();
        for (int i = 0; i < count && allMetadata.Count > 0; i++)
        {
            int index = random.Next(allMetadata.Count);
            result.Add(allMetadata[index]);
            allMetadata.RemoveAt(index);
        }
        return result;
    }
}
