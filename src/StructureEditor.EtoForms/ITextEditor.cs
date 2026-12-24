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
    /// Sets a new text to be edited.
    /// </summary>
    /// <param name="text">The text to set.</param>
    /// <param name="serializer">The serializer that produced the text. Determines the highlighting scheme and is used to locate errors.</param>
    void SetContent(string text, IStructureSerializer serializer);

    /// <summary>
    /// Indicates whether the text has been changed by the user without being successfully passed to <see cref="ContentChanged"/> yet, e.g., because it is still pending or invalid.
    /// </summary>
    bool HasUnappliedChanges { get; }

    /// <summary>
    /// Discards any <see cref="HasUnappliedChanges">unapplied changes</see> and restores the text that was last applied.
    /// </summary>
    void RevertChanges();

    /// <summary>
    /// Gives the text input area the input focus.
    /// </summary>
    void Focus();
}
