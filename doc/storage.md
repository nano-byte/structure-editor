# Storage

Structure Editor accesses your data through an <xref:NanoByte.Common.Undo.ICommandManager`1>. It holds the root object, loads and saves files, and tracks changes for [undo and redo](undo-redo.md).

## Opening data

`StructureEditor<T>.CommandManager` is created automatically, wrapping a new instance of `T`. Call `Open()` to replace it:

```csharp
editor.Open(CommandManager<AddressBook>.Load(path));      // load from an XML file
editor.Open(CommandManager.For(SampleData.AddressBook));  // wrap an in-memory object
```

`CommandManager.Target` is the live root object. The editor does not notice changes you make to it directly. Run them as commands via `CommandManager.Execute()` instead, so that the tree is updated and the changes can be undone.

## Saving

Call `TryCommitPendingChanges()` before reading or saving `CommandManager.Target`. Input in a control that still has the focus may not have been applied yet. The method returns `false` if there is invalid input that cannot be applied.

```csharp
if (editor.TryCommitPendingChanges())
    editor.CommandManager.Save(path);
```

`Save()` also sets `CommandManager.Path` and clears the undo history. `Path` is `null` for data that has not been loaded from or saved to a file yet. You can use this to choose between "Save" and "Save As" in a class derived from `StructureEditor<T>`:

```csharp
public bool Save()
{
    if (!TryCommitPendingChanges())
    {
        Msg.Inform(this, "Some input is invalid. Please correct it before saving.", MsgSeverity.Warn);
        return false;
    }

    if (string.IsNullOrEmpty(CommandManager.Path)) return SaveAs();
    CommandManager.Save(CommandManager.Path);
    return true;
}
```

`SaveAs()` is your own method that asks the user for a path. See the [sample projects](getting-started.md#samples) for a complete implementation.

## Detecting unsaved changes

Since saving clears the undo history, `CommandManager.UndoEnabled` also tells you whether there are unsaved changes. Call `TryCommitPendingChanges()` first to apply pending input and detect invalid input.

For example, ask for confirmation before closing the window or opening another file:

```csharp
public bool Closing()
{
    if (TryCommitPendingChanges() && !CommandManager.UndoEnabled) return true;

    return Msg.YesNoCancel(this, "Save changes?", MsgSeverity.Warn) switch
    {
        DialogResult.Yes => Save(),
        DialogResult.No  => true,
        _                => false
    };
}
```

## Using other formats

`CommandManager<T>` always loads and saves XML. Use <xref:NanoByte.StructureEditor.SerializingCommandManager`1> for other formats, such as JSON:

```csharp
editor.Open(SerializingCommandManager<AddressBook>.Load(path, JsonStructureSerializer.Instance));
```

See [Serialization formats](serialization-formats.md) for details.
