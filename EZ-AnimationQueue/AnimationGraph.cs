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

    private readonly HashSet<GraphNode> _graph = new HashSet<GraphNode>();
    private bool _isStarting;

    public AnimationGraph(params GraphNode[] nodes)
    {
        if (nodes == null) return;

        foreach (var node in nodes)
        {
            AddNode(node);
        }
    }

    public void AddNode(GraphNode node)
    {
        if (node == null) return;
        if (!_graph.Add(node)) return;

        if (node.IsBlocking)
        {
            node.Animation.OnEnd += CheckEnd;
        }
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
            _state = AnimationState.End;
            foreach (var node in _graph)
            {
                if (node.IsBlocking)
                {
                    node.Animation.OnEnd -= CheckEnd;
                }
                node.UnsubscribeIncoming();
            }
            OnEnd?.Invoke(this);
            return;
        }

        _state = AnimationState.Running;
        _isStarting = true;
        OnStart?.Invoke(this);
        
        foreach (var node in _graph)
        {
            if (_state != AnimationState.Running) break;
            if (node.IncomingNodes.Count == 0)
            {
                node.Animation.Start();
            }
        }

        _isStarting = false;

        if (_state == AnimationState.Running && (_graph.Count == 0 || _graph.Where(x => x.IsBlocking).All(x => x.Animation.State == AnimationState.End)))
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
            if (node.IsBlocking)
            {
                node.Animation.OnEnd -= CheckEnd;
            }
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
            if (node.IsBlocking)
            {
                node.Animation.OnEnd -= CheckEnd;
            }
            node.UnsubscribeIncoming();
        }

        foreach (var node in _graph)
        {
            if (node.Animation.State == AnimationState.Running)
                node.Animation.ForceStop();
        }
        
        OnEnd?.Invoke(this);
    }

    private void CheckEnd(IAnimation obj)
    {
        if (_isStarting || _state != AnimationState.Running) return;

        if (_graph.Where(x => x.IsBlocking).All(x => x.Animation.State == AnimationState.End))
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
                if (!nodeMap.ContainsKey(node)) continue;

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
