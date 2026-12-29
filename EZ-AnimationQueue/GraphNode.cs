using System;
using System.Collections.Generic;

namespace MonsterBuilder_Prototype.addons.EZ_Godot_Kit.EZ_AnimationQueue;

public class GraphNode
{
    public IAnimation Animation { get; } // the contained animation
    public bool IsBlocking { get; } // if this animation is blocking the tree from finishing

    private readonly WaitMode _waitMode;

    private readonly HashSet<GraphNode> _incomingNodes = new();
    public IReadOnlySet<GraphNode> IncomingNodes => _incomingNodes;
    private int _incomingAnimationFinishedCount;

    private readonly HashSet<GraphNode> _outgoingNodes = new();
    public IReadOnlySet<GraphNode> OutgoingNodes => _outgoingNodes;

    public GraphNode(IAnimation animation, WaitMode mode, bool isBlocking, params GraphNode[] incomingNodes)
    {
        Animation = animation;

        _waitMode = mode;
        IsBlocking = isBlocking;

        AddIncomingAnimation(incomingNodes);
    }

    public void AddIncomingAnimation(params GraphNode[] nodes)
    {
        if (nodes == null) return;

        foreach (var node in nodes)
        {
            if (node == null) continue;
            if (_incomingNodes.Add(node))
            {
                node.Animation.OnEnd += IncomingAnimationFinished;
                node.AddOutgoingAnimation(this);
            }
        }
    }

    private void AddOutgoingAnimation(GraphNode node)
    {
        _outgoingNodes.Add(node);
    }

    private void IncomingAnimationFinished(IAnimation animation)
    {
        animation.OnEnd -= IncomingAnimationFinished;
        _incomingAnimationFinishedCount++;
        switch (_waitMode)
        {
            case WaitMode.ANY:
                if (_incomingAnimationFinishedCount == 1)
                {
                    UnsubscribeIncoming();
                    Animation.Start();
                }
                break;
            case WaitMode.ALL:
                if (_incomingAnimationFinishedCount == _incomingNodes.Count)
                {
                    Animation.Start();
                }
                break;
        }
    }

    public void UnsubscribeIncoming()
    {
        foreach (var node in _incomingNodes)
        {
            node.Animation.OnEnd -= IncomingAnimationFinished;
        }
    }

    public static GraphNode CreateGateNode(WaitMode mode, params GraphNode[] incomingNodes)
    {
        var node = new GraphNode(new GateAnimation(), mode, false, incomingNodes);
        return node;
    }
}

public class GateAnimation : IAnimation
{
    public AnimationState State => _state;
    private AnimationState _state = AnimationState.Idle;
    public event Action<IAnimation> OnStart;
    public event Action<IAnimation> OnEnd;

    public void Start()
    {
        if (_state != AnimationState.Idle) return;

        _state = AnimationState.Running;
        OnStart?.Invoke(this);
        _state = AnimationState.End;
        OnEnd?.Invoke(this);
    }

    public void ForceStop()
    {
        if (_state != AnimationState.Running) return;

        _state = AnimationState.End;
        OnEnd?.Invoke(this);
    }
}

public enum WaitMode
{
    ANY,
    ALL
}