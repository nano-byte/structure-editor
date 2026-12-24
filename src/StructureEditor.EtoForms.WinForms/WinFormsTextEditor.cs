// Copyright Bastian Eicher
// Licensed under the MIT License

using System;
using Eto.Forms;

namespace NanoByte.StructureEditor.EtoForms;

/// <summary>
/// A text editor with syntax highlighting, folding and error underlining.
/// </summary>
/// <remarks>Wraps <see cref="WinForms.ValidatingTextEditor"/>. Call <see cref="EtoWinFormsPlatformExtensions.ApplyStructureEditor"/> to use this for <see cref="StructureEditor{T}"/>s.</remarks>
internal class WinFormsTextEditor : ITextEditor
{
    private readonly WinForms.ValidatingTextEditor _textEditor = new();

    /// <summary>
    /// Creates a new WinForms text editor.
    /// </summary>
    public WinFormsTextEditor()
    {
        Control = _textEditor.ToEto();
        Control.Size = new(100, 100); // Small preferred size, otherwise the control may grow the containing window
    }

    /// <inheritdoc/>
    public Control Control { get; }

    /// <inheritdoc/>
    public event Action<string>? ContentChanged
    {
        add => _textEditor.ContentChanged += value;
        remove => _textEditor.ContentChanged -= value;
    }

    /// <inheritdoc/>
    public void SetContent(string text, IStructureSerializer serializer) => _textEditor.SetContent(text, serializer);

    /// <inheritdoc/>
    public bool HasUnappliedChanges => _textEditor.HasUnappliedChanges;

    /// <inheritdoc/>
    public void CommitPendingChanges() => _textEditor.CommitPendingChanges();

    /// <inheritdoc/>
    public void ClearUndoStack() => _textEditor.ClearUndoStack();

    /// <inheritdoc/>
    public bool EnableUndo => _textEditor.EnableUndo;

    /// <inheritdoc/>
    public bool EnableRedo => _textEditor.EnableRedo;

    /// <inheritdoc/>
    public void Undo() => _textEditor.Undo();

    /// <inheritdoc/>
    public void Redo() => _textEditor.Redo();

    /// <inheritdoc/>
    public void Focus() => _textEditor.TextEditor.Focus();
}
