using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography.X509Certificates;

namespace MonsterBuilder_Prototype.addons.EZ_Godot_Kit.EZ_AnimationQueue;

public class AnimationBuilder
{
    private AnimationGraph _graph;
    
    public void Start()
    {
        _graph = new AnimationGraph();
    }
    
    public GraphNodeHandle AddAnimation(IAnimation animation,  WaitMode mode, bool isBlocking = true)
    {
        var node = new GraphNode(animation, mode, isBlocking);
        _graph.AddNode(node);
        return new GraphNodeHandle(node);
    }

    public void AddConnection(GraphNodeHandle target, GraphNodeHandle incoming)
    {
        target.Node.AddIncomingAnimation(incoming.Node);
    }

    /// <summary>
    /// quickly chain a list of animation A->B->C
    /// </summary>
    /// <param name="nodes"></param>
    public void Chain(GraphNodeHandle[] nodes)
    {
        for (int i = nodes.Length - 1; i >= 1; i--)
        {
            nodes[i].Node.AddIncomingAnimation(nodes[i-1].Node);
        }
    }

    public GraphNodeHandle CreateAndGate(params GraphNodeHandle[] handles)
    {
        var node = GraphNode.CreateGateNode(WaitMode.ALL, handles.Select(x => x.Node).ToArray());
        _graph.AddNode(node);
        return new GraphNodeHandle(node);
    }

    public GraphNodeHandle CreateOrGate(params GraphNodeHandle[] handles)
    {
        var node = GraphNode.CreateGateNode(WaitMode.ANY, handles.Select(x => x.Node).ToArray());
        _graph.AddNode(node);
        return new GraphNodeHandle(node);
    }
    
    public AnimationGraph Build()
    {
        return _graph;
    }

    public AnimationGraph Sequence(params IAnimation[] animations)
    {
        var animationGraph = new AnimationGraph();
        var nodes = new List<GraphNode>();
        foreach (var animation in animations)
        {
            var node = new GraphNode(animation, WaitMode.ALL, true);
            nodes.Add(node);
            animationGraph.AddNode(node);
        }

        for (int i = nodes.Count - 1; i >= 1; i--)
        {
            nodes[i].AddIncomingAnimation(nodes[i-1]);
        }
        
        return animationGraph;
    }
    
    public AnimationGraph Parallel(params IAnimation[] animations)
    {
        var animationGraph = new AnimationGraph();
        foreach (var animation in animations)
        {
            var node = new GraphNode(animation, WaitMode.ALL, true);
            animationGraph.AddNode(node);
        }
        
        return animationGraph;
    }
}

public readonly struct GraphNodeHandle(GraphNode node)
{
    public readonly GraphNode Node = node;
}