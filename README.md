# NanoByte Structure Editor

[![Build](https://github.com/nano-byte/structure-editor/actions/workflows/build.yml/badge.svg)](https://github.com/nano-byte/structure-editor/actions/workflows/build.yml)
[![NuGet WinForms](https://img.shields.io/nuget/v/NanoByte.StructureEditor.WinForms.svg?label=nuget%20winforms)](https://www.nuget.org/packages/NanoByte.StructureEditor.WinForms/)
[![NuGet Eto.Forms](https://img.shields.io/nuget/v/NanoByte.StructureEditor.EtoForms.svg?label=nuget%20eto.forms)](https://www.nuget.org/packages/NanoByte.StructureEditor.EtoForms/)
[![API documentation](https://img.shields.io/badge/api-docs-orange.svg)](https://structure-editor.nano-byte.net/)  
NanoByte Structure Editor is a .NET library that helps you build split-screen editors for your data structures, consisting of:

1. a collapsible tree-view of the data structure,
2. a graphical editor for the currently selected node in the tree (auto-generated or custom) and
3. a text editor with a serialized (e.g., XML or JSON) representation of the currently selected node.

This allows you to create an IDE-like experience for your users when editing complex domain specific languages, configuration files, etc..

![Screenshot](https://raw.githubusercontent.com/nano-byte/structure-editor/master/doc/screenshot.png)

## Usage

The library is available for two GUI toolkits. Both share the same API for describing your data structure, storage and undo/redo. Add a reference to the NuGet package matching your application:

| NuGet package                                                                                          | GUI toolkit                               | Platforms             | Frameworks                        |
| ------------------------------------------------------------------------------------------------------ | ----------------------------------------- | --------------------- | --------------------------------- |
| [NanoByte.StructureEditor.WinForms](https://www.nuget.org/packages/NanoByte.StructureEditor.WinForms/) | Windows Forms                             | Windows               | .NET Framework 4.5+, .NET 10.0+   |
| [NanoByte.StructureEditor.EtoForms](https://www.nuget.org/packages/NanoByte.StructureEditor.EtoForms/) | [Eto.Forms](https://github.com/picoe/Eto) | Windows, Linux, macOS | .NET Framework 4.7.2+, .NET 10.0+ |

An Eto.Forms application additionally needs an `Eto.Platform.*` package for each platform it runs on (e.g., `Eto.Platform.Windows`, `Eto.Platform.Gtk`, `Eto.Platform.Mac64`).  
On Windows you can also add [NanoByte.StructureEditor.EtoForms.WinForms](https://www.nuget.org/packages/NanoByte.StructureEditor.EtoForms.WinForms/) for better native controls, such as a text editor with syntax highlighting.

Create an editor, describe your data structure and then load and save files:

```csharp
var editor = new StructureEditor<AddressBook>();
Controls.Add(editor); // with Eto.Forms: form.Content = editor;

// Describe the data structure
editor.DescribeRoot("Address Book")
      .AddList("Group", x => x.Groups);
editor.Describe<Group>()
      .AddList("Contact", x => x.Contacts);
editor.Describe<Contact>()
      .AddProperty("Work Address", x => PropertyPointer.ForNullable(() => x.WorkAddress));

// Load an XML file
editor.Open(CommandManager<AddressBook>.Load(path));

// Save the XML file, unless there is invalid input
if (editor.TryCommitPendingChanges())
    editor.CommandManager.Save(path);
```

Data is serialized as XML by default. To use JSON instead, add a reference to one of these NuGet packages:

| NuGet package                                                                                                      | JSON library     | Frameworks                        |
| ------------------------------------------------------------------------------------------------------------------ | ---------------- | --------------------------------- |
| [NanoByte.StructureEditor.Json](https://www.nuget.org/packages/NanoByte.StructureEditor.Json/)                     | System.Text.Json | .NET Framework 4.7.2+, .NET 10.0+ |
| [NanoByte.StructureEditor.NewtonsoftJson](https://www.nuget.org/packages/NanoByte.StructureEditor.NewtonsoftJson/) | Newtonsoft.Json  | .NET Framework 4.5+, .NET 10.0+   |

For more complete setups, take a look at the [WinForms sample](https://github.com/nano-byte/structure-editor/tree/master/src/Sample.WinForms) and the [Eto.Forms sample](https://github.com/nano-byte/structure-editor/tree/master/src/Sample.EtoForms).

### AI coding agents

If you use an AI coding agent, you can install the [`structure-editor` skill](https://github.com/nano-byte/agent-skills) to teach it how to work with Structure Editor. It prepares your data model, describes the structure, writes custom node editors and wires up loading, saving and undo/redo.

```bash
npx skills add nano-byte/agent-skills
```

## Building

The source code is in [`src/`](https://github.com/nano-byte/structure-editor/tree/master/src), config for building the API documentation is in [`doc/`](https://github.com/nano-byte/structure-editor/tree/master/doc) and generated build artifacts are placed in `artifacts/`. The source code does not contain version numbers. Instead the version is determined during CI using [GitVersion](https://gitversion.net/).

To build install [Visual Studio 2026 v18.12 or newer](https://www.visualstudio.com/downloads/) and run `.\build.ps1`.  
On Linux and macOS you can run `./build.sh` to compile the solution with the .NET SDK. This skips the .NET Framework targets that require Visual Studio, the unit tests (which depend on WinForms) and the documentation.

## Contributing

We welcome contributions to this project such as bug reports, recommendations and pull requests.

This repository contains an [EditorConfig](http://editorconfig.org/) file. Please make sure to use an editor that supports it to ensure consistent code style, file encoding, etc.. For full tooling support for all style and naming conventions consider using JetBrains' [ReSharper](https://www.jetbrains.com/resharper/) or [Rider](https://www.jetbrains.com/rider/) products.
