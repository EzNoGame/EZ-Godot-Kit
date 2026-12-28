using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using EZecs.Common;
using Godot;

namespace EZSaveSystem.SaveSystem;

public class SaveService<TProfile> : Service<SaveService<TProfile>> where TProfile : class, IProfile
{
    public static Action OnIOFinished;
    private readonly SemaphoreSlim _ioLock = new(1, 1);
    
    private string SAVE_ROOT_PATH => ProjectSettings.GlobalizePath("user://saves/");
    private string LAST_SELECTED_PROFILE_PATH => SAVE_ROOT_PATH + "LastSelectedProfile.txt";
    
    private string PROFILE_ROOT_PATH => ProjectSettings.GlobalizePath("user://saves/profiles/");
    
    private string _currentProfileName; // the profile root
    public string CurrentProfileName => _currentProfileName;
    public bool HasProfileSelected => !string.IsNullOrWhiteSpace(_currentProfileName);
    
    private string PROFILE_POINTER => PROFILE_ROOT_PATH + _currentProfileName + "/" + "pointer.txt";
    private int _currentPointer = -1;
    
    private List<string> _profiles = new(); //a list of profiles in local storage, defined by the name of the directories
    public List<string> Profiles => _profiles;
    
    public Task Initialization { get; private set; } = Task.CompletedTask;
    
