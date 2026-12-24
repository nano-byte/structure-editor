---
title: Home
---

# NanoByte Structure Editor

NanoByte Structure Editor is a .NET library that helps you build split-screen editors for your data structures, consisting of:

1. a collapsible tree-view of the data structure,
2. a graphical editor for the currently selected node in the tree (auto-generated or [custom](custom-editors.md)) and
3. a text editor with a serialized ([XML or JSON](serialization-formats.md)) representation of the currently selected node.

This allows you to create an IDE-like experience for your users when editing complex domain specific languages, configuration files, etc..

![](screenshot.png)

## Choosing a frontend

The library is available for two GUI toolkits. Both share the same API for describing your data structure, storage and undo/redo. Add a reference to the NuGet package matching your application:

|                     | [NanoByte.StructureEditor.WinForms](https://www.nuget.org/packages/NanoByte.StructureEditor.WinForms/) | [NanoByte.StructureEditor.EtoForms](https://www.nuget.org/packages/NanoByte.StructureEditor.EtoForms/)                                   |
| ------------------- | ------------------------------------------------------------------------------------------------------ | ---------------------------------------------------------------------------------------------------------------------------------------- |
| GUI toolkit         | Windows Forms                                                                                          | [Eto.Forms](https://github.com/picoe/Eto)                                                                                                |
| Platforms           | Windows                                                                                                | Windows, Linux, macOS                                                                                                                    |
| Frameworks          | .NET Framework 4.5+, .NET 10.0+                                                                        | .NET Framework 4.7.2+, .NET 10.0+                                                                                                        |
| Editor control      | <xref:NanoByte.StructureEditor.WinForms.StructureEditor`1>                                             | <xref:NanoByte.StructureEditor.EtoForms.StructureEditor`1>                                                                               |
| Default node editor | <xref:NanoByte.StructureEditor.WinForms.PropertyGridNodeEditor`1>                                      | <xref:NanoByte.StructureEditor.EtoForms.PropertyEditorNodeEditor`1>                                                                      |
| Text editor         | [ICSharpCode.TextEditor](https://github.com/nano-byte/ICSharpCode.TextEditor) with syntax highlighting | Plain monospaced text box, replaceable via <xref:NanoByte.StructureEditor.EtoForms.ITextEditor>                                          |
| Sample              | [Sample.WinForms](https://github.com/nano-byte/structure-editor/tree/master/src/Sample.WinForms)       | [Sample.EtoForms](https://github.com/nano-byte/structure-editor/tree/master/src/Sample.EtoForms)                                         |

An Eto.Forms application additionally needs an `Eto.Platform.*` package for each platform it runs on (e.g., `Eto.Platform.Windows`, `Eto.Platform.Gtk`, `Eto.Platform.Mac64`).

## Dependencies

```mermaid
flowchart TD
    etoforms_winforms[NanoByte.StructureEditor.EtoForms.WinForms] --> winforms
    etoforms_winforms --> etoforms
    winforms[NanoByte.StructureEditor.WinForms] --> structure_editor
    etoforms[NanoByte.StructureEditor.EtoForms] --> structure_editor
    json[NanoByte.StructureEditor.Json] --> structure_editor
    newtonsoft_json[NanoByte.StructureEditor.NewtonsoftJson] --> structure_editor
    structure_editor[NanoByte.StructureEditor]
```

## Documentation

- [Getting started](getting-started.md): add the editor to your application, describe your data structure, load and save files
- [Polymorphic lists](polymorphic-lists.md) and [polymorphic properties](polymorphic-properties.md): support multiple concrete types behind a common base type
- [Storage](storage.md): load and save files, detect unsaved changes
- [Serialization formats](serialization-formats.md): use JSON or your own format instead of XML
- [Undo and redo](undo-redo.md): integrate undo/redo into your UI and custom editors
- [Custom node editors](custom-editors.md): replace the auto-generated editor for a data type
- [Context menus](context-menus.md): add your own actions to nodes in the tree
- [Custom frontends](custom-frontends.md): learn about the architecture and support other GUI toolkits
- [API reference](xref:NanoByte.StructureEditor)

## AI coding agents

If you use an AI coding agent, you can install the [`structure-editor` skill](https://github.com/nano-byte/agent-skills) to teach it how to work with Structure Editor. It prepares your data model, describes the structure, writes custom node editors and wires up loading, saving and undo/redo.

```bash
npx skills add nano-byte/agent-skills
```
