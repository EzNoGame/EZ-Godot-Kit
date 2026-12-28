using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EZItemSystem.ItemSystem;

public class IDGenerator
{
    private HashSet<int> _idTaken = new HashSet<int>();
    private int _id = 1; // starting from 1 because the instance id Default to 0
    
    public InstanceID Get()
    {
        while (_idTaken.Contains(_id))
        {
            _id++;
        }

        takeID(_id);
        
        return new InstanceID(_id);
    }

    public void takeID(int id)
    {
        _idTaken.Add(id);
    }

    public void takeID(InstanceID id)
    {
        _idTaken.Add(id.Value);
    }
}

[JsonConverter(typeof(InstanceIDJsonConverter))]
public record struct InstanceID(int Value) : IComparable<InstanceID>
{
    public static readonly InstanceID None = new(-1);
    public bool IsValid => Value >= 0;
    public int CompareTo(InstanceID other) => Value.CompareTo(other.Value); 
}

public sealed class InstanceIDJsonConverter : JsonConverter<InstanceID>
{
    public override InstanceID Read(ref Utf8JsonReader reader, Type typeToConvert,     
        JsonSerializerOptions options)
        => new(reader.GetInt32());
  
    public override void Write(Utf8JsonWriter writer, InstanceID value,
        JsonSerializerOptions options)
        => writer.WriteNumberValue(value.Value);
  
    public override InstanceID ReadAsPropertyName(ref Utf8JsonReader reader, Type      
        typeToConvert, JsonSerializerOptions options)
        => new(int.Parse(reader.GetString()!));
  
    public override void WriteAsPropertyName(Utf8JsonWriter writer, InstanceID value,  
        JsonSerializerOptions options)
        => writer.WritePropertyName(value.Value.ToString());
}
