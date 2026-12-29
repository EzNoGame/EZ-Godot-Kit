using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace MonsterBuilder_Prototype.addons.EZ_Godot_Kit.EZ_AnimationQueue;

public class AnimationGraph : IAnimation
{
    public AnimationState State => _state;
    private AnimationState _state = AnimationState.Idle;
    
    public event Action<IAnimation> OnStart;
    public event Action<IAnimation> OnEnd;

    private HashSet<GraphNode> _graph = new HashSet<GraphNode>(); 

    public AnimationGraph(params  GraphNode[] nodes)
    {
        foreach (var node in nodes)
        {
            node.Animation.OnEnd += CheckEnd;
            _graph.Add(node);
        }
    }

    public void AddNode(GraphNode node)
    {
        node.Animation.OnEnd += CheckEnd;
        _graph.Add(node);
    }
    
    public void Start()
    {
        if (_state != AnimationState.Idle)
        {
            GD.PrintErr("Animation graph state is " + _state.ToString());
            return;
        }
        
        if (HasCycle())
        {
            GD.PrintErr("there is a cycle in this animation tree, skipping");
            return;
        }

        _state = AnimationState.Running;
        OnStart?.Invoke(this);
        
        foreach (var node in _graph)
        {
            if (node.IncomingNodes.Count == 0)
            {
                node.Animation.Start();
            }
        }

        if (_graph.Count == 0 || _graph.ToList().TrueForAll(x => !x.IsBlocking))
        {
            End();
        }
    }
    
    private void End()
    {
        if (_state != AnimationState.Running)
        {
            GD.PrintErr("Animation graph state is " + _state.ToString());
            return;
        }
        
        _state = AnimationState.End;
        foreach (var node in _graph)
        {
            node.Animation.OnEnd -= CheckEnd;
        }
        
        OnEnd?.Invoke(this);
    }

    public void ForceStop()
    {
        if (_state != AnimationState.Running)
        {
            GD.PushWarning("Animation graph state is " + _state + ", but try to force stop.");
            return;
        }
        
        _state = AnimationState.End;
        foreach (var node in _graph)
        {
            node.Animation.OnEnd -= CheckEnd;
            node.UnsubscribeIncoming();
        }

        foreach (var node in _graph)
        {
            if(node.Animation.State == AnimationState.Running)
                node.Animation.ForceStop();
        }
        
        OnEnd?.Invoke(this);
    }

    private void CheckEnd(IAnimation obj)
    {
        if (_graph.Where(x => x.IsBlocking).ToList().TrueForAll(x => x.Animation.State == AnimationState.End))
        {
            End();
        }
    }

    private bool HasCycle()
    {
        Dictionary<GraphNode, int> nodeMap = new Dictionary<GraphNode, int>();

        Queue<GraphNode> queue = new Queue<GraphNode>();
        
        foreach (var node in _graph)
        {
            if (node.IncomingNodes.Count == 0)
            {
                queue.Enqueue(node);
            }
            else
            {
                nodeMap.Add(node, node.IncomingNodes.Count);
            }
        }

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var node in current.OutgoingNodes)
            {
                nodeMap[node]--;
                if (nodeMap[node] == 0)
                {
                    queue.Enqueue(node);
                    nodeMap.Remove(node);
                }
            }
        }

        return nodeMap.Count != 0;
    }
}
