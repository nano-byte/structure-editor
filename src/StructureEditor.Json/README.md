# NanoByte Structure Editor: System.Text.Json extension

Adds support for JSON using [System.Text.Json](https://learn.microsoft.com/en-us/dotnet/api/system.text.json) to NanoByte Structure Editor, instead of the default XML.

    dotnet add package NanoByte.StructureEditor.Json

Use this together with [NanoByte.StructureEditor.WinForms](https://www.nuget.org/packages/NanoByte.StructureEditor.WinForms/) or [NanoByte.StructureEditor.EtoForms](https://www.nuget.org/packages/NanoByte.StructureEditor.EtoForms/).

Pass a `JsonStructureSerializer` to `SerializingCommandManager<T>` to load and save JSON files. This also switches the text editor to JSON:

```csharp
editor.Open(SerializingCommandManager<AddressBook>.Load(path, JsonStructureSerializer.Instance));
// ...
if (editor.TryCommitPendingChanges())
    editor.CommandManager.Save(path);
```

To only change the format of the text editor, set the `Serializer` property instead:

```csharp
editor.Serializer = JsonStructureSerializer.Instance;
```

By default, the output is indented and existing collections are populated in place, so that get-only collection properties work. Customize this by starting from `DefaultOptions`:

```csharp
var options = JsonStructureSerializer.DefaultOptions;
options.Converters.Add(new JsonStringEnumConverter());
editor.Serializer = new JsonStructureSerializer(options);
```

Polymorphic lists and properties need a type discriminator. Annotate the base type with `[JsonPolymorphic]` and one `[JsonDerivedType]` per concrete type:

```csharp
[JsonPolymorphic]
[JsonDerivedType(typeof(LandlineNumber), nameof(LandlineNumber))]
[JsonDerivedType(typeof(MobileNumber), nameof(MobileNumber))]
public abstract class PhoneNumber { /* ... */ }
```

## Links

- [Documentation](https://structure-editor.nano-byte.net/)
- [Serialization formats](https://structure-editor.nano-byte.net/serialization-formats.html)
