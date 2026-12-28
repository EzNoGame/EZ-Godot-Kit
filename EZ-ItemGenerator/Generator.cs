using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text;
using Godot;

#if TOOLS
namespace EZItemSystem.ItemSystem.EditorPlugin;

[Tool]
public partial class Generator : Godot.EditorPlugin
{
    //UI
    private Control _dock = null!;
    private LineEdit _itemClassInput = null!;
    private LineEdit _idInput = null!;
    

    private EditorFileDialog _baseClassFileDialog = null!;
    private LineEdit _baseClassLineEdit = null!;

    private EditorResourcePicker _resourceClassPicker = null!;
    
    private EditorFileDialog _scriptOutputFolderDialog = null!;
    private LineEdit _scriptOutputFolderLineEdit = null!;

    private Button _generateButton = null!;
    private Button _regenerateRegistryButton = null!;
    private Button _initButton = null!;
    
    private string GeneratedScriptPath => "res://Generated/ItemRegistry.g.cs";
    private string MetadataDestinationPath => "res://Resources/Items";

    public override void _EnterTree()
    {
        base._EnterTree();
        _dock = BuildDock();
        
        AddControlToDock(DockSlot.LeftBr, _dock);
    }

    public override void _ExitTree()
    {
        base._ExitTree();
        RemoveControlFromDocks(_dock);
        _dock.QueueFree();
    }

    public override string _GetPluginName()
    {
        return "Item Generator";
    }

    private Control BuildDock()
    {
        var root = new VBoxContainer();
        root.Name = "Item Generator";
        
        root.AddChild(new Label{Text = "EZ Item Generator"});
        _itemClassInput = AddEditLine(root, "Item Class", "e.g. Weapon");
        _idInput = AddEditLine(root, "Item ID", "e.g. Sword");

        var baseClassHbox = new HBoxContainer();
        _baseClassFileDialog = new EditorFileDialog {
            FileMode = FileDialog.FileModeEnum.OpenFile,
            Access = FileDialog.AccessEnum.Resources,
            CurrentDir = "res://"
        };
        var baseClassSelectionButton = new Button(){Text = "Browse for base class file"};
        _baseClassLineEdit = new LineEdit();
        _baseClassLineEdit.SetHSizeFlags(Control.SizeFlags.ExpandFill);
        baseClassSelectionButton.Pressed += OnBrowseFilePressed;
        _baseClassFileDialog.FileSelected += baseClassPathSelected;
        baseClassHbox.AddChild(baseClassSelectionButton);
        baseClassHbox.AddChild(_baseClassLineEdit);
        root.AddChild(_baseClassFileDialog);
        root.AddChild(baseClassHbox);

        var templatePickerHBox = new HBoxContainer();
        _resourceClassPicker = new EditorResourcePicker()
        {
            BaseType = "AbstractMetadataResource",
        };
        _resourceClassPicker.SetHSizeFlags(Control.SizeFlags.ExpandFill);

        var label = new Label { Text = "Resource Template: " };
        label.SetHSizeFlags(Control.SizeFlags.ExpandFill);
        templatePickerHBox.AddChild(label);
        templatePickerHBox.AddChild(_resourceClassPicker);
        root.AddChild(templatePickerHBox);


        var scriptOutputPathHbox = new HBoxContainer();
        var browseScriptOutputFolderButton = new Button(){Text = "Browse script destination"};
        browseScriptOutputFolderButton.Pressed += ShowFolderDialog;
        _scriptOutputFolderDialog = new EditorFileDialog 
        {
            FileMode = FileDialog.FileModeEnum.OpenDir,
            Access = FileDialog.AccessEnum.Resources,
            CurrentDir = "res://"
        };
        _scriptOutputFolderDialog.DirSelected += OnScriptOutputFolderSelected;
        _scriptOutputFolderLineEdit = new LineEdit();
        _scriptOutputFolderLineEdit.SetHSizeFlags(Control.SizeFlags.ExpandFill);
        scriptOutputPathHbox.AddChild(browseScriptOutputFolderButton);
        scriptOutputPathHbox.AddChild(_scriptOutputFolderLineEdit);
        root.AddChild(scriptOutputPathHbox);
        root.AddChild(_scriptOutputFolderDialog);

        _generateButton = new Button { Text = "Generate" };
        _generateButton.Pressed += OnGeneratePressed;
        root.AddChild(_generateButton);
        
        _regenerateRegistryButton = new Button { Text = "Regenerate Registry" };
        _regenerateRegistryButton.Pressed += UpdateRegistry;
        root.AddChild(_regenerateRegistryButton);
        
        _initButton = new Button{ Text = "Init(run when first install this plugin)" };
        _initButton.Pressed += Init;
        root.AddChild(_initButton);
        
        return root;
    }

    private void OnBrowseFilePressed()
    {
        if (!string.IsNullOrWhiteSpace(_baseClassLineEdit.Text) && DirAccess.DirExistsAbsolute(_baseClassLineEdit.Text))
        {
            _baseClassFileDialog.CurrentDir = _baseClassLineEdit.Text;
        }

        _baseClassFileDialog.PopupCenteredRatio(0.5f);
    }

    private void baseClassPathSelected(string path)
    {
        _baseClassLineEdit.Text = path.GetFile().GetBaseName();
    }

    private void ShowFolderDialog()
    {
        if (!string.IsNullOrWhiteSpace(_scriptOutputFolderLineEdit.Text) && DirAccess.DirExistsAbsolute(_scriptOutputFolderLineEdit.Text))
        {
            _scriptOutputFolderDialog.CurrentDir = _scriptOutputFolderLineEdit.Text;
        }

        _scriptOutputFolderDialog.PopupCenteredRatio(0.5f);
    }

    private void OnScriptOutputFolderSelected(string dir)
    {
        _scriptOutputFolderLineEdit.Text = dir;
    }

    private void Init()
    {
        var ResourcePath = "res://Resources/Items";
        var TemplatePath = "res://ItemTemplates";

        
        Directory.CreateDirectory(ProjectSettings.GlobalizePath(ResourcePath));
        Directory.CreateDirectory(ProjectSettings.GlobalizePath(TemplatePath));
        
        UpdateRegistry();
    }

    private LineEdit AddEditLine(VBoxContainer root, string title, string placeholder)
    {
        var hbox = new HBoxContainer();
        
        var label = new Label { Text = title + ":" };
        label.SetHSizeFlags(Control.SizeFlags.ExpandFill);
        
        var lineEdit = new LineEdit { PlaceholderText = placeholder };
        lineEdit.SetExpandToTextLengthEnabled(true);
        lineEdit.SetHSizeFlags(Control.SizeFlags.ExpandFill);
        
        hbox.AddChild(label);
        hbox.AddChild(lineEdit);
        root.AddChild(hbox);
        return lineEdit;
    }
    
    private void OnGeneratePressed()
    {
        if(_resourceClassPicker.GetEditedResource() == null)
        {
            GD.PrintErr("Please select a metadata resource class.");
            return;
        }
        
        try
        {
            GD.Print("Generating item class...");
            GenerateItemClass();
            GD.Print("Generating resource...");
            GenerateResource();
            GD.Print("Updating registry...");
            UpdateRegistry();
            GD.Print("Done!");
            EditorInterface.Singleton.GetResourceFilesystem().Scan();
        }
        catch (Exception e)
        {
            GD.PrintErr(e);
            throw;
        }
    }

    private void GenerateItemClass()
    {
        if(_idInput.Text == "" || _itemClassInput.Text == "" || _baseClassLineEdit.Text == "")
        {
            GD.PrintErr("Please fill in all fields.");
            return;
        }
        
        EnsureDirectoryExists(_scriptOutputFolderLineEdit.Text);
        var scriptPath = ProjectSettings.GlobalizePath(Path.Combine(_scriptOutputFolderLineEdit.Text, $"{_idInput.Text + _itemClassInput.Text}.cs")) ;

        if (System.IO.File.Exists(scriptPath))
        {
            GD.PrintErr(
                $"File already exists at {scriptPath}. Please choose a different name or delete the existing file.");
            return;
        }

        var sb = new StringBuilder();
        sb.AppendLine("using EZItemSystem.ItemSystem;");
        sb.AppendLine("using System;");
        sb.AppendLine("using Godot;");
        sb.AppendLine("\n");
        sb.AppendLine($"[Item(\"{_itemClassInput.Text}\", \"{_idInput.Text}\")]");
        sb.AppendLine($"public class {_idInput.Text + _itemClassInput.Text} : {_baseClassLineEdit.Text}");
        sb.AppendLine("{");
        sb.AppendLine("}");
        
        System.IO.File.WriteAllText(scriptPath, sb.ToString(), Encoding.UTF8);
    }
    
    private void GenerateResource()
    {
        EnsureDirectoryExists(MetadataDestinationPath + "/" + _itemClassInput.Text);
        var resourcePath = ProjectSettings.GlobalizePath(
                                                        System.IO.Path.Combine(MetadataDestinationPath +"/" +_itemClassInput.Text, $"{_idInput.Text}{_itemClassInput.Text}Metadata.tres"));
        
        var template = _resourceClassPicker.GetEditedResource();
        var resource = template.Duplicate(false) as Resource;
        if(resource == null)
        {
            GD.PrintErr("Failed to create resource instance.");
            return;
        }
        
        resource.Set("ItemID", _idInput.Text);
        resource.Set("ItemClass", _itemClassInput.Text);
        
        var error = ResourceSaver.Save(resource, resourcePath);
    }

    private void UpdateRegistry()
    {
        var thisPath = GetScript().As<Script>().ResourcePath.GetBaseDir();
        var registryPath = GeneratedScriptPath;
        registryPath = ProjectSettings.GlobalizePath(registryPath);
        if (!System.IO.File.Exists(registryPath))
        {
            GD.Print($"Registry file not found at {registryPath}. Now creating.");
        }
        
        var entries = new List<(string, string, string)>();
        RecursiveGetAllMetadataEntries(ProjectSettings.GlobalizePath(MetadataDestinationPath), out entries);

        var itemTypeMap = BuildItemTypeMap();

        var sb = new StringBuilder();
        sb.AppendLine("using System;");
        sb.AppendLine("using System.Collections.Generic;");
        sb.AppendLine("\n");
        sb.AppendLine("namespace EZItemSystem.ItemSystem");
        sb.AppendLine("{");
        sb.AppendLine("    public static class ItemRegistry");
        sb.AppendLine("    {");
        sb.AppendLine("        /// <summary>");
        sb.AppendLine("        /// This method will be automatically generated");
        sb.AppendLine("        /// </summary>");
        sb.AppendLine("        /// <param name=\"itemRegistry\"></param>");
        sb.AppendLine("        public static void RegisterAllItem(out Dictionary<(string,string), Type> itemRegistry)");
        sb.AppendLine("        {");
        sb.AppendLine("            itemRegistry = new Dictionary<(string, string), Type>");
        sb.AppendLine("            {");
        foreach (var entry in entries)        {
            if (!itemTypeMap.TryGetValue((entry.Item1, entry.Item2), out var itemType))
            {
                GD.PrintErr($"No class found with [Item(\"{entry.Item1}\", \"{entry.Item2}\")]. Skipping registry entry.");
                continue;
            }
            sb.AppendLine($"                [(\"{entry.Item1}\", \"{entry.Item2}\")] = typeof({itemType.FullName}),");
        }
        sb.AppendLine("            };");
        sb.AppendLine("        }");
        sb.AppendLine("    }");
        sb.AppendLine("}");
        
        System.IO.File.WriteAllText(registryPath, sb.ToString(), Encoding.UTF8);
        
    }

    private Dictionary<(string, string), Type> BuildItemTypeMap()
    {
        var map = new Dictionary<(string, string), Type>();
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type[] types;
            try
            {
                types = assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException e)
            {
                types = e.Types;
            }

            foreach (var type in types)
            {
                if (type == null)
                {
                    continue;
                }

                if (Attribute.GetCustomAttribute(type, typeof(ItemAttribute)) is not ItemAttribute attribute)
                {
                    continue;
                }

                var key = (attribute.ItemClass, attribute.ID);
                if (map.TryGetValue(key, out var existing))
                {
                    GD.PrintErr($"Duplicate [Item(\"{attribute.ItemClass}\", \"{attribute.ID}\")] on {existing.FullName} and {type.FullName}. Keeping {existing.FullName}.");
                    continue;
                }

                map[key] = type;
            }
        }

        return map;
    }

    private void RecursiveGetAllMetadataEntries(string globalizePath, out List<(string, string, string)> entries)
    {
        var root = ProjectSettings.GlobalizePath(globalizePath);
        entries = new List<(string, string, string)>();
        if (!System.IO.Directory.Exists(root))
        {
            GD.PrintErr($"Directory not found: {root}");
            return;
        }
        
        foreach (var file in System.IO.Directory.GetFiles(root, "*.tres", SearchOption.AllDirectories))
        {
            var res = ResourceLoader.Load(file);
            var itemClass = res.Get("ItemClass").As<string>();
            var id = res.Get("ItemID").As<string>();
            if (string.IsNullOrEmpty(itemClass) || string.IsNullOrEmpty(id))            {
                GD.PrintErr($"Invalid metadata resource at {file}. Missing ItemClass or ID.");
                continue;
            }
            entries.Add((itemClass, id, id+itemClass));
        }
    }

    private void EnsureDirectoryExists(string path)
    {
        var fullPath = ProjectSettings.GlobalizePath( path + "/");
        if (!System.IO.Directory.Exists(fullPath))
        {
            System.IO.Directory.CreateDirectory(fullPath);
        }
    }
}
#endif