using System;
using System.Linq;
using System.Threading.Tasks;
using EZecs.Common;
using Godot;
using Godot.Collections;

namespace EZBootLoader.BootLoader;

/// <summary>
/// This class is an autoload class that has a loadingScreen <br/>
/// You MUST have a simple Node as your main scene, it will be the actual root for gameplay.<br/> 
/// </summary>
public partial class GameBootLoader : GameAutoload<GameBootLoader>
{
    [Export] public Array<SceneWorldResource> SceneWorlds;
    private System.Collections.Generic.Dictionary<string, SceneWorldResource> _sceneWorldsDict;

    private Node _mainGameRoot;
    private string _currentScene = null;
    [Export] private AbstractLoadingScreen _loadingScreen { get; set; }
    
    public AbstractLoadingScreen LoadingScreen => _loadingScreen;
    
    public Action OnSceneChanged { get; set; }
    
    public override void _Ready()
    {
        base._Ready();
        _sceneWorldsDict = new System.Collections.Generic.Dictionary<string, SceneWorldResource>();
        foreach (var sceneWorld in SceneWorlds)
        {
            _sceneWorldsDict[sceneWorld.SceneID] = sceneWorld;
        }

    }
    
    private async Task<(bool, System.Collections.Generic.Dictionary<string, PackedScene>)> LoadScene(SceneKey sceneKey)
    {
        if(_sceneWorldsDict == null)
            return (false, null);
        
        if(!_sceneWorldsDict.ContainsKey(sceneKey.ID))
        {
            GD.PrintErr($"Scene with ID {sceneKey.ID} not found in SceneWorlds.");
            GD.PrintErr("Remember to add item to the list in the bootloader scene.");
            return (false, null);
        }
        
        var sceneWorld = _sceneWorldsDict[sceneKey.ID];
        
        int remainingScenes = sceneWorld.Scenes.Distinct().Count();
        foreach (var scene in sceneWorld.Scenes.Distinct())
        {
            ResourceLoader.LoadThreadedRequest(scene.ResourcePath);
        }
        
        while (remainingScenes > 0)
        {
            foreach (var scene in sceneWorld.Scenes.Distinct())
            {
                if (ResourceLoader.LoadThreadedGetStatus(scene.ResourcePath) == ResourceLoader.ThreadLoadStatus.Loaded)
                {
                    remainingScenes--;
                }
                
                if(ResourceLoader.LoadThreadedGetStatus(scene.ResourcePath) == ResourceLoader.ThreadLoadStatus.Failed 
                   || ResourceLoader.LoadThreadedGetStatus(scene.ResourcePath) == ResourceLoader.ThreadLoadStatus.InvalidResource)
                {
                    GD.PrintErr($"Error loading scene {scene.ResourcePath}");
                    remainingScenes--;
                }
            }
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        var result = new System.Collections.Generic.Dictionary<string, PackedScene>();
        foreach (var scene in sceneWorld.Scenes.Distinct())
        {
            var loadedScene = ResourceLoader.LoadThreadedGet(scene.ResourcePath) as PackedScene;
            if (loadedScene != null)
            {
                result[scene.ResourcePath] = loadedScene;
            }
        }

        return (true, result);
    }

    public async Task ChangeScene(SceneKey sceneKey, bool showLoadingScreen = true)
    {
        _mainGameRoot = GetTree().CurrentScene;
        if (_mainGameRoot == null)
            throw new InvalidOperationException("The main scene must be ready before changing scenes.");

        GetTree().Paused = true;

        if (showLoadingScreen && _currentScene != null)
        {
            _loadingScreen.ShowLoadingScreen();
            await ToSignal(_loadingScreen, AbstractLoadingScreen.SignalName.OnFadeInAnimationComplete);
        }

        var loaded = new System.Collections.Generic.Dictionary<string, PackedScene>();
        bool success = false;
        try
        {
            var result = await LoadScene(sceneKey);
            loaded = result.Item2;
            success = result.Item1;
        }
        catch (System.Exception e)
        {
            GD.PrintErr($"Error loading scene {sceneKey.ID}: {e.Message}");
        }

        if (success)
        {
            foreach (var child in _mainGameRoot.GetChildren())
            {
                child.QueueFree();
            }

            foreach (var scene in loaded.Values)
            {
                var instance = scene.Instantiate();
                _mainGameRoot.AddChild(instance);
            }
        }
        
        GetTree().Paused = false;

        if (showLoadingScreen)
        {
            _loadingScreen.HideLoadingScreen();
             await ToSignal(_loadingScreen, AbstractLoadingScreen.SignalName.OnFadeOutAnimationComplete);
        }

        _currentScene = sceneKey.ID;
        
        OnSceneChanged?.Invoke();
    }
}
