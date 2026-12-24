// Copyright Bastian Eicher
// Licensed under the MIT License

using System;
using System.Collections.Generic;

namespace NanoByte.StructureEditor.EtoForms;

/// <summary>
/// Tracks changes made to a text, so that they can be undone step by step.
/// </summary>
/// <remarks>Used because Eto.Forms does not provide access to the undo functionality of native text controls.</remarks>
internal sealed class TextUndoStack
{
    private readonly Stack<(int offset, string removed, string inserted)> _undo = new(), _redo = new();

    public bool CanUndo => _undo.Count != 0;
    public bool CanRedo => _redo.Count != 0;

    public void Clear()
    {
        _undo.Clear();
        _redo.Clear();
    }

    /// <summary>
    /// Records a change made by the user.
    /// </summary>
    public void Record(string before, string after)
    {
        // Only store the part that was changed, since the entire text may be large
        int maxLength = Math.Min(before.Length, after.Length);
        int prefix = 0;
        while (prefix < maxLength && before[prefix] == after[prefix]) prefix++;
        int suffix = 0;
        while (suffix < maxLength - prefix && before[before.Length - 1 - suffix] == after[after.Length - 1 - suffix]) suffix++;

        _undo.Push((
            prefix,
            before.Substring(prefix, before.Length - prefix - suffix),
            after.Substring(prefix, after.Length - prefix - suffix)));
        _redo.Clear();
    }

    /// <summary>
    /// Undoes the last change.
    /// </summary>
    /// <param name="text">The current text.</param>
    /// <returns>The new text and the offset the caret should be moved to.</returns>
    public (string text, int caret) Undo(string text)
    {
        var change = _undo.Pop();
        _redo.Push(change);
        return Replace(text, change.offset, change.inserted, change.removed);
    }

    /// <summary>
    /// Redoes the last change that was undone.
    /// </summary>
    /// <param name="text">The current text.</param>
    /// <returns>The new text and the offset the caret should be moved to.</returns>
    public (string text, int caret) Redo(string text)
    {
        var change = _redo.Pop();
        _undo.Push(change);
        return Replace(text, change.offset, change.removed, change.inserted);
    }

    private static (string text, int caret) Replace(string text, int offset, string oldValue, string newValue)
        => (text.Remove(offset, oldValue.Length).Insert(offset, newValue), offset + newValue.Length);
}
