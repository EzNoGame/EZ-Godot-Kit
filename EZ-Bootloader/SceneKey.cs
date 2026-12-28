namespace EZBootLoader.BootLoader;

public class SceneKey
{
    public string ID { get; }
    public SceneKey (string id) { ID = id; }
    public override string ToString() => ID;
}

/// <summary>
/// Use this class to define a key for each scene. <br/>
/// Help for auto complete and avoid typos when loading scenes. <br/>
/// This is partial class, you can add more keys in other files. <br/>
/// </summary>
public static partial class Scenes
{
    public static readonly SceneKey MainMenu = new SceneKey("MainMenu");
    public static readonly SceneKey GameScene = new SceneKey("GameScene");
    public static readonly SceneKey Arsenal = new SceneKey("Arsenal");
}