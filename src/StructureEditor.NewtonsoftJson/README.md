# NanoByte Structure Editor: Newtonsoft.Json extension

Adds support for JSON using [Newtonsoft.Json](https://www.newtonsoft.com/json) to NanoByte Structure Editor, instead of the default XML.

    dotnet add package NanoByte.StructureEditor.NewtonsoftJson

Use this together with [NanoByte.StructureEditor.WinForms](https://www.nuget.org/packages/NanoByte.StructureEditor.WinForms/) or [NanoByte.StructureEditor.EtoForms](https://www.nuget.org/packages/NanoByte.StructureEditor.EtoForms/).

Pass a `NewtonsoftJsonStructureSerializer` to `SerializingCommandManager<T>` to load and save JSON files. This also switches the text editor to JSON:

```csharp
editor.Open(SerializingCommandManager<AddressBook>.Load(path, NewtonsoftJsonStructureSerializer.Instance));
// ...
if (editor.TryCommitPendingChanges())
    editor.CommandManager.Save(path);
```

To only change the format of the text editor, set the `Serializer` property instead:

```csharp
editor.Serializer = NewtonsoftJsonStructureSerializer.Instance;
```

By default, the output is indented. Customize this by starting from `DefaultSettings`:

```csharp
var settings = NewtonsoftJsonStructureSerializer.DefaultSettings;
settings.Converters.Add(new StringEnumConverter());
editor.Serializer = new NewtonsoftJsonStructureSerializer(settings);
```

Polymorphic lists and properties need `TypeNameHandling.Auto`. Always combine it with a `SerializationBinder` that only allows your own types. Otherwise, loading untrusted JSON can instantiate arbitrary types. See [Polymorphism](https://structure-editor.nano-byte.net/serialization-formats.html#polymorphism) for an example.

## Links

- [Documentation](https://structure-editor.nano-byte.net/)
- [Serialization formats](https://structure-editor.nano-byte.net/serialization-formats.html)