    private readonly Dictionary<string, ISaveData> _currentLoadedProfile = new();
    
    
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.General)
    {
        WriteIndented = true,
        IncludeFields = true
    };

    protected override void Init()
    {
        base.Init();
        QueryAllProfiles();
        Initialization = RestoreLastSelectedProfile();
    }

    public (bool, T) Get<T>(string name) where T: class, ISaveData
    {
        if (_currentLoadedProfile.Count == 0)
            return (false, null);
        
        if(!_currentLoadedProfile.ContainsKey(name))
            return (false, null);
        
        if(_currentLoadedProfile[name] == null)
            return (false, null);
        
        if(_currentLoadedProfile[name].GetType() != typeof(T))
            return (false, null);
        
        return  (true, (T)_currentLoadedProfile[name]);
    }


    public bool Set<T>(string name, T value) where T : class, ISaveData
    {
        if (_currentLoadedProfile.Count == 0)
            return false;
        
        if(!_currentLoadedProfile.ContainsKey(name))
            return false;
        
        if(_currentLoadedProfile[name] == null)
            return false;
        
        if(_currentLoadedProfile[name].GetType() != typeof(T))
            return false;
        
        _currentLoadedProfile[name] = value;
        return true;
    }

    private async Task RestoreLastSelectedProfile()
    {
        try
        {
            if (!File.Exists(LAST_SELECTED_PROFILE_PATH))
                return;

            var profileName = await File.ReadAllTextAsync(LAST_SELECTED_PROFILE_PATH);
            if (!_profiles.Contains(profileName))
            {
                GD.PushWarning("The last selected profile is no longer available.");
                return;
            }

            var result = await Load(profileName);
            if (!result.Item1)
                GD.PushWarning($"Could not restore the last selected profile: {result.Item2}");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or FormatException)
        {
            GD.PushWarning($"Could not restore the last selected profile: {e.Message}");
        }
    }

    private void QueryAllProfiles()
    {
        Directory.CreateDirectory(PROFILE_ROOT_PATH);
        _profiles.Clear();
        foreach (var directory in Directory.GetDirectories(PROFILE_ROOT_PATH))
        {
            var profileName = Path.GetFileName(directory);
            var integrity = CheckFileIntegrity(profileName);
            if (!integrity.Item1)
            {
                GD.PrintErr(integrity.Item2);
                continue;
            }
            if (_profiles.Contains(profileName))
            {
                GD.PrintErr("Duplicate profile found: " + profileName);
                continue;
            }

            // CheckFileIntegrity already validates the pointer and version folder.
            _profiles.Add(profileName);
        }
    }
    
    public async Task<(bool, string)> CreateNewProfile(string profileName)
    {
        await Initialization;
        if (_profiles.Contains(profileName))
        {
            return (false, $"Profile '{profileName}' already exists.");
        }

        if (!string.IsNullOrWhiteSpace(_currentProfileName))
        {
            await Save(); //save the current profile.
        }
        
        _currentProfileName = profileName;
        _currentLoadedProfile.Clear();
        
        _currentPointer = 1;
        foreach (var entry in TProfile.SaveEntries)
        {
            var saveObject = Activator.CreateInstance(entry.Value) as ISaveData; //we make sure the default constructor provide default value.
            _currentLoadedProfile.Add(entry.Key, saveObject);
        }

        await Save();
        
        _profiles.Add(profileName);
        await File.WriteAllTextAsync(LAST_SELECTED_PROFILE_PATH, profileName);
        
        return  (true, string.Empty);
    }
    
    public async Task Save(CancellationToken ct = default)
    {
        await _ioLock.WaitAsync(ct);

        var nextPointer = _currentPointer == 1 ? 2 : 1; //write into the second folder;
        
        try
        {
            var fullProfilePath = PROFILE_ROOT_PATH + _currentProfileName + "/Version_" + nextPointer+"/";
            Directory.CreateDirectory(fullProfilePath);

            foreach (var pair in _currentLoadedProfile)
            {
                var filePath = fullProfilePath + pair.Key + ".json";
                if (!File.Exists(filePath))
                {
                    await File.Create(filePath).DisposeAsync();
                }
                var json = JsonSerializer.Serialize(pair.Value, pair.Value.GetType(), JsonOptions);
                await File.WriteAllTextAsync(filePath, json, ct);
            }
            
            _currentPointer = nextPointer;
            var pointerfile = PROFILE_ROOT_PATH + _currentProfileName + "/pointer.txt";
            await File.WriteAllTextAsync(pointerfile, _currentPointer.ToString(), ct);
        }
        finally
        {
            _ioLock.Release();
        }
    }
    
    public async Task<(bool, string)> SelectProfile(string profileName)
    {
        await Initialization;
        if(!_profiles.Contains(profileName))
        {
            return (false, $"Profile '{profileName}' does not exist.");
        }
        
        return await Load(profileName); 
    }

    private async Task<(bool, string)> Load(string profileName, CancellationToken ct = default)
    {
        await _ioLock.WaitAsync(ct);

        try
        {
            var error = CheckFileIntegrity(profileName);
            if (!error.Item1)
            {
                GD.PrintErr(error.Item2);
                return error;
            }
            
            var profilePath = PROFILE_ROOT_PATH + profileName + "/";
            var pointerPath = profilePath + "pointer.txt";
            var pointer = await File.ReadAllTextAsync(pointerPath, ct);
            var versionedProfilePath = profilePath + "Version_" + pointer+"/";
            
            var loadedData = new Dictionary<string, ISaveData>();

            foreach (var pair in TProfile.SaveEntries)
            {
                var filePath = versionedProfilePath + pair.Key + ".json";

                ISaveData saveData;
                if (!File.Exists(filePath))
                {
                    GD.Print(filePath + " does not exist, generate default value instead.");
                    saveData = Activator.CreateInstance(pair.Value) as ISaveData;
                }
                else
                {
                    var json = await File.ReadAllTextAsync(filePath, ct);
                    saveData = JsonSerializer.Deserialize(json, pair.Value, JsonOptions) as ISaveData;
                    if (saveData == null)
                    {
                        GD.Print($"Profile '{profileName}' contains corrupted save data for '{pair.Key}'. Now generating new copy" );
                        saveData = Activator.CreateInstance(pair.Value) as ISaveData;
                    }
                }

                loadedData[pair.Key] = saveData;
            }

            await File.WriteAllTextAsync(LAST_SELECTED_PROFILE_PATH, profileName, ct);
            
            _currentLoadedProfile.Clear();
            foreach (var pair in loadedData)
            {
                _currentLoadedProfile.Add(pair.Key, pair.Value);
            }
            
            _currentProfileName = profileName;
            _currentPointer = Int32.Parse(pointer);
            
            return (true, string.Empty);
        }
        finally
        {
            _ioLock.Release();
        }
    }

    private (bool,string) CheckFileIntegrity(string profileName)
    {
        if(!Directory.Exists(PROFILE_ROOT_PATH + profileName))
        {
            return (false, $"Profile '{profileName}' does not exist.");
        }

        var profilePath = PROFILE_ROOT_PATH + profileName + "/";
        if (!File.Exists(profilePath + "pointer.txt"))
        {
            return (false, $"Profile '{profileName}' is missing pointer file.");
        }
        
        var pointer = File.ReadAllText(profilePath + "pointer.txt");
        if(pointer != "1" && pointer != "2")
        {
            return (false, $"Profile '{profileName}' has invalid pointer value '{pointer}'.");
        }

        if (!Directory.Exists(profilePath + "Version_" + pointer))
        {
            return (false, $"Profile '{profileName}' is missing version folder 'Version_{pointer}'.");
        }
        
        return (true, string.Empty);
    }
}
