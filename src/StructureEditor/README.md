# NanoByte Structure Editor: Common base

UI-agnostic base logic for building split-screen editors for data structures.

You usually do not need to reference this package directly. Instead, pick the frontend for your GUI toolkit, which pulls it in automatically:

- [NanoByte.StructureEditor.WinForms](https://www.nuget.org/packages/NanoByte.StructureEditor.WinForms/) for Windows Forms
- [NanoByte.StructureEditor.EtoForms](https://www.nuget.org/packages/NanoByte.StructureEditor.EtoForms/) for [Eto.Forms](https://github.com/picoe/Eto) (Windows, Linux, macOS)

Reference it directly if you want to add support for another GUI toolkit or serialization format:

    dotnet add package NanoByte.StructureEditor

It contains the parts shared by all frontends:

- `IStructureEditor<T>` is the entry point of the fluent API for describing your data structure.
- `StructureEditorPresenter<T>` implements the toolkit-neutral logic, such as building the tree, tracking the selection, adding and removing elements and applying text edits. See [Custom frontends](https://structure-editor.nano-byte.net/custom-frontends.html) for how to build your own frontend on top of it.
- `INodeEditor<T>` is the contract for graphical editors for individual nodes.
- `IStructureSerializer` converts nodes to and from text. `XmlStructureSerializer` is the default implementation. See [Custom formats](https://structure-editor.nano-byte.net/serialization-formats.html#custom-formats) for how to add your own.
- `SerializingCommandManager<T>` loads and saves files using any `IStructureSerializer`.

## Related packages

- [NanoByte.StructureEditor.Json](https://www.nuget.org/packages/NanoByte.StructureEditor.Json/) adds support for JSON using System.Text.Json.
- [NanoByte.StructureEditor.NewtonsoftJson](https://www.nuget.org/packages/NanoByte.StructureEditor.NewtonsoftJson/) adds support for JSON using Newtonsoft.Json.

## Links

- [Documentation](https://structure-editor.nano-byte.net/)
