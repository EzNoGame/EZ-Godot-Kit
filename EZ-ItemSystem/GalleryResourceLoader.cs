using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace EZItemSystem.ItemSystem;

public static class GalleryResourceLoaderAsync
{
    public static async Task<List<T>> LoadAllUnderPathAsync<T>(
        Node runner,
        string rootPath,
        int yieldEveryNFiles = 25,
        bool includeHidden = false)
        where T : Resource
    {
        if (runner == null) throw new ArgumentNullException(nameof(runner));
        if (string.IsNullOrWhiteSpace(rootPath))
            throw new ArgumentException("rootPath is null/empty.", nameof(rootPath));

        if (!rootPath.EndsWith("/"))
            rootPath += "/";

        var paths = new List<string>();
        CollectPathsRecursive(rootPath, paths, includeHidden);

        var results = new List<T>(paths.Count);
        int loadedSinceYield = 0;

        foreach (var path in paths)
        {
            var res = ResourceLoader.Load(path);
            if (res is T typed)
                results.Add(typed);

            loadedSinceYield++;
            if (yieldEveryNFiles > 0 && loadedSinceYield >= yieldEveryNFiles)
            {
                loadedSinceYield = 0;
                await runner.ToSignal(runner.GetTree(), SceneTree.SignalName.ProcessFrame);
            }
        }

        return results;
    }

    private static void CollectPathsRecursive(
        string dirPath,
        List<string> outPaths,
        bool includeHidden)
    {
        using var dir = DirAccess.Open(dirPath);
        if (dir == null)
        {
            GD.PushWarning($"GalleryResourceLoaderAsync: Could not open directory: {dirPath}");
            return;
        }

        dir.IncludeHidden = includeHidden;

        dir.ListDirBegin();
        while (true)
        {
            var name = dir.GetNext();
            if (string.IsNullOrEmpty(name))
                break;

            if (name == "." || name == "..")
                continue;

            var fullPath = dirPath + name;

            if (dir.CurrentIsDir())
            {
                CollectPathsRecursive(fullPath + "/", outPaths, includeHidden);
                continue;
            }

            if (!name.EndsWith(".tres", StringComparison.OrdinalIgnoreCase) &&
                !name.EndsWith(".res", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            outPaths.Add(fullPath);
        }

        dir.ListDirEnd();
    }
}