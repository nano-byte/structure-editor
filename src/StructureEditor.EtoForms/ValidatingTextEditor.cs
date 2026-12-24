// Copyright Bastian Eicher
// Licensed under the MIT License

using System;
using System.Diagnostics.CodeAnalysis;
using Eto.Drawing;
using Eto.Forms;
using NanoByte.Common;

namespace NanoByte.StructureEditor.EtoForms;

/// <summary>
/// A plain monospaced text editor without syntax highlighting. Works on all platforms.
/// </summary>
public class ValidatingTextEditor : Panel, ITextEditor
{
    /// <inheritdoc/>
    [SuppressMessage("Microsoft.Naming", "CA1710:IdentifiersShouldHaveCorrectSuffix", Justification = "Cannot rename System.Action<T>")]
    public event Action<string>? ContentChanged;

    private readonly TextArea _textArea = new()
    {
        Wrap = false,
        AcceptsTab = true,
        // Small preferred size, otherwise long content may grow the containing window
        Size = new(100, 100)
    };
    private readonly Label _labelStatus = new() {Wrap = WrapMode.None};
    private readonly Color _defaultTextColor;
    private readonly UITimer _timer = new() {Interval = 0.25};

    private IStructureSerializer? _serializer;

    /// <summary>The text after the last change that was handled.</summary>
    private string _text = "";

    /// <summary>Suppresses reacting to changes in the <see cref="_textArea"/> while the text is set programmatically.</summary>
    private bool _settingText;

    /// <summary>The text that was last set via <see cref="SetContent"/> or successfully passed to <see cref="ContentChanged"/>.</summary>
    private string _appliedText = "";

    /// <summary>The location of the error currently displayed in <see cref="_labelStatus"/>, if any.</summary>
    private (int line, int column)? _errorLocation;

    /// <summary>
    /// Creates a new validating text editor.
    /// </summary>
    public ValidatingTextEditor()
    {
        _textArea.Font = Fonts.Monospace(SystemFonts.Default().Size);
        if (_textArea.SpellCheckIsSupported) _textArea.SpellCheck = false;
        _textArea.TextChanged += delegate { OnTextChanged(); };
        _textArea.LostFocus += delegate { CommitPendingChanges(); };

        _defaultTextColor = _labelStatus.TextColor;
        _labelStatus.MouseDown += delegate
        {
            if (_errorLocation is (var line, var column)) NavigateTo(line, column);
        };
        _timer.Elapsed += delegate { CommitPendingChanges(); };

        Content = new TableLayout
        {
            Spacing = new(0, 4),
            Rows =
            {
                new TableRow(_textArea) {ScaleHeight = true},
                new TableRow(_labelStatus)
            }
        };
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }

    /// <inheritdoc/>
    Control ITextEditor.Control => this;

    /// <inheritdoc/>
    void ITextEditor.Focus() => _textArea.Focus();

    #region Set content
    /// <inheritdoc/>
    public void SetContent(string text, IStructureSerializer serializer)
    {
        // Discard any validation pending against the previous content
        _timer.Stop();

        _serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
        SetText(text ?? "");

        _appliedText = _text;
        SetStatus("OK");
    }

    private void SetText(string text)
    {
        _settingText = true;
        try
        {
            _textArea.Text = text;
        }
        finally
        {
            _settingText = false;
        }
        _text = _textArea.Text ?? ""; // The control may normalize the text
    }
    #endregion

    #region Validation
    private void OnTextChanged()
    {
        if (_settingText) return;

        string text = _textArea.Text ?? "";
        if (text == _text) return;

        _text = text;

        if (_timer.Started) _timer.Stop();
        else SetStatus("Changed...");
        _timer.Start();
    }

    /// <inheritdoc/>
    public bool HasUnappliedChanges => _text != _appliedText;

    /// <inheritdoc/>
    public void RevertChanges()
    {
        if (_serializer != null) SetContent(_appliedText, _serializer);
    }

    /// <summary>
    /// Validates any changes immediately instead of waiting for a period of no input.
    /// </summary>
    [SuppressMessage("Microsoft.Design", "CA1031:DoNotCatchGeneralExceptionTypes", Justification = "Invalid user input may cause arbitrary exceptions.")]
    public void CommitPendingChanges()
    {
        if (!_timer.Started) return;
        _timer.Stop();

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
        if (ContentChanged == null) return;

        string? warning = null;

        void HandleLogEntry(LogSeverity severity, string? message, Exception? exception)
        {
            if (severity >= LogSeverity.Warn)
                warning = message ?? exception?.GetMessageWithInner();
        }

        string text = _text;
        string previousText = _appliedText;

        // Set before raising the event, since handlers may react to the text being applied (e.g., by selecting a different node)
        _appliedText = text;

        Log.Handler += HandleLogEntry;
        try
        {
            ContentChanged(text);
        }
        catch
        {
            // Unless a handler has already replaced the content
            if (ReferenceEquals(_appliedText, text)) _appliedText = previousText;
            throw;
        }
        finally
        {
            Log.Handler -= HandleLogEntry;
        }

        if (warning == null) SetStatus("OK");
        else SetStatus(warning, isError: true);
    }

    private void HandleError(Exception ex)
    {
        if (_serializer != null && _serializer.TryGetErrorLocation(ex, out int line, out int column, out string message))
            SetStatus($"Line {line}, column {column}: {message}", isError: true, errorLocation: (line, column));
        else
            SetStatus(ex.GetMessageWithInner(), isError: true);
    }

    private void SetStatus(string message, bool isError = false, (int line, int column)? errorLocation = null)
    {
        _errorLocation = errorLocation;

        // Only show the first line, to keep the height of the status line constant
        int lineBreak = message.IndexOfAny(['\r', '\n']);
        _labelStatus.Text = lineBreak == -1 ? message : message.Substring(0, lineBreak);
        _labelStatus.ToolTip = errorLocation == null ? message : message + Environment.NewLine + "(Click to go to error)";
        _labelStatus.TextColor = isError ? Colors.Red : _defaultTextColor;
        _labelStatus.Cursor = errorLocation == null ? Cursors.Default : Cursors.Pointer;
    }
    #endregion

    #region Navigation
    private void NavigateTo(int line, int column)
    {
        _textArea.CaretIndex = GetOffset(_text, line, column);
        _textArea.Focus();
    }

    /// <summary>
    /// Converts a 1-based line and column number to a 0-based character offset, clamped to the bounds of the line and text.
    /// </summary>
    private static int GetOffset(string text, int line, int column)
    {
        int lineStart = 0;
        for (int i = 1; i < line; i++)
        {
            int lineBreak = text.IndexOf('\n', lineStart);
            if (lineBreak == -1) break;
            lineStart = lineBreak + 1;
        }

        int lineEnd = text.IndexOf('\n', lineStart);
        if (lineEnd == -1) lineEnd = text.Length;
        else if (lineEnd > lineStart && text[lineEnd - 1] == '\r') lineEnd--;

        return Math.Min(lineStart + Math.Max(0, column - 1), lineEnd);
    }
    #endregion
}
