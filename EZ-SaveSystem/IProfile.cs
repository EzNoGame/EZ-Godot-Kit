using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace EZSaveSystem.SaveSystem;

public interface IProfile
{
    public static abstract IReadOnlyDictionary<string, Type> SaveEntries { get; }
}

public sealed class ExampleProfile : IProfile
{
    public static IReadOnlyDictionary<string, Type> SaveEntries { get; } =  new ReadOnlyDictionary<string, Type>(
        new Dictionary<string, Type>
        {
            //["save_path"] = typeof(save data class)
        }
    );
}