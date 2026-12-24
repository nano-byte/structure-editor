# NanoByte Structure Editor for Eto.Forms

NanoByte Structure Editor helps you build split-screen editors for your data structures, consisting of:

1. a collapsible tree-view of the data structure,
2. a graphical editor for the currently selected node in the tree (auto-generated or custom) and
3. a text editor with a serialized (e.g., XML or JSON) representation of the currently selected node.

This package provides the controls for [Eto.Forms](https://github.com/picoe/Eto), which runs on Windows, Linux and macOS.

    dotnet add package NanoByte.StructureEditor.EtoForms

Your application additionally needs an `Eto.Platform.*` package for each platform it runs on (e.g., `Eto.Platform.Windows`, `Eto.Platform.Gtk`, `Eto.Platform.Mac64`).

![Screenshot](https://raw.githubusercontent.com/nano-byte/structure-editor/master/doc/screenshot.png)  
_Screenshot shows the WinForms version. The appearance differs depending on the platform._

Add a `StructureEditor<T>` to your Form and describe your data structure:

```csharp
using NanoByte.Common;
using NanoByte.Common.Undo;
using NanoByte.StructureEditor.EtoForms;

var editor = new StructureEditor<AddressBook>();
form.Content = editor;

editor.DescribeRoot("Address Book")
      .AddList("Group", x => x.Groups);
editor.Describe<Group>()
      .AddList("Contact", x => x.Contacts);
editor.Describe<Contact>()
      .AddProperty("Work Address", x => PropertyPointer.ForNullable(() => x.WorkAddress));
```

Then load and save files:

```csharp
// Load an XML file
editor.Open(CommandManager<AddressBook>.Load(path));

// Save the XML file, unless there is invalid input
if (editor.TryCommitPendingChanges())
    editor.CommandManager.Save(path);
```

All edits share a single undo stack, available via `editor.Undo()` and `editor.Redo()`.

Nodes are edited using an auto-generated property editor by default. Derive from `NodeEditorBase<T>` to build [custom node editors](https://structure-editor.nano-byte.net/custom-editors.html).

## Related packages

- [NanoByte.StructureEditor.EtoForms.WinForms](https://www.nuget.org/packages/NanoByte.StructureEditor.EtoForms.WinForms/) adds better native controls on Windows, such as a text editor with syntax highlighting.
- [NanoByte.StructureEditor.Json](https://www.nuget.org/packages/NanoByte.StructureEditor.Json/) adds support for JSON using System.Text.Json.
- [NanoByte.StructureEditor.NewtonsoftJson](https://www.nuget.org/packages/NanoByte.StructureEditor.NewtonsoftJson/) adds support for JSON using Newtonsoft.Json.
- [NanoByte.StructureEditor.WinForms](https://www.nuget.org/packages/NanoByte.StructureEditor.WinForms/) provides the same functionality for Windows Forms.

## Links

- [Documentation](https://structure-editor.nano-byte.net/)
- [Sample project](https://github.com/nano-byte/structure-editor/tree/master/src/Sample.EtoForms)
