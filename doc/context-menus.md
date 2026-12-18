# Context menus

Right-clicking a node in the tree selects it and shows a context menu for its target object, if there is one. With WinForms, the <kbd>Menu</kbd> key and <kbd>Shift</kbd>+<kbd>F10</kbd> show the menu for the selected node as well.

Before the menu is shown, any pending input in the node editor and the text editor is applied, so that menu actions work on the current state of the target. While the text editor holds invalid text, the selection does not change and no menu is shown.

## Providing menus

Set the `ContextMenuProvider` property to build the menu for a target. This is useful for actions on your own data types that cannot reference GUI code themselves. Return `null` for targets that have no menu.

# [WinForms](#tab/winforms)

```csharp
editor.ContextMenuProvider = target => target is Contact contact
    ? new ContextMenuStrip {Items = {{"Call", null, (_, _) => Call(contact)}}}
    : null;
```

See <xref:NanoByte.StructureEditor.WinForms.StructureEditor`1.ContextMenuProvider>.

# [Eto.Forms](#tab/etoforms)

```csharp
editor.ContextMenuProvider = target => target is Contact contact
    ? new ContextMenu {Items = {new ButtonMenuItem((_, _) => Call(contact)) {Text = "Call"}}}
    : null;
```

See <xref:NanoByte.StructureEditor.EtoForms.StructureEditor`1.ContextMenuProvider>.

---

Without a provider, targets that implement `IContextMenu` from NanoByte.Common supply their own menu:

|                | WinForms                                         | Eto.Forms                                          |
| -------------- | ------------------------------------------------ | -------------------------------------------------- |
| Interface      | <xref:NanoByte.Common.Controls.IContextMenu>     | <xref:NanoByte.Common.EtoControls.IContextMenu>    |
| Menu type      | `ContextMenuStrip`                               | `ContextMenu`                                      |

## Menu lifetime

The provider (or `IContextMenu.GetContextMenu()`) is called each time a menu is about to be shown, so the menu can reflect the target's current state. The editor disposes each menu after it has closed, so return a new instance every time instead of caching one.
