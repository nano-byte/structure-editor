// Copyright Bastian Eicher
// Licensed under the MIT License

using System;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Windows.Forms;
using ICSharpCode.TextEditor;
using ICSharpCode.TextEditor.Document;
using NanoByte.Common;
using NanoByte.StructureEditor.WinForms.Resources;

namespace NanoByte.StructureEditor.WinForms;

/// <summary>
/// A text editor that automatically validates changes using an external callback after a short period of no input.
/// </summary>
public class ValidatingTextEditor : UserControl
{
    /// <summary>
    /// Raised when changes have accumulated after a short period of no input.
    /// </summary>
    [SuppressMessage("Microsoft.Naming", "CA1710:IdentifiersShouldHaveCorrectSuffix", Justification = "Cannot rename System.Action<T>")]
    [Description("Raised when changes have accumulated after a short period of no input.")]
    public event Action<string>? ContentChanged;

    private readonly StatusStrip _statusStrip = new()
    {
        Location = new Point(0, 128),
        SizingGrip = false,
        ShowItemToolTips = true
    };
    private readonly ToolStripStatusLabel _labelIcon = new() {DisplayStyle = ToolStripItemDisplayStyle.Image};
    private readonly ToolStripStatusLabel _labelStatus = new()
    {
        Spring = true, // Truncate long messages instead of hiding them
        TextAlign = ContentAlignment.MiddleLeft
    };
    private readonly Timer _timer = new() {Interval = 250};

    /// <summary>
    /// The text editor control used internally.
    /// </summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public TextEditorControl TextEditor { get; private set; } = new();

    private IStructureSerializer? _serializer;

    /// <summary>Indicates that the current text was found to be invalid and could therefore not be applied.</summary>
    private bool HasError { get; set; }

    /// <summary>The location of the error currently displayed in <see cref="_labelStatus"/>, if any.</summary>
    private (int line, int column)? _errorLocation;

    /// <summary>
    /// Indicates whether the text has been changed by the user without being successfully passed to <see cref="ContentChanged"/> yet, e.g., because it is still pending or invalid.
    /// </summary>
    [Browsable(false)]
    public bool HasUnappliedChanges => _timer.Enabled || HasError;

    public ValidatingTextEditor()
    {
        SuspendLayout();
        SetupControls();
        ResumeLayout(performLayout: false);
    }

    private void SetupControls()
    {
        _timer.Tick += timer_Tick;
        _labelStatus.Click += delegate
        {
            if (_errorLocation is (var line, var column)) NavigateTo(line, column);
        };

        _statusStrip.Items.AddRange([_labelIcon, _labelStatus]);
        Controls.Add(_statusStrip);
    }

    protected override void Dispose(bool disposing)
    {
        try
        {
            if (disposing)
            {
                _timer.Dispose();
                TextEditor.Dispose();
            }
        }
        finally
        {
            base.Dispose(disposing);
        }
    }

    #region Set content
    /// <summary>
    /// Sets a new text to be edited.
    /// </summary>
    /// <param name="text">The text to set.</param>
    /// <param name="serializer">The serializer that produced the text. Determines the highlighting scheme and is used to locate errors.</param>
    public void SetContent(string text, IStructureSerializer serializer)
    {
        // Discard any validation pending against the previous content
        _timer.Stop();

        _serializer = serializer;
        string format = serializer.FormatName;

        var textEditor = new TextEditorControlEx
        {
            Location = new Point(0, 0),
            Size = Size - new Size(0, _statusStrip.Height),
            Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top | AnchorStyles.Bottom,
            TabIndex = 0,
            ShowVRuler = false,
            ContextMenuEnabled = true,
            Document = { TextContent = text },
            SyntaxHighlighting = format,
            FoldingStrategy = format
        };
        if (format == "JSON" && textEditor.Document.TextEditorProperties.EnableFolding)
        { // TextEditorControlEx only provides built-in folding for XML and C#
            textEditor.Document.FoldingManager.FoldingStrategy = new JsonFoldingStrategy();
            textEditor.Document.FoldingManager.UpdateFoldings(null!, null!);
        }
        textEditor.TextChanged += TextEditor_TextChanged;
        textEditor.Validating += TextEditor_Validating;

        Controls.Add(textEditor);
        Controls.Remove(TextEditor);
        TextEditor.Dispose();
        TextEditor = textEditor;

        HasError = false;
        SetStatus(Images.Info, "OK");
    }
    #endregion

    //--------------------//

    #region Event handlers
    private void TextEditor_TextChanged(object? sender, EventArgs e)
    {
        TextEditor.Document.MarkerStrategy.RemoveAll(_ => true);

        if (_timer.Enabled) _timer.Stop();
        else SetStatus(null, "Changed...");
        _timer.Start();
    }

