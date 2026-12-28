using System.Collections.Generic;

namespace EZecs.Common;

public interface IEntity
{
    public List<IComponent> Components { get; }
    public T GetComponent<T>() where T : class, IComponent;
}