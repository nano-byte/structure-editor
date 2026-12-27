// Copyright Bastian Eicher
// Licensed under the MIT License

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Windows.Forms;
using NanoByte.Common;
using NanoByte.Common.Controls;
using NanoByte.Common.Net;
using NanoByte.Common.Undo;
using ICommandExecutor = NanoByte.Common.Undo.ICommandExecutor;

namespace NanoByte.StructureEditor.WinForms;

/// <summary>
/// Common base class for controls that edit a node in the structure.
/// </summary>
/// <typeparam name="T">The type of element to edit.</typeparam>
public abstract class NodeEditorBase<T> : UserControl, INodeEditor<T>, IInputValidation
    where T : class
{
    /// <inheritdoc/>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public virtual T? Target
    {
        get;
        set
        {
            field = value;
            TargetChanged?.Invoke();
            Refresh();
        }
    }

    /// <summary>
    /// Is raised when <see cref="Target"/> has been changed.
    /// </summary>
    [SuppressMessage("Microsoft.Naming", "CA1710:IdentifiersShouldHaveCorrectSuffix", Justification = "Is not really an event but rather a hook.")]
    protected event Action? TargetChanged;

    /// <inheritdoc/>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public virtual ICommandExecutor? CommandExecutor
    {
        get;
        set
        {
            field = value;
            CommandExecutorChanged?.Invoke();
        }
    }

    /// <summary>
    /// Is raised when <see cref="CommandExecutor"/> has been changed.
    /// </summary>
    [SuppressMessage("Microsoft.Naming", "CA1710:IdentifiersShouldHaveCorrectSuffix", Justification = "Is not really an event but rather a hook.")]
    protected event Action? CommandExecutorChanged;

    protected NodeEditorBase()
    {
        // ReSharper disable once VirtualMemberCallInConstructor
        AutoScroll = true;
    }

    /// <summary>
    /// Is raised when <see cref="Refresh"/> is called.
    /// </summary>
    [SuppressMessage("Microsoft.Naming", "CA1710:IdentifiersShouldHaveCorrectSuffix", Justification = "Is not really an event but rather a hook.")]
    protected event Action? OnRefresh;

    public override void Refresh()
    {
        OnRefresh?.Invoke();
        base.Refresh();
    }

    private readonly List<IInputValidation> _inputValidations = [];

    /// <inheritdoc/>
    [Browsable(false)]
    public virtual bool HasInvalidInput => Target != null && _inputValidations.Any(x => x.HasInvalidInput);

    /// <summary>
    /// Sets a new value through the Undo system, if available.
    /// </summary>
    /// <param name="pointer">Read/write access to the value.</param>
    /// <param name="value">The new value.</param>
    protected void SetValue<TValue>(PropertyPointer<TValue> pointer, TValue value)
    {
        if (CommandExecutor == null) pointer.Value = value;
        else CommandExecutor.Execute(SetValueCommand.For(pointer, value));
    }

    /// <summary>
    /// Binds a WinForms control to a property through the live editing and Undo system.
    /// </summary>
    /// <param name="control">The control to hook up (is automatically added to <see cref="Control.Controls"/>).</param>
    /// <param name="pointer">Read/write access to the value the <paramref name="control"/> represents.</param>
    [SuppressMessage("Microsoft.Design", "CA1031:DoNotCatchGeneralExceptionTypes", Justification = "The set-value callback method may throw any kind of exception.")]
    protected void Bind(Control control, PropertyPointer<string?> pointer)
    {
        Controls.Add(control);

        control.Validated += (_, _) =>
        {
            string? text = string.IsNullOrEmpty(control.Text) ? null : control.Text;
            if (text?.ToUnixNewLine() == pointer.Value?.ToUnixNewLine()) return;

            try
            {
                SetValue(pointer, text);
            }
            #region Error handling
            catch (Exception ex)
            {
                Msg.Inform(this, ex.Message, MsgSeverity.Warn);
                control.Text = pointer.Value?.ToNativeNewLine();
            }
            #endregion
        };

        OnRefresh += () =>
        {
            if (control.Text.ToUnixNewLine() != pointer.Value?.ToUnixNewLine()) control.Text = pointer.Value?.ToNativeNewLine();
        };
    }

    /// <summary>
    /// Binds a <see cref="ComboBox"/> to a <see cref="string"/> property through the live editing and Undo system.
    /// </summary>
    /// <param name="control">The control to hook up (is automatically added to <see cref="Control.Controls"/>).</param>
    /// <param name="pointer">Read/write access to the value the <paramref name="control"/> represents.</param>
    protected void Bind(ComboBox control, PropertyPointer<string?> pointer)
    {
        // Setting ComboBox.Text will only work reliably if the value is in the Items list
        OnRefresh += () =>
        {
            if (pointer.Value != null && !control.Items.Contains(pointer.Value))
                control.Items.Add(pointer.Value);
        };

        Bind((Control)control, pointer);
    }

    /// <summary>
    /// Binds a <see cref="UriTextBox"/> to an <see cref="Uri"/> property through the live editing and Undo system.
    /// </summary>
    /// <param name="control">The control to hook up (is automatically added to <see cref="Control.Controls"/>).</param>
    /// <param name="pointer">Read/write access to the value the <paramref name="control"/> represents.</param>
    protected void Bind(UriTextBox control, PropertyPointer<Uri?> pointer)
    {
        Controls.Add(control);

        control.Validated += (_, _) =>
        {
            // Compare text, since classes derived from Uri may not be considered equal to a plain Uri
            if (!control.IsValid || control.Text == (pointer.Value?.ToStringRfc() ?? "")) return;
            SetValue(pointer, control.Uri);
        };

        _inputValidations.Add(new UriValidation(control, pointer));

        OnRefresh += () => control.Uri = pointer.Value;
    }

    /// <summary>
    /// Reports invalid user input in a <see cref="UriTextBox"/> bound to a property.
    /// </summary>
    private sealed class UriValidation(UriTextBox control, PropertyPointer<Uri?> pointer) : IInputValidation
    {
        // The property may already hold a value the control considers invalid, which is not user input
        public bool HasInvalidInput => !control.IsValid && control.Text != (pointer.Value?.ToStringRfc() ?? "");
    }

    /// <summary>
    /// Binds a <see cref="INodeEditor{T}"/> as child editor through the live editing and Undo system.
    /// </summary>
    /// <typeparam name="TControl">The specific <see cref="INodeEditor{T}"/> type.</typeparam>
    /// <typeparam name="TChild">The type the child editor handles.</typeparam>
    /// <param name="control">The control to hook up (is automatically added to <see cref="Control.Controls"/>).</param>
    /// <param name="getTarget">Callback to retrieve the (child) target of the <paramref name="control"/>.</param>
    protected void Bind<TControl, TChild>(TControl control, Func<TChild> getTarget)
        where TControl : Control, INodeEditor<TChild>
        where TChild : class
    {
        Controls.Add(control);

        TargetChanged += () => control.Target = getTarget();
        CommandExecutorChanged += () => control.CommandExecutor = CommandExecutor;
        OnRefresh += control.Refresh;
        if (control is IInputValidation validation) _inputValidations.Add(validation);
    }

    /// <summary>
    /// Binds a <see cref="CheckBox"/> to a <see cref="bool"/> property through the live editing and Undo system.
    /// </summary>
    /// <param name="control">The control to hook up (is automatically added to <see cref="Control.Controls"/>).</param>
    /// <param name="pointer">Read/write access to the value the <paramref name="control"/> represents.</param>
    protected void Bind(CheckBox control, PropertyPointer<bool> pointer)
    {
        Controls.Add(control);

        control.CheckedChanged += (_, _) =>
        {
            if (control.Checked == pointer.Value) return;
            SetValue(pointer, control.Checked);
        };

        OnRefresh += () => control.Checked = pointer.Value;
    }
}