    [SuppressMessage("Microsoft.Design", "CA1031:DoNotCatchGeneralExceptionTypes", Justification = "Invalid user input may cause arbitrary exceptions.")]
    private void TextEditor_Validating(object? sender, CancelEventArgs e)
    {
        if (_timer.Enabled)
        { // Ensure pending validation is not lost
            try
            {
                ValidateContent();
            }
            catch (Exception ex)
            {
                HandleError(ex);
                e.Cancel = true;
            }
        }
        else if (HasError)
        { // Keep the invalid text from being discarded, e.g., by selecting a different node
            e.Cancel = true;
        }
    }

    [SuppressMessage("Microsoft.Design", "CA1031:DoNotCatchGeneralExceptionTypes", Justification = "Invalid user input may cause arbitrary exceptions.")]
    private void timer_Tick(object? sender, EventArgs e)
    {
        try
        {
            ValidateContent();
        }
        catch (Exception ex)
        {
            HandleError(ex);
        }
    }
    #endregion

    #region Validation
    /// <summary>
    /// Validates any changes immediately instead of waiting for a period of no input.
    /// </summary>
    [SuppressMessage("Microsoft.Design", "CA1031:DoNotCatchGeneralExceptionTypes", Justification = "Invalid user input may cause arbitrary exceptions.")]
    public void CommitPendingChanges()
    {
        if (!_timer.Enabled) return;

        try
        {
            ValidateContent();
        }
        catch (Exception ex)
        {
            HandleError(ex);
        }
    }

    private void ValidateContent()
    {
        _timer.Stop();
        if (ContentChanged == null) return;

        string? warning = null;

        void HandleLogEntry(LogSeverity severity, string? message, Exception? exception)
        {
            if (severity >= LogSeverity.Warn)
                warning = message ?? exception?.GetMessageWithInner();
        }

        // Reset before raising the event, since handlers may react to the text being applied (e.g., by selecting a different node). Set again if the text turns out to be invalid.
        HasError = false;

        Log.Handler += HandleLogEntry;
        try
        {
            ContentChanged(TextEditor.Text);
        }
        finally
        {
            Log.Handler -= HandleLogEntry;
        }

        if (warning == null) SetStatus(Images.Info, "OK");
        else SetStatus(Images.Error, warning);
    }

    private void HandleError(Exception ex)
    {
        HasError = true;

        if (_serializer != null && _serializer.TryGetErrorLocation(ex, out int line, out int column, out string message))
        {
            int offset = GetOffset(line, column);
            int length = Math.Min(10, Math.Max(1, TextEditor.Document.TextLength - offset));
            TextEditor.Document.MarkerStrategy.AddMarker(
                new TextMarker(offset, length, TextMarkerType.WaveLine) {ToolTip = message});
            TextEditor.Refresh();

            SetStatus(Images.Error, $"Line {line}, column {column}: {message}", errorLocation: (line, column));
        }
        else
            SetStatus(Images.Error, ex.GetMessageWithInner());
    }

    private void SetStatus(Image? image, string message, (int line, int column)? errorLocation = null)
    {
        _errorLocation = errorLocation;

        // Only show the first line, to keep the height of the status line constant
        int lineBreak = message.IndexOfAny(['\r', '\n']);
        _labelIcon.Image = image;
        _labelStatus.Text = lineBreak == -1 ? message : message.Substring(0, lineBreak);
        _labelStatus.ToolTipText = errorLocation == null ? message : message + Environment.NewLine + "(Click to go to error)";
        _labelStatus.IsLink = errorLocation != null;
    }
    #endregion

    #region Navigation
    private void NavigateTo(int line, int column)
    {
        var textArea = TextEditor.ActiveTextAreaControl;
        textArea.Caret.Position = TextEditor.Document.OffsetToPosition(GetOffset(line, column));
        textArea.ScrollToCaret();
        textArea.TextArea.Focus();
    }

    /// <summary>
    /// Converts a 1-based line and column number to a 0-based character offset, clamped to the bounds of the line and text.
    /// </summary>
    private int GetOffset(int line, int column)
    {
        int lineIndex = Math.Max(0, Math.Min(line - 1, TextEditor.Document.TotalNumberOfLines - 1));
        var segment = TextEditor.Document.GetLineSegment(lineIndex);
        return segment.Offset + Math.Max(0, Math.Min(column - 1, segment.Length));
    }
    #endregion

    #region Undo control
    /// <summary>
    /// Clears the undo stack of the underlying text editor control.
    /// </summary>
    public void ClearUndoStack() => TextEditor.Document.UndoStack.ClearAll();

    /// <summary>
    /// Indicates whether <see cref="Undo"/> is currently available.
    /// </summary>
    public bool EnableUndo => TextEditor.EnableUndo;

    /// <summary>
    /// Indicates whether <see cref="Redo"/> is currently available.
    /// </summary>
    public bool EnableRedo => TextEditor.EnableRedo;

    /// <summary>
    /// Executes the undo method of the underlying text editor control.
    /// </summary>
    public void Undo() => TextEditor.Undo();

    /// <summary>
    /// Executes the redo method of the underlying text editor control.
    /// </summary>
    public void Redo() => TextEditor.Redo();
    #endregion
}