using System;

namespace EZItemSystem.ItemSystem;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
public class ItemAttribute : Attribute
{
    public string ItemClass { get; }
    public string ID { get; }
    
    public ItemAttribute(string itemClass, string id)
    {
        ItemClass = itemClass;
        ID = id;
    }
}