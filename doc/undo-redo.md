# Undo and redo

Structure Editor routes every edit (tree changes, property changes, and raw text edits) through a single <xref:NanoByte.Common.Undo.ICommandManager`1>, available as `StructureEditor<T>.CommandManager`. It records each edit as a reversible command. This keeps all edits on one undo stack, so a single Ctrl+Z reverses whichever happened last.

Opening or saving a file clears the undo history. See [Storage](storage.md) for details.

## Wiring undo/redo into your UI

`StructureEditor<T>` exposes `Undo()` and `Redo()` methods. They delegate to `CommandManager.Undo()` / `Redo()`, reversing the last structural or property change.

# [WinForms](#tab/winforms)

If the embedded text editor has its own undo stack populated (i.e., the user is typing), `Undo()` and `Redo()` undo/redo characters there instead.

Bind them to menu items or hot-keys:

```csharp
new ToolStripMenuItem("&Undo") {ShortcutKeys = Keys.Control | Keys.Z}
    .Click += (_, _) => editor.Undo();
```

# [Eto.Forms](#tab/etoforms)

`Undo()` and `Redo()` first apply any pending input, so that it can be undone as well.

Bind them to menu items or hot-keys:

```csharp
var item = new ButtonMenuItem {Text = "&Undo", Shortcut = Application.Instance.CommonModifier | Keys.Z};
item.Click += (_, _) => editor.Undo();
```

---

## Custom editors and the command system

Inside a `NodeEditorBase<T>` (<xref:NanoByte.StructureEditor.WinForms.NodeEditorBase`1> or <xref:NanoByte.StructureEditor.EtoForms.NodeEditorBase`1>), the `Bind()` helpers route changes through <xref:NanoByte.Common.Undo.ICommandExecutor> (`CommandExecutor`), which is the same instance as Structure Editor's `CommandManager`. You generally do not need to interact with it directly. If you build a control without a matching `Bind()` overload, pass the new value to the `protected` `SetValue()` helper:

```csharp
SetValue(pointer, newValue);
```

It executes a `SetValueCommand` on the `CommandExecutor`. If no executor is attached, it sets the pointer directly. This is equivalent to:

```csharp
if (CommandExecutor == null) pointer.Value = newValue;
else CommandExecutor.Execute(SetValueCommand.For(pointer, newValue));
```

Use this longer form if you need to execute a different kind of command.
