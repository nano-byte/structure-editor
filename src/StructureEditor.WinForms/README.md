# NanoByte Structure Editor for WinForms

NanoByte Structure Editor helps you build split-screen editors for your data structures, consisting of:

1. a collapsible tree-view of the data structure,
2. a graphical editor for the currently selected node in the tree (auto-generated or custom) and
3. a text editor with a serialized (e.g., XML or JSON) representation of the currently selected node.

This package provides the controls for Windows Forms.

    dotnet add package NanoByte.StructureEditor.WinForms

![Screenshot](https://raw.githubusercontent.com/nano-byte/structure-editor/master/doc/screenshot.png)

Add a `StructureEditor<T>` to your Form and describe your data structure:

```csharp
using NanoByte.Common;
using NanoByte.Common.Undo;
using NanoByte.StructureEditor.WinForms;

var editor = new StructureEditor<AddressBook> {Dock = DockStyle.Fill};
Controls.Add(editor);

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

Nodes are edited using a `PropertyGrid` by default. Derive from `NodeEditorBase<T>` to build [custom node editors](https://structure-editor.nano-byte.net/custom-editors.html).

## Related packages

- [NanoByte.StructureEditor.Json](https://www.nuget.org/packages/NanoByte.StructureEditor.Json/) adds support for JSON using System.Text.Json.
- [NanoByte.StructureEditor.NewtonsoftJson](https://www.nuget.org/packages/NanoByte.StructureEditor.NewtonsoftJson/) adds support for JSON using Newtonsoft.Json.
- [NanoByte.StructureEditor.EtoForms](https://www.nuget.org/packages/NanoByte.StructureEditor.EtoForms/) provides the same functionality for the cross-platform GUI toolkit Eto.Forms.

## Links

- [Documentation](https://structure-editor.nano-byte.net/)
- [Sample project](https://github.com/nano-byte/structure-editor/tree/master/src/Sample.WinForms)
