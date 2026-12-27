// Copyright Bastian Eicher
// Licensed under the MIT License

using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using NanoByte.Common.Controls;
using NanoByte.Common.Undo;
using NanoByte.StructureEditor.WinForms.Resources;
using System.ComponentModel;

namespace NanoByte.StructureEditor.WinForms;

/// <summary>
/// An editor for hierarchical structures.
/// </summary>
/// <remarks>Derive and call <see cref="DescribeRoot"/> or <see cref="DescribeRoot{TEditor}"/> as well as <see cref="Describe{TContainer}"/> in the constructor.</remarks>
/// <typeparam name="T">The type of object to edit.</typeparam>
public class StructureEditor<T> : UserControl, IStructureEditor<T>
    where T : class
{
    private readonly StructureEditorPresenter<T> _presenter;

    /// <summary>
    /// Creates a new structure editor.
    /// </summary>
    /// <param name="factory">Callback to create a new instance of <typeparamref name="T"/>.</param>
    public StructureEditor(Func<T> factory)
    {
        _presenter = new(factory);
        _presenter.StructureChanged += RebuildOnNextIdle;

        SuspendLayout();
        SetupControls();
        ResumeLayout(performLayout: false);
    }

    /// <summary>
    /// Creates a new structure editor for a <typeparamref name="T"/> with a parameterless constructor.
    /// </summary>
    public StructureEditor() : this(Activator.CreateInstance<T>) {}

    #region Controls
    private readonly ToolStripDropDownButton _buttonAdd = new()
    {
        Text = "&Add",
        Image = Images.AddButton,
        AutoToolTip = false
    };

    private readonly ToolStripButton _buttonRemove = new()
    {
        Text = "&Remove",
        Image = Images.DeleteButton,
        AutoToolTip = false
    };

    private readonly TreeView _treeView = new()
    {
        Dock = DockStyle.Fill,
        ShowNodeToolTips = true,
        HideSelection = false
    };

    private readonly Panel _editorPanel = new()
    {
        Dock = DockStyle.Fill
    };

    private readonly ValidatingTextEditor _textEditor = new()
    {
        Dock = DockStyle.Fill,
        Enabled = false // Text can only be applied to a selected node
    };

    private void SetupControls()
    {
        _buttonAdd.DropDownOpening += buttonAdd_DropDownOpening;
        _buttonAdd.DropDown.Opening += (_, e) => e.Cancel |= IsBlockedByInvalidText();
        _buttonRemove.Click += (_, _) => Remove();
        _treeView.BeforeSelect += treeView_BeforeSelect;
        _treeView.AfterSelect += treeView_AfterSelect;
        _treeView.NodeMouseClick += treeView_NodeMouseClick;
        _treeView.KeyDown += treeView_KeyDown;
        _textEditor.ContentChanged += TextEditorContentChanged;

        Controls.Add(new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterWidth = 9,
            SplitterDistance = 100,
            TabStop = false,
            Panel1 =
            {
                Controls =
                {
                    new SplitContainer
                    {
                        Dock = DockStyle.Fill,
                        Orientation = Orientation.Vertical,
                        SplitterWidth = 9,
                        SplitterDistance = 80,
                        TabStop = false,
                        Panel1 =
                        {
                            Controls =
                            {
                                _treeView,
                                new ToolStrip
                                {
                                    GripStyle = ToolStripGripStyle.Hidden,
                                    Items = {_buttonAdd, new ToolStripSeparator(), _buttonRemove}
                                }
                            }
                        },
                        Panel2 = {Controls = {_editorPanel}}
                    }
                }
            },
            Panel2 = {Controls = {_textEditor}}
        });
    }
    #endregion

    //--------------------//

    #region Describe
    /// <inheritdoc/>
    public IContainerDescription<TContainer> Describe<TContainer>()
        where TContainer : class
        => _presenter.Describe<TContainer>();

    /// <inheritdoc/>
    public IContainerDescription<T> DescribeRoot<TEditor>(string name)
        where TEditor : INodeEditor<T>, new()
        => _presenter.DescribeRoot<TEditor>(name);

    /// <inheritdoc/>
    public IContainerDescription<T> DescribeRoot(string name)
        => DescribeRoot<PropertyGridNodeEditor<T>>(name);
    #endregion

    #region Target
    /// <summary>
    /// Holds the object being edited and manages undo/redo operations on it.
    /// </summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ICommandManager<T> CommandManager => _presenter.CommandManager;

    /// <summary>
    /// The serializer used for the text representation of the selected node. Defaults to <see cref="XmlStructureSerializer"/>.
    /// </summary>
    /// <remarks>Set automatically by <see cref="Open"/> when passed a <see cref="SerializingCommandManager{T}"/>.</remarks>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IStructureSerializer Serializer
    {
        get => _presenter.Serializer;
        set
        {
            // Apply pending input, which may replace the selected node's target, so rebuild immediately
            CommitAndRebuild();

            _presenter.Serializer = value;
            _textEditor.SetContent(GetSerialized(), value);
        }
    }

    /// <summary>
    /// Opens an object for editing using the specified <see cref="ICommandManager{T}"/>.
    /// </summary>
    /// <param name="commandManager">Holds the object being edited and manages undo/redo operations on it. If this is a <see cref="SerializingCommandManager{T}"/> its <see cref="SerializingCommandManager{T}.Serializer"/> is also applied to <see cref="Serializer"/>.</param>
    public void Open(ICommandManager<T> commandManager)
    {
        if (commandManager == null) throw new ArgumentNullException(nameof(commandManager));

        // Cancel any rebuild that was scheduled against the previous CommandManager
        Application.Idle -= RebuildOnce;
        _rebuildScheduled = false;

        _presenter.Open(commandManager);

        _selectionCleared = false;
        RebuildTree();
        _textEditor.SetContent(GetSerialized(), Serializer);
    }

    private bool _rebuildScheduled;
    private bool _selectionCleared;

    private void RebuildOnNextIdle()
    {
        if (_rebuildScheduled) return;
        _rebuildScheduled = true;
        Application.Idle += RebuildOnce;
    }

    private void RebuildOnce(object? sender, EventArgs e)
    {
        Application.Idle -= RebuildOnce;
        _rebuildScheduled = false;
        RebuildTree();
    }
    #endregion

    #region Dispose
    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        try
        {
            if (disposing)
            {
                _presenter.StructureChanged -= RebuildOnNextIdle;
                _presenter.Close();
                Application.Idle -= RebuildOnce;
            }
        }
        finally
        {
            base.Dispose(disposing);
        }
    }
    #endregion

    #region Build nodes
    /// <summary>
    /// Rebuilds the <see cref="_treeView"/> node while attempting to retain the current selection and expansion state.
    /// </summary>
    private void RebuildTree()
    {
        var expandedTargets = GetExpandedTargets(_treeView.Nodes);
        var reexpandNodes = new List<TreeNode>();
        var nodesByTarget = new Dictionary<object, TreeNode>(StructureEditorPresenter<T>.TargetComparer);
        TreeNode? reselectNode = null;

        TreeNode[] GetTreeNodes(IEnumerable<Node> nodes)
            => nodes.Select(TreeNode (node) =>
            {
                var treeNode = new StructureTreeNode(node, GetTreeNodes(_presenter.GetNodes(node.Target)));
                if (!_selectionCleared && _presenter.ShouldSelect(node)) reselectNode = treeNode;
                if (node.Target != null)
                {
                    if (expandedTargets.Contains(node.Target)) reexpandNodes.Add(treeNode);
                    nodesByTarget[node.Target] = treeNode;
                }
                return treeNode;
            }).ToArray();

        var rootNodes = GetTreeNodes(_presenter.GetRootNodes());

        // The selected node may no longer exist, e.g., after an undo
        if (!_selectionCleared && reselectNode == null && _presenter.GetFallbackTarget() is {} fallbackTarget)
            nodesByTarget.TryGetValue(fallbackTarget, out reselectNode);

        _treeView.BeginUpdate();
        _treeView.Nodes.Clear();
        _treeView.Nodes.AddRange(rootNodes);
        foreach (var treeNode in reexpandNodes) treeNode.Expand();
        // ReSharper disable once ConstantNullCoalescingCondition
        _treeView.SelectedNode = reselectNode ?? (_selectionCleared ? null : _treeView.Nodes.Cast<TreeNode>().FirstOrDefault());
        _treeView.SelectedNode?.Expand();
        _treeView.EndUpdate();
    }

    /// <summary>
    /// Collects the <see cref="Node.Target"/>s of all currently expanded tree nodes.
    /// </summary>
    private static HashSet<object> GetExpandedTargets(TreeNodeCollection nodes)
    {
        var targets = new HashSet<object>(StructureEditorPresenter<T>.TargetComparer);

        void Collect(TreeNodeCollection collection)
        {
            foreach (TreeNode treeNode in collection)
            {
                if (treeNode.IsExpanded && treeNode is StructureTreeNode {Node.Target: {} target}) targets.Add(target);
                Collect(treeNode.Nodes);
            }
        }

        Collect(nodes);
        return targets;
    }
    #endregion

    #region Undo
    /// <summary>
    /// Undoes the last action.
    /// </summary>
    public void Undo()
    {
        if (_textEditor.EnableUndo)
        { // The text editor's undo stack only holds input that has not been applied yet
            _textEditor.Undo();
            return;
        }

        TryCommitPendingChanges();
        if (CommandManager.UndoEnabled) CommandManager.Undo();
    }

    /// <summary>
    /// Redoes the last action.
    /// </summary>
    public void Redo()
    {
        if (_textEditor.EnableRedo)
        {
            _textEditor.Redo();
            return;
        }

        TryCommitPendingChanges();
        if (CommandManager.RedoEnabled) CommandManager.Redo();
    }

    /// <summary>
    /// Applies any user input in the node editor or text editor that has not been applied yet (e.g., because the control still has focus).
    /// </summary>
    /// <remarks>Call this before reading or saving the <see cref="CommandManager"/>'s target.</remarks>
    /// <returns><c>true</c> if all input was applied; <c>false</c> if one of the controls contains invalid input that cannot be applied.</returns>
    public bool TryCommitPendingChanges()
    {
        if (_editorPanel.ContainsFocus)
        { // Controls (e.g., text boxes bound via validation or the PropertyGrid) apply their input when they lose focus, so move the focus away temporarily
            Control? focused = _editorControl ?? _editorPanel;
            while (focused is ContainerControl {ActiveControl: {} next}) focused = next;
            if (_treeView.Focus())
            { // Return the focus, falling back to the parent if the control is no longer focusable (e.g., a PropertyGrid's hidden edit box)
                while (focused != null && focused != _editorPanel && !focused.Focus()) focused = focused.Parent;
            }
        }
        else if (IsEditorActive())
            Validate();

        _textEditor.CommitPendingChanges();
        return !_textEditor.HasUnappliedChanges && _editorControl is not IInputValidation {HasInvalidInput: true};
    }

    /// <summary>
    /// Determines whether a control in the node editor is the window's active control, i.e., has the focus or will receive it once the window is activated.
    /// </summary>
    private bool IsEditorActive()
    {
        Control? active = FindForm();
        while (active is ContainerControl {ActiveControl: {} next}) active = next;
        return active != null && _editorPanel.Contains(active);
    }
    #endregion

    //--------------------//

    #region Add/remove
    /// <summary>
    /// Applies pending input and ensures the tree and selection reflect the result, so that the selected node is not stale.
    /// </summary>
    /// <remarks>Toolbar and menu items do not take the focus, so clicking them does not apply pending input by itself.</remarks>
    private void CommitAndRebuild()
    {
        TryCommitPendingChanges();
        if (_rebuildScheduled) RebuildOnce(null, EventArgs.Empty);
    }

    /// <summary>
    /// Returns the focus to the text editor if it contains invalid text, which would be discarded by modifying the structure.
    /// </summary>
    /// <returns><c>true</c> if there is invalid text and the structure must not be modified.</returns>
    private bool IsBlockedByInvalidText()
    {
        if (!_textEditor.HasUnappliedChanges) return false;
        _textEditor.TextEditor.Focus();
        return true;
    }

    private void buttonAdd_DropDownOpening(object? sender, EventArgs e)
    {
        // Pending input may change the selected node's target (e.g., its type), which determines the candidates
        CommitAndRebuild();
        BuildAddDropDownMenu();
    }

    private void BuildAddDropDownMenu()
    {
        ToolStripItem MenuItem(NodeCandidate? candidate)
            => candidate == null
                ? new ToolStripSeparator()
                : new ToolStripMenuItem(candidate.NodeType, null, (_, _) => _presenter.Add(candidate)) {ToolTipText = candidate.Description};

        var menu = _presenter.GetCandidates().Select(MenuItem).ToArray();

        _buttonAdd.DropDownItems.Clear();
        _buttonAdd.DropDownItems.AddRange(menu);

        _buttonAdd.Enabled = menu.Length != 0;
    }

    /// <summary>
    /// Removes the currently selected entry.
    /// </summary>
    /// <remarks>Does nothing except focus the text editor while it contains invalid text, since removing the entry would discard the text.</remarks>
    public void Remove()
    {
        CommitAndRebuild();
        if (IsBlockedByInvalidText()) return;

        if (SelectedNode == null || _treeView.SelectedNode == _treeView.Nodes[0]) return;

        var removeCommand = _presenter.GetRemoveCommand();
        if (removeCommand == null) return;

        _treeView.SelectedNode = _treeView.SelectedNode?.Parent; // Select parent before deleting
        CommandManager.Execute(removeCommand);
    }
    #endregion

    #region Selection
    /// <summary>
    /// The target object of the currently selected node; <c>null</c> if nothing is selected.
    /// </summary>
    /// <exception cref="InvalidOperationException">The selected target cannot be changed while the text editor contains invalid input..</exception>
    /// <exception cref="ArgumentException">The target is not part of the structure.</exception>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? SelectedTarget
    {
        get => SelectedNode?.Node.Target;
        set
        {
            if (value == null) TryCommitPendingChanges();
            else value = _presenter.TrackTarget(value, () => TryCommitPendingChanges());
            if (_textEditor.HasUnappliedChanges)
                throw new InvalidOperationException("The selected target cannot be changed while the text editor contains invalid input.");

            if (_rebuildScheduled) RebuildOnce(null, EventArgs.Empty);

            var node = value == null ? null : FindTreeNode(value);
            if (value != null && node == null)
                throw new ArgumentException("The target is not part of the structure.", nameof(value));

            _selectionCleared = node == null;
            if (node != null)
                for (TreeNode? ancestor = node; ancestor != null; ancestor = ancestor.Parent)
                    ancestor.Expand();

            SetSelectedNode(node);
        }
    }

    /// <summary>
    /// Raised when the selected node in the tree changes.
    /// </summary>
    public event Action? SelectionChanged;

    private StructureTreeNode? SelectedNode => _treeView.SelectedNode as StructureTreeNode;

    private bool _suppressSelectionEvents;

    private StructureTreeNode? FindTreeNode(object target)
    {
        StructureTreeNode? Search(TreeNodeCollection nodes)
        {
            foreach (TreeNode node in nodes)
            {
                if (node is StructureTreeNode structureNode && ReferenceEquals(structureNode.Node.Target, target)) return structureNode;
                if (Search(node.Nodes) is {} child) return child;
            }
            return null;
        }

        return Search(_treeView.Nodes);
    }

    private void SetSelectedNode(StructureTreeNode? node)
    {
        if (SelectedNode == node) return;

        _suppressSelectionEvents = true;
        try
        {
            _treeView.SelectedNode = node;
        }
        finally
        {
            _suppressSelectionEvents = false;
        }

        UpdateSelection(node);
    }

    private void treeView_BeforeSelect(object? sender, TreeViewCancelEventArgs e)
    {
        // The native control selects the first node when it receives the focus without a selection, which would undo clearing the selection
        if (_selectionCleared && e.Action == TreeViewAction.Unknown) e.Cancel = true;
    }

    private void treeView_AfterSelect(object? sender, TreeViewEventArgs e)
    {
        if (!_suppressSelectionEvents) UpdateSelection(SelectedNode);
    }

    private void UpdateSelection(StructureTreeNode? node)
    {
        if (node != null) _selectionCleared = false;
        _presenter.Select(node?.Node, out bool editorChanged, out bool textChanged);

        BuildAddDropDownMenu();
        _buttonRemove.Enabled = _treeView.Nodes is [var first, ..] && node != first && _presenter.GetRemoveCommand() != null;

        if (editorChanged) UpdateEditorControl();
        else _editorControl?.Refresh();

        if (textChanged) _textEditor.SetContent(GetSerialized(), Serializer);
        _textEditor.Enabled = node != null;

        SelectionChanged?.Invoke();
    }

    private Control? _editorControl;

    private void UpdateEditorControl()
    {
        if (_editorControl != null)
        {
            _editorPanel.Controls.Remove(_editorControl);
            _editorControl.Dispose();
            _editorControl = null;
        }

        if (_presenter.GetEditorControl() is {} editor)
        {
            _editorControl = (Control)editor;
            _editorControl.Dock = DockStyle.Fill;
            _editorPanel.Controls.Add(_editorControl);
        }
    }

    /// <summary>
    /// Returns the serialized representation of the selected <see cref="StructureTreeNode"/>.
    /// </summary>
    protected virtual string GetSerialized()
        => _presenter.GetSerialized();

    private void TextEditorContentChanged(string text)
    {
        if (_presenter.UpdateFromText(text))
            _textEditor.ClearUndoStack();
    }
    #endregion

    #region Context menu
    /// <summary>
    /// Provides the context menu for the target of a node in the tree; <c>null</c> to use targets implementing <see cref="IContextMenu"/>.
    /// </summary>
    /// <remarks>Called each time a menu is about to be shown, so the menu can reflect the target's current state. The editor disposes the menu after it has closed, so return a new instance each time.</remarks>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<object, ContextMenuStrip?>? ContextMenuProvider { get; set; }

    private ContextMenuStrip? GetContextMenu(object target)
        => ContextMenuProvider is {} provider
            ? provider(target)
            : (target as IContextMenu)?.GetContextMenu();

    private void treeView_NodeMouseClick(object? sender, TreeNodeMouseClickEventArgs e)
    {
        if (e.Button != MouseButtons.Right || e.Node is not StructureTreeNode node) return;

        // Move the focus to the tree, like a left-click does, so that the editors apply their input or keep invalid text from being discarded
        if (!_treeView.Focused && !_treeView.Focus()) return;

        // Select the node first, so that context menu actions apply to it
        _selectionCleared = false;
        _treeView.SelectedNode = node;
        ShowContextMenu(e.Location);
    }

    private void treeView_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Apps && e.KeyData != (Keys.Shift | Keys.F10)) return;
        if (SelectedNode is not {} node) return;

        e.Handled = true;
        ShowContextMenu(new(node.Bounds.Left, node.Bounds.Bottom));
    }

    private void ShowContextMenu(System.Drawing.Point location)
    {
        CommitAndRebuild();

        if (SelectedTarget is not {} target || GetContextMenu(target) is not {} menu) return;
        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        menu.Show(_treeView, location);
    }
    #endregion
}
