# EZ-Save System
- **EZ-SaveSystem is a multi-profile, multi-file JSON save system built around A/B double-buffered saves (so a crash mid-write doesn't corrupt your last good save).**

## Files
### ISaveData.cs
-  ISaveData.cs is the data structure for **a single JSON** file in the save folder.
- Each Profile can contain multiple reference of ISaveData.
- Must have a **public parameterless constructor** that put in the defualt values

### IProfile.cs
- **A Type-Level schema** telling what files are suppose to be in a player's profile
- **NEVER** instantiate an IProfile, it exist purely to tell what SaveEntries should be in each profile

### SaveServices.cs
- Discover Valid profiles on disk, stored in **Profiles**
- Holds the current active profile's ISaveData instances in **_currentLoadedProfile**
- Read and writes saves

## How to use

### Recommended Project Structure
```text
res://
├── addons/
│   └── EZ-SaveSystem/          # The addon (also requires EZecs.Common for Service<T> / GameAutoload<T>)
└── Save/                       # Your game-specific save files
    ├── ProgressSave.cs         # One class per JSON file (implements ISaveData)
    ├── SettingsSave.cs         # (optional) additional save files
    ├── PlayerProfile.cs        # Schema mapping keys -> ISaveData types (implements IProfile)
    └── SaveAutoload.cs         # Godot Autoload that initializes SaveService on boot
```

---

### Step 1: Create Your Save Data Classes (`res://Save/*.cs`)
Create one plain C# class per JSON file you want inside a profile, implementing `ISaveData`:
- Include `public int Version { get; set; }`.
- **Always provide a public parameterless constructor** that initializes default values (used when creating a new profile or recovering from a missing/corrupted file).
- Stick to `System.Text.Json`-compatible types (primitives, `string`, `List<T>`, `Dictionary<string, T>`, plain DTO classes). Avoid `Godot.Resource` or `Godot.Node`. Both public properties and public fields are serialized (`IncludeFields = true`).

```csharp
using System.Collections.Generic;
using EZSaveSystem.SaveSystem;

namespace MyGame.Save;

public class ProgressSave : ISaveData
{
    public int Version { get; set; }
    public string PlayerName { get; set; }
    public int CurrentChapter { get; set; }
    public List<string> UnlockedIds { get; set; }

    public ProgressSave()
    {
        Version = 1;
        PlayerName = "Player";
        CurrentChapter = 1;
        UnlockedIds = new List<string>();
    }
}
```

---

### Step 2: Define Your Profile Schema (`res://Save/PlayerProfile.cs`)
Create a class implementing `IProfile` that lists every save entry belonging to a profile.
- Each dictionary key becomes the JSON filename (`"Progress"` -> `Progress.json`).
- Define `const string` keys here so callers don't hardcode strings.
- Do **not** instantiate this class; it is only used as a generic type parameter.

```csharp
using System;
using System.Collections.Generic;
using EZSaveSystem.SaveSystem;

namespace MyGame.Save;

public class PlayerProfile : IProfile
{
    public const string PROGRESS = "Progress";

    public static IReadOnlyDictionary<string, Type> SaveEntries { get; } = new Dictionary<string, Type>
    {
        [PROGRESS] = typeof(ProgressSave),
    };
}
```

---

### Step 3: Initialize on Boot via an Autoload (`res://Save/SaveAutoload.cs`)
Create a small Autoload node that initializes `SaveService<PlayerProfile>` when the game starts, then register it in **Project Settings -> Globals -> Autoload** (place it early, before scenes that read saves).

```csharp
using EZecs.Common;
using EZSaveSystem.SaveSystem;

namespace MyGame.Save;

public partial class SaveAutoload : GameAutoload<SaveAutoload>
{
    public override void _Ready()
    {
        base._Ready();
        SaveService<PlayerProfile>.Initialize();
    }
}
```

---

### Step 4: Await Initialization in Your Boot / Root Scene
`Initialize()` scans existing profiles synchronously, then **asynchronously** loads `LastSelectedProfile.txt`. Always await `Initialization` once before entering your main menu or reading save data:

```csharp
public override async void _Ready()
{
    await SaveService<PlayerProfile>.Instance.Initialization;
    // Safe to transition to MainMenu or read profile state now
}
```

---

### Step 5: Handle Profile Selection / First Launch
After `Initialization` finishes, check `CurrentProfileName`:
- **Non-null:** The last-used profile was automatically loaded and is ready to use.
- **`null`:** First launch (or no valid profiles exist yet). You must create or select a profile before calling `Get`, `Set`, or `Save`.

```csharp
var saveService = SaveService<PlayerProfile>.Instance;

// Option A: Single-slot / auto-create default profile
if (saveService.CurrentProfileName == null)
{
    var (ok, err) = await saveService.CreateNewProfile("Default");
}

// Option B: Multi-profile UI
// List existing profiles: saveService.Profiles
// Create new profile (automatically saves previous profile, activates the new one, and writes to disk):
var (created, createErr) = await saveService.CreateNewProfile(profileName);

// Switch to an existing profile (call Save() first if you have unsaved changes on the current profile):
var (loaded, loadErr) = await saveService.SelectProfile(profileName);
```

---

### Step 6: Read, Modify, and Save During Gameplay
`Get<T>` returns a direct reference to the in-memory save object. Neither mutating it nor calling `Set<T>` writes to disk—**always call `await Save()` when you want to persist changes.**

```csharp
var saveService = SaveService<PlayerProfile>.Instance;

// 1. Read (T must match the exact concrete type registered in SaveEntries)
var (ok, progress) = saveService.Get<ProgressSave>(PlayerProfile.PROGRESS);
if (ok)
{
    // 2a. Mutate in place...
    progress.CurrentChapter = 2;

    // 2b. ...or replace the whole object in memory
    // saveService.Set(PlayerProfile.PROGRESS, new ProgressSave());

    // 3. Flush all entries of the active profile to disk (A/B buffered)
    await saveService.Save();
}
```

---

### Adding a New Save File Later
To add another JSON file to an existing game:
1. Create a new `ISaveData` class with a parameterless constructor.
2. Add its key and `typeof(...)` to `PlayerProfile.SaveEntries`.

Existing player profiles will still load cleanly—when `SaveService` sees a missing `.json`, it automatically creates a default instance via the parameterless constructor.

### Removing or Replacing a Save File
It is safe to delete an `ISaveData` class and remove its entry from `PlayerProfile.SaveEntries`:
- `SaveService` only loads keys currently listed in `SaveEntries`, so any leftover/incompatible `.json` files on disk are automatically ignored—no errors will be raised and no unwanted files will be loaded.
- As long as you update or remove any code references to the deleted class elsewhere in your project, the save system will continue working cleanly.
- If you **reuse the same key** with an incompatible new class structure, either pick a new key name in `SaveEntries` or clear old local saves, since deserialization will attempt to parse the existing `.json` under that key.

### Editing Fields on an Existing Save File (Early Dev)
During early development, you don't need migration functions to evolve an existing `ISaveData` class:
- **Adding, removing, or renaming fields/properties is safe:** `System.Text.Json` ignores unknown keys left over from older `.json` files and leaves any newly added fields at the default values set in your parameterless constructor (just make sure new `List<T>` / `Dictionary<,>` fields are initialized in the constructor).
- **Avoid changing the type of a field while keeping the same name** (e.g., `int` -> `string`), as deserializing old JSON with a mismatched type throws a `JsonException`. If you need to change a field's type before migrations exist, rename the field or delete your local `user://saves/` folder.

### Where Files Are Saved on Disk
```text
user://saves/
├── LastSelectedProfile.txt
└── profiles/
    └── <ProfileName>/
        ├── pointer.txt          # "1" or "2" (latest valid snapshot)
        ├── Version_1/<Key>.json
        └── Version_2/<Key>.json
```

### Gotchas to Remember
- **Never call `Save()` when `CurrentProfileName == null`**—create or select a profile first.
- **`CreateNewProfile` already selects and saves the new profile**—don't call `SelectProfile` immediately after it.
- **`SelectProfile` does NOT auto-save the previous profile**—call `await Save()` before switching if needed.
- **`Get<T>` / `Set<T>` check exact type equality**, not base classes/interfaces.
