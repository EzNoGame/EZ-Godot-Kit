# EZ-ItemGenerator
- **EZ-ItemGenerator is a Godot EditorPlugin that adds an "Item Generator" dock for scaffolding `EZ-ItemSystem` C# item classes, duplicating metadata `.tres` templates, and regenerating `res://Generated/ItemRegistry.g.cs`.**

## Dependencies
- **EZ-ItemSystem** (`EZItemSystem.ItemSystem`) — reads `[Item(itemClass, id)]` attributes (`ItemAttribute`), filters the template picker by `AbstractMetadataResource`, and generates `EZItemSystem.ItemSystem.ItemRegistry` consumed by `GalleryAutoLoad`.

## Files
### plugin.cfg
- Godot EditorPlugin manifest (`name = "ItemGenerator"`, `script = "Generator.cs"`).

### Generator.cs (`EZItemSystem.ItemSystem.EditorPlugin`, `#if TOOLS`)
- `[Tool]` `EditorPlugin` that docks an **Item Generator** panel into `DockSlot.LeftBr` (bottom-left dock).
- Provides three actions:
  - **Init (run when first install this plugin)** — creates `res://Resources/Items` and `res://ItemTemplates`, then generates an initial `res://Generated/ItemRegistry.g.cs`.
  - **Generate** — creates `<ScriptOutputFolder>/<ItemID><ItemClass>.cs`, saves a duplicated `.tres` metadata file to `res://Resources/Items/<ItemClass>/<ItemID><ItemClass>Metadata.tres`, regenerates `ItemRegistry.g.cs`, and rescans the Godot filesystem.
  - **Regenerate Registry** — scans all `.tres` files under `res://Resources/Items`, reflects over loaded assemblies for `[Item(itemClass, id)]` classes, and writes `res://Generated/ItemRegistry.g.cs`.

---

## How to use

### Step 1: Install and Enable the Plugin
1. Place `EZ-ItemGenerator` inside your project's `res://addons/EZ-ItemGenerator/` directory (alongside `EZ-ItemSystem` and `EZ-Common`).
2. Create an empty `res://Generated/` directory if your project does not have one yet.
3. Build your C# solution in Godot so the editor compiles the plugin script.
4. Enable **ItemGenerator** in **Project Settings -> Plugins**.
5. Locate the **Item Generator** tab in the bottom-left dock and click **Init (run when first install this plugin)** once. This creates `res://Resources/Items/`, `res://ItemTemplates/`, and an initial `res://Generated/ItemRegistry.g.cs`.

---

### Step 2: Prepare a Resource Template and Base Item Class
Before generating items for a category (e.g., `Weapon`):
1. Define your metadata resource class inheriting `AbstractMetadataResource` (e.g., `WeaponMetadata.cs`).
2. In Godot, create a blank `.tres` instance of `WeaponMetadata` and save it under **`res://ItemTemplates/`** (or next to the script—**never** inside `res://Resources/Items/`). Its field values do not matter; it only serves as a cloneable template.
3. Define your category base item class inheriting `AbstractItem<WeaponMetadata>` (e.g., `AbstractWeapon.cs`).

*(See `EZ-ItemSystem/README.md` for full code examples of `WeaponMetadata` and `AbstractWeapon`.)*

---

### Step 3: Generate a New Item
In the **Item Generator** dock:
1. **Item Class** — category name, e.g., `Weapon` (becomes the first argument of `[Item(...)]` and subfolder under `res://Resources/Items/`).
2. **Item ID** — unique identifier within that class, e.g., `Sword` (becomes the second argument of `[Item(...)]`).
3. **Browse for base class file** — select `AbstractWeapon.cs` (populates the base class name from the file's basename, or type it manually).
4. **Resource Template** — pick your template `.tres` (e.g., `WeaponMetadataTemplate.tres`).
5. **Browse script destination** — choose where the new C# script should be saved (e.g., `res://Items/Weapons`).
6. Click **Generate**.

This generates two files:
- `<ScriptDestination>/SwordWeapon.cs`:
  ```csharp
  using EZItemSystem.ItemSystem;
  using System;
  using Godot;


  [Item("Weapon", "Sword")]
  public class SwordWeapon : AbstractWeapon
  {
  }
  ```
- `res://Resources/Items/Weapon/SwordWeaponMetadata.tres` (cloned from your template with `ItemClass = "Weapon"` and `ItemID = "Sword"` pre-filled).

---

### Step 4: Implement the Item, Build, and Regenerate Registry
1. Open the generated `SwordWeapon.cs`, add your namespace/constructors (e.g., `public SwordWeapon(WeaponMetadata metadata) : base(metadata)`), and implement any abstract members such as `GetState()`.
2. Fill in the item's stats inside `res://Resources/Items/Weapon/SwordWeaponMetadata.tres` in the Inspector.
3. **Build the C# project** in Godot.
4. Click **Regenerate Registry** in the **Item Generator** dock so `res://Generated/ItemRegistry.g.cs` picks up the newly compiled `[Item("Weapon", "Sword")]` class.

---

### Hardcoded Project Paths
| Path | Purpose |
| --- | --- |
| `res://Generated/ItemRegistry.g.cs` | Auto-generated `EZItemSystem.ItemSystem.ItemRegistry` |
| `res://Resources/Items/<ItemClass>/` | Output folder for generated `*Metadata.tres` files (and scanned for registry generation) |
| `res://ItemTemplates/` | Created by **Init** as a safe home for template `.tres` files |

---

### Gotchas to Remember
- **Always build the C# project before clicking Regenerate Registry for new items.** `Regenerate Registry` inspects loaded assemblies via reflection. On the initial **Generate** click, the brand-new `.cs` file has not been compiled yet, so you will see `No class found with [Item(...)]. Skipping registry entry.` until you finish editing the script, build, and click **Regenerate Registry**.
- **Ensure `res://Generated/` exists before running Init or Regenerate Registry.** `UpdateRegistry()` writes directly to `res://Generated/ItemRegistry.g.cs` and expects the `res://Generated/` folder to already exist.
- **Generated scripts are bare skeletons.** Expect initial compiler errors if your base class lives in a namespace, requires a constructor, or has abstract methods like `GetState()`.
- **Keep template `.tres` files out of `res://Resources/Items/`.** Any `.tres` under `res://Resources/Items/` with missing `ItemClass`/`ItemID` will log errors during **Regenerate Registry** and be loaded by `GalleryAutoLoad`.
- **Existing scripts are never overwritten.** If `<ItemID><ItemClass>.cs` already exists at the destination path, `Generate` prints an error and skips writing the script.
- **Duplicate `[Item(itemClass, id)]` attributes are rejected.** If two classes share the same `(ItemClass, ID)` pair, the registry keeps the first one found and prints an error.
