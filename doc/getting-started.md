# Getting started

Add a reference to the [NanoByte.StructureEditor.WinForms](https://www.nuget.org/packages/NanoByte.StructureEditor.WinForms/) or [NanoByte.StructureEditor.EtoForms](https://www.nuget.org/packages/NanoByte.StructureEditor.EtoForms/) NuGet package, depending on your GUI toolkit.

Code snippets in this documentation work with both packages unless shown in separate tabs or marked otherwise. Import the namespace matching your package (`NanoByte.StructureEditor.WinForms` or `NanoByte.StructureEditor.EtoForms`).

## Adding the editor

Create an instance of `StructureEditor<T>` and add it to your Form:

# [WinForms](#tab/winforms)

```csharp
var editor = new StructureEditor<AddressBook>();
Controls.Add(editor);
```

# [Eto.Forms](#tab/etoforms)

```csharp
var editor = new StructureEditor<AddressBook>();
form.Content = editor;
```

---

Alternatively, you may want to derive your own class from `StructureEditor<T>`. This lets you keep the description of your data structure in one place and, with WinForms, use the graphical designer in Visual Studio (which does not support generic types) to place the editor on your Form.
```csharp
public class AddressBookEditor : StructureEditor<AddressBook>
{}
```

## Describing your data structure

You need to "describe" your data structure to the editor. You can do this directly after instantiating the editor or in the constructor of your derived class.
- Call [DescribeRoot()](xref:NanoByte.StructureEditor.IStructureEditor`1#NanoByte_StructureEditor_IStructureEditor_1_DescribeRoot_System_String_) and then use the fluent API provided as a return value to describe the properties on your main data type.
- Call [Describe<TContainer>()](xref:NanoByte.StructureEditor.IStructureEditor`1#NanoByte_StructureEditor_IStructureEditor_1_Describe__1) to describe the properties on a data type `TContainer` exposed by another property. You can use multiple calls with different type parameters to describe arbitrarily deep hierarchies.

```csharp
editor.DescribeRoot("Address Book")
      .AddList("Group", x => x.Groups);
editor.Describe<IContactContainer>()
      .AddList("Contact", x => x.Contacts);
editor.Describe<Contact>()
      .AddRequiredProperty("Home Address", x => PropertyPointer.For(() => x.HomeAddress))
      .AddProperty("Work Address", x => PropertyPointer.ForNullable(() => x.WorkAddress))
      .AddPolymorphicList(x => x.PhoneNumbers)
      .AddElement("Landline Number", () => new LandlineNumber())
      .AddElement("Mobile Number", () => new MobileNumber());
```

The fluent API provides the following methods:
- `.AddProperty()` describes a property.
- `.AddRequiredProperty()` describes a property that cannot be set to `null`.
- `.AddPolymorphicProperty()` describes a [polymorphic property](polymorphic-properties.md). After calling it you chain `.AddElement()` calls for each specific type the property can hold.
- `.AddRequiredPolymorphicProperty()` describes a polymorphic property that cannot be set to `null`.
- `.AddList()` describes a list.
- `.AddPolymorphicList()` describes a [polymorphic list](polymorphic-lists.md). After calling it you need to chain `.AddElement()` calls for each specific type of element the list can hold.

There are numerous overloads for each of these methods, e.g., allowing you to specify a [custom editor control](custom-editors.md) for a data type or to keep the auto-generated one.

## Loading and saving

Use the `Open()` method to load an XML file into the editor:
```csharp
editor.Open(CommandManager<AddressBook>.Load(path));
```

Use the [Save()](xref:NanoByte.Common.Undo.ICommandManager`1#NanoByte_Common_Undo_ICommandManager_1_Save_System_String_) method on the `CommandManager` property to save the editor's content as an XML file:
```csharp
if (editor.TryCommitPendingChanges())
    editor.CommandManager.Save(path);
```

Input in a control that still has the focus may not have been applied yet. Call `TryCommitPendingChanges()` before saving to make sure the latest input is included. It returns `false` if there is invalid input that cannot be applied.

See [Storage](storage.md) for details. To use JSON or another format instead of XML, see [Serialization formats](serialization-formats.md).

## Samples

Take a look at the sample projects for a more complete setup, including custom node editors and undo/redo functionality. Both use the same data model from [Sample](https://github.com/nano-byte/structure-editor/tree/master/src/Sample):
- [Sample.WinForms](https://github.com/nano-byte/structure-editor/tree/master/src/Sample.WinForms)
- [Sample.EtoForms](https://github.com/nano-byte/structure-editor/tree/master/src/Sample.EtoForms)
