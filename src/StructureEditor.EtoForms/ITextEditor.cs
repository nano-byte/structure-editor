// Copyright Bastian Eicher
// Licensed under the MIT License

using System;
using Eto.Forms;

namespace NanoByte.StructureEditor.EtoForms;

/// <summary>
/// A control for editing the serialized text representation of a node in the structure.
/// </summary>
/// <remarks>Implement this to plug in a more capable text editor (e.g., with syntax highlighting) via <see cref="TextEditorFactory"/>.</remarks>
public interface ITextEditor : IPendingChanges
{
    /// <summary>
    /// The control to display.
    /// </summary>
    Control Control { get; }

    /// <summary>
    /// Raised when changes have accumulated after a short period of no input.
    /// </summary>
    /// <remarks>Handlers should throw an exception if the text is invalid. It is then displayed as an error.</remarks>
    event Action<string>? ContentChanged;

    /// <summary>
    /// Sets a new text to be edited. Clears the undo stack.
    /// </summary>
    /// <param name="text">The text to set.</param>
    /// <param name="serializer">The serializer that produced the text. Determines the highlighting scheme and is used to locate errors.</param>
    void SetContent(string text, IStructureSerializer serializer);

    /// <summary>
    /// Indicates whether the text has been changed by the user without being successfully passed to <see cref="ContentChanged"/> yet, e.g., because it is still pending or invalid.
    /// </summary>
    bool HasUnappliedChanges { get; }

    /// <summary>
    /// Clears the undo stack of the text editor. Called after changes have been applied, since they can then be undone via the <see cref="IStructureEditor{T}"/> instead.
    /// </summary>
    void ClearUndoStack();

    /// <summary>
    /// Indicates whether <see cref="Undo"/> is currently available.
    /// </summary>
    bool EnableUndo { get; }

    /// <summary>
    /// Indicates whether <see cref="Redo"/> is currently available.
    /// </summary>
    bool EnableRedo { get; }

    /// <summary>
    /// Undoes the last change made to the text.
    /// </summary>
    void Undo();

    /// <summary>
    /// Redoes the last change to the text that was undone.
    /// </summary>
    void Redo();

    /// <summary>
    /// Gives the text input area the input focus.
    /// </summary>
    void Focus();
}
