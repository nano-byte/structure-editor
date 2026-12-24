# NanoByte Structure Editor for Eto.Forms: WinForms extension

Adds better native controls to [NanoByte.StructureEditor.EtoForms](https://www.nuget.org/packages/NanoByte.StructureEditor.EtoForms/) when running on the [Eto.Forms](https://github.com/picoe/Eto) WinForms platform (Windows).

    dotnet add package NanoByte.StructureEditor.EtoForms.WinForms

This replaces the plain text box used by default with a text editor that supports syntax highlighting, folding and error underlining.

Call `.ApplyStructureEditor()` on the platform and pass the result to the `Application`, before creating any controls:

```csharp
using NanoByte.StructureEditor.EtoForms;

var platform = new Eto.WinForms.Platform().ApplyStructureEditor();
new Application(platform).Run(new MainForm());
```

This also applies the native handlers and styles from [NanoByte.Common.EtoForms.WinForms](https://www.nuget.org/packages/NanoByte.Common.EtoForms.WinForms/), so there is no need to call `.ApplyNanoByte()` yourself.

In a cross-platform application, only reference this package and call `.ApplyStructureEditor()` when building for Windows. See the [sample project](https://github.com/nano-byte/structure-editor/tree/master/src/Sample.EtoForms) for an example.

## Links

- [Documentation](https://structure-editor.nano-byte.net/)
- [Sample project](https://github.com/nano-byte/structure-editor/tree/master/src/Sample.EtoForms)
