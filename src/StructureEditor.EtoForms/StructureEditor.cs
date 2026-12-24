// Copyright Bastian Eicher
// Licensed under the MIT License

using System;
using System.Collections.Generic;
using System.Linq;
using Eto.Drawing;
using Eto.Forms;
using NanoByte.Common.EtoControls;
using NanoByte.Common.Undo;
using ICommandExecutor = NanoByte.Common.Undo.ICommandExecutor;

namespace NanoByte.StructureEditor.EtoForms;

/// <summary>
/// An editor for hierarchical structures.
/// </summary>
/// <remarks>Derive and call <see cref="DescribeRoot"/> or <see cref="DescribeRoot{TEditor}"/> as well as <see cref="Describe{TContainer}"/> in the constructor.</remarks>
/// <typeparam name="T">The type of object to edit.</typeparam>
public class StructureEditor<T> : Panel, IStructureEditor<T>, IPendingChanges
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
        _presenter.StructureChanged += RebuildLater;

        var platform = Eto.Platform.Instance;
        _textEditor = platform.Supports<ITextEditor>()
            ? platform.Create<ITextEditor>()
            : new ValidatingTextEditor();
        _textEditor.Control.Enabled = false; // Text can only be applied to a selected node
        SetupControls();
    }

    /// <summary>
    /// Creates a new structure editor for a <typeparamref name="T"/> with a parameterless constructor.
    /// </summary>
    public StructureEditor() : this(Activator.CreateInstance<T>) {}

    #region Controls
    private readonly Button _buttonAdd = new() {Text = "Add", Enabled = false};
    private readonly Button _buttonRemove = new() {Text = "Remove", Enabled = false};

    // Small preferred size, since the grid otherwise asks for the width of its longest entry and the height of all rows, growing its window
    private readonly TreeGridView _treeView = new() {ShowHeader = false, Size = new(100, 100)};

    private readonly Panel _editorPanel = new();
    private readonly ITextEditor _textEditor;

    private void SetupControls()
    {
        _buttonAdd.Click += delegate { ShowAddMenu(); };
        _buttonRemove.Click += delegate { Remove(); };

        _treeView.Columns.Add(new GridColumn
        {
            Expand = true,
            DataCell = new TextBoxCell {Binding = Binding.Delegate<TreeItem, string>(x => x.Text)},
            CellToolTipBinding = Binding.Delegate<TreeItem, string>(x => x.ToolTip)
        });
        _treeView.SelectedItemChanged += delegate
        {
            if (_suppressSelectionEvents) return;

            if (_treeView.SelectedItem is TreeItem item)
            { // Ignore repeated notifications
                if (item != _selectedItem) OnUserSelected(item);
            }
            else
            { // The user clicked an empty area or collapsed the selected item's parent, but the editor controls still represent an item
                Application.Instance.AsyncInvoke(RestoreTreeSelection);
            }
        };

        _treeView.MouseDown += TreeViewMouseDown;

        _textEditor.ContentChanged += text =>
        {
            if (_presenter.UpdateFromText(text)) _textEditor.ClearUndoStack();
        };

        Content = new Splitter
        {
            Orientation = Orientation.Vertical,
            FixedPanel = SplitterFixedPanel.None,
            RelativePosition = 0.5,
            Panel1 = new Splitter
            {
                Orientation = Orientation.Horizontal,
                FixedPanel = SplitterFixedPanel.None,
                RelativePosition = 0.4,
                Panel1 = new TableLayout
                {
                    Spacing = new(0, 4),
                    Rows =
                    {
                        new TableRow(new StackLayout
                        {
                            Orientation = Orientation.Horizontal,
                            Spacing = 4,
                            Items = {_buttonAdd, _buttonRemove}
                        }),
                        new TableRow(_treeView) {ScaleHeight = true}
                    }
                },
                Panel2 = _editorPanel
            },
            Panel2 = _textEditor.Control
        };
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
        => DescribeRoot<PropertyEditorNodeEditor<T>>(name);
    #endregion

    #region Target
    /// <summary>
    /// Holds the object being edited and manages undo/redo operations on it.
    /// </summary>
    public ICommandManager<T> CommandManager => _presenter.CommandManager;

    /// <summary>
    /// The serializer used for the text representation of the selected node. Defaults to <see cref="XmlStructureSerializer"/>.
    /// </summary>
    /// <remarks>Set automatically by <see cref="Open"/> when passed a <see cref="SerializingCommandManager{T}"/>.</remarks>
    public IStructureSerializer Serializer
    {
        get => _presenter.Serializer;
        set
        {
            CommitAndRebuild();
            _presenter.Serializer = value;
            _textEditor.SetContent(_presenter.GetSerialized(), value);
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
        _rebuildScheduled = false;

        _presenter.Open(commandManager);

        _selectionCleared = false;
        RebuildTree();
        _textEditor.SetContent(_presenter.GetSerialized(), Serializer);
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _rebuildScheduled = false;
            _presenter.StructureChanged -= RebuildLater;
            _presenter.Close();
        }
        base.Dispose(disposing);
    }
    #endregion

    #region Build tree
    /// <summary>
    /// A single item in the <see cref="_treeView"/>.
    /// </summary>
    private sealed class TreeItem(Node node, TreeItem? parent) : TreeGridItem
    {
        public Node Node => node;
        public TreeItem? ParentItem => parent;
        public string Text { get; } = node.ToString();
        public string ToolTip => node.Description ?? "";
    }

    private TreeGridItemCollection _treeItems = [];

    private bool _rebuildScheduled;
    private bool _selectionCleared;

    /// <summary>
    /// Coalesces multiple change notifications into a single <see cref="RebuildTree"/>.
    /// </summary>
    private void RebuildLater()
    {
        if (_rebuildScheduled) return;
        _rebuildScheduled = true;

        Application.Instance.AsyncInvoke(() =>
        {
            if (!_rebuildScheduled) return;
            _rebuildScheduled = false;
            RebuildTree();
        });
    }


    /// <summary>
    /// Rebuilds the <see cref="_treeView"/> while attempting to retain the current selection and expansion state.
    /// </summary>
    private void RebuildTree()
    {
        var expandedTargets = GetExpandedTargets();
        var itemsByTarget = new Dictionary<object, TreeItem>(StructureEditorPresenter<T>.TargetComparer);
        TreeItem? reselectItem = null;

        void Add(TreeGridItemCollection collection, IEnumerable<Node> nodes, TreeItem? parent)
        {
            foreach (var node in nodes)
            {
                var item = new TreeItem(node, parent) {Expanded = node.Target != null && expandedTargets.Contains(node.Target)};
                if (!_selectionCleared && _presenter.ShouldSelect(node)) reselectItem = item;
                if (node.Target != null) itemsByTarget[node.Target] = item;
                Add(item.Children, _presenter.GetNodes(node.Target), item);
                collection.Add(item);
            }
        }

        var items = new TreeGridItemCollection();
        Add(items, _presenter.GetRootNodes(), parent: null);

        // The selected node may no longer exist, e.g., after an undo
        if (!_selectionCleared && reselectItem == null && _presenter.GetFallbackTarget() is {} fallbackTarget)
            itemsByTarget.TryGetValue(fallbackTarget, out reselectItem);
        if (!_selectionCleared) reselectItem ??= items.OfType<TreeItem>().FirstOrDefault();

        // Ensure the selected item is visible and shows its children
        for (var item = reselectItem; item != null; item = item.ParentItem)
            item.Expanded = true;

        _treeItems = items;
        _suppressSelectionEvents = true;
        try
        {
            ReplaceTreeContent(items);
        }
        finally
        {
            _suppressSelectionEvents = false;
        }
        // Do not apply pending input here: The controls may still show values from before the change that caused the rebuild (e.g., an undo)
        SelectItem(reselectItem);
    }
    private void ReplaceTreeContent(TreeGridItemCollection items)
    {
        // The WinForms backend may repaint rows while they are being removed, which fails because their items are already gone
        bool hide = Eto.Platform.Instance.IsWinForms && _treeView.Loaded;
        bool hadFocus = hide && _treeView.HasFocus;
        if (hide) _treeView.Visible = false;
        try
        {
            _treeView.DataStore = items;
        }
        finally
        {
            if (hide)
            {
                _treeView.Visible = true;
                if (hadFocus) _treeView.Focus();
            }
        }
    }

    /// <summary>
    /// Collects the <see cref="Node.Target"/>s of all currently expanded tree items.
    /// </summary>
    private HashSet<object> GetExpandedTargets()
    {
        var targets = new HashSet<object>(StructureEditorPresenter<T>.TargetComparer);

        void Collect(TreeGridItemCollection collection)
        {
            foreach (var item in collection.OfType<TreeItem>())
            {
                if (item is {Expanded: true, Node.Target: {} target}) targets.Add(target);
                Collect(item.Children);
            }
        }

        Collect(_treeItems);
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
        (_editorPanel.Content as IPendingChanges)?.CommitPendingChanges();
        _textEditor.CommitPendingChanges();
        return !_textEditor.HasUnappliedChanges && _editorPanel.Content is not IInputValidation {HasInvalidInput: true};
    }

    /// <inheritdoc/>
    void IPendingChanges.CommitPendingChanges() => TryCommitPendingChanges();
    #endregion

    //--------------------//

    #region Add/remove
    /// <summary>
    /// Applies pending input and ensures the tree and selection reflect the result, so that the selected node is not stale.
    /// </summary>
    private void CommitAndRebuild()
    {
        TryCommitPendingChanges();

        if (_rebuildScheduled)
        {
            _rebuildScheduled = false;
            RebuildTree();
        }
    }

    /// <summary>
    /// Returns the focus to the text editor if it contains invalid text, which would be discarded by modifying the structure.
    /// </summary>
    /// <returns><c>true</c> if there is invalid text and the structure must not be modified.</returns>
    private bool IsBlockedByInvalidText()
    {
        if (!_textEditor.HasUnappliedChanges) return false;
        _textEditor.Focus();
        return true;
    }

    private void ShowAddMenu()
    {
        CommitAndRebuild();
        if (IsBlockedByInvalidText()) return;

        var menu = new ContextMenu();
        foreach (var candidate in _presenter.GetCandidates())
        {
            if (candidate == null) menu.Items.Add(new SeparatorMenuItem());
            else
            {
                var item = new ButtonMenuItem {Text = candidate.NodeType, ToolTip = candidate.Description ?? ""};
                item.Click += delegate { _presenter.Add(candidate); };
                menu.Items.Add(item);
            }
        }
        if (menu.Items.Count != 0) menu.Show(_buttonAdd, new PointF(0, _buttonAdd.Height));
    }

    /// <summary>
    /// Removes the currently selected entry.
    /// </summary>
    /// <remarks>Does nothing except focus the text editor while it contains invalid text, since removing the entry would discard the text.</remarks>
    public void Remove()
    {
        CommitAndRebuild();
        if (IsBlockedByInvalidText()) return;

        // The root has no parent and cannot be removed
        if (_selectedItem is not {ParentItem: {} parent}) return;

        var removeCommand = _presenter.GetRemoveCommand();
        if (removeCommand == null) return;

        SelectItem(parent); // Select parent before deleting
        CommandManager.Execute(removeCommand);
    }
    #endregion

    #region Selection
    /// <summary>
    /// The target object of the currently selected node; <c>null</c> if nothing is selected.
    /// </summary>
    /// <exception cref="InvalidOperationException">The selected target cannot be changed while the text editor contains invalid input..</exception>
    /// <exception cref="ArgumentException">The target is not part of the structure.</exception>
    public object? SelectedTarget
    {
        get => _presenter.SelectedTarget;
        set
        {
            if (value == null) TryCommitPendingChanges();
            else value = _presenter.TrackTarget(value, () => TryCommitPendingChanges());
            if (_textEditor.HasUnappliedChanges)
                throw new InvalidOperationException("The selected target cannot be changed while the text editor contains unapplied input.");

            if (_rebuildScheduled)
            {
                _rebuildScheduled = false;
                RebuildTree();
            }

            var item = value == null ? null : FindTreeItem(value);
            if (value != null && item == null)
                throw new ArgumentException("The target is not part of the structure.", nameof(value));

            _selectionCleared = item == null;
            if (item != null)
                for (var ancestor = item.ParentItem; ancestor != null; ancestor = ancestor.ParentItem)
                    ancestor.Expanded = true;

            if (_selectedItem == item)
            {
                if (!ReferenceEquals(_treeView.SelectedItem, item)) SetTreeSelection(item);
                return;
            }

            SelectItem(item);
        }
    }

    /// <summary>
    /// Raised when the selected node in the tree changes.
    /// </summary>
    public event EventHandler<EventArgs>? SelectionChanged;

    /// <summary>The tree item the editor controls currently represent.</summary>
    private TreeItem? _selectedItem;

    /// <summary>Suppresses reacting to selection changes in the <see cref="_treeView"/> while it is modified programmatically.</summary>
    private bool _suppressSelectionEvents;

    private TreeItem? FindTreeItem(object target)
    {
        TreeItem? Search(TreeGridItemCollection items)
        {
            foreach (var item in items.OfType<TreeItem>())
            {
                if (ReferenceEquals(item.Node.Target, target)) return item;
                if (Search(item.Children) is {} child) return child;
            }
            return null;
        }

        return Search(_treeItems);
    }

    /// <summary>
    /// Selects an item in the <see cref="_treeView"/> and updates the editor controls accordingly.
    /// </summary>
    private void SelectItem(TreeItem? item)
    {
        SetTreeSelection(item);
        if (_selectedItem != item) OnSelected(item);

        // Some platforms only apply the selection once they have finished loading new tree content
        if (item != null && !ReferenceEquals(_treeView.SelectedItem, item))
        {
            Application.Instance.AsyncInvoke(() =>
            {
                if (_selectedItem == item) SetTreeSelection(item);
            });
        }
    }

    /// <summary>
    /// Selects an item in the <see cref="_treeView"/> without updating the editor controls.
    /// </summary>
    private void SetTreeSelection(TreeItem? item)
    {
        _suppressSelectionEvents = true;
        try
        {
            _treeView.SelectedItem = item;

            // The WinForms backend discards the first selection made after the tree content was replaced, so select another row first
            if (item != null && !ReferenceEquals(_treeView.SelectedItem, item) && GetVisibleRow(item) is var row and >= 0)
            {
                if (row != 0) _treeView.SelectRow(0);
                else if (item is {Expanded: true, Children.Count: > 0}) _treeView.SelectRow(1);
                _treeView.SelectRow(row);
            }
        }
        finally
        {
            _suppressSelectionEvents = false;
        }
    }

    /// <summary>
    /// Selects the item the editor controls represent again after the <see cref="_treeView"/> lost its selection.
    /// </summary>
    private void RestoreTreeSelection()
    {
        if (_treeView.SelectedItem != null || _selectedItem == null) return;

        // Fall back to the closest visible ancestor if the item is hidden within a collapsed item
        var item = _selectedItem;
        while (item != null && GetVisibleRow(item) < 0) item = item.ParentItem;

        if (item == _selectedItem) SetTreeSelection(item);
        else if (item != null)
        {
            SetTreeSelection(item);
            OnUserSelected(item);
        }
    }

    /// <summary>
    /// Handles the user selecting a different item in the <see cref="_treeView"/>.
    /// </summary>
    private void OnUserSelected(TreeItem item)
    {
        // Apply input for the previously selected node before its editor is replaced
        TryCommitPendingChanges();

        if (_textEditor.HasUnappliedChanges)
        { // The text is invalid, so keep its node selected to allow the user to correct it (or to undo)
            Application.Instance.AsyncInvoke(() =>
            {
                SetTreeSelection(_selectedItem);
                _textEditor.Focus();
            });
            return;
        }

        OnSelected(item);
    }

    /// <summary>
    /// Determines the index of the row an item is currently displayed in; -1 if it is hidden within a collapsed item.
    /// </summary>
    private int GetVisibleRow(TreeItem item)
    {
        int row = 0;

        bool Find(TreeGridItemCollection collection)
        {
            foreach (var candidate in collection.OfType<TreeItem>())
            {
                if (candidate == item) return true;
                row++;
                if (candidate.Expanded && Find(candidate.Children)) return true;
            }
            return false;
        }

        return Find(_treeItems) ? row : -1;
    }

    private void OnSelected(TreeItem? item)
    {
        _selectedItem = item;
        if (item != null) _selectionCleared = false;
        _presenter.Select(item?.Node, out bool editorChanged, out bool textChanged);

        _buttonAdd.Enabled = _presenter.GetCandidates().Count != 0;
        _buttonRemove.Enabled = item?.ParentItem != null && _presenter.GetRemoveCommand() != null;

        if (editorChanged) UpdateEditorControl();
        else (_editorPanel.Content as INodeEditor)?.Refresh();

        if (textChanged) _textEditor.SetContent(_presenter.GetSerialized(), Serializer);
        _textEditor.Control.Enabled = item != null;

        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }
    private void UpdateEditorControl()
    {
        var oldControl = _editorPanel.Content;
        var editor = _presenter.GetEditorControl();
        if (editor != null) editor.CommandExecutor = new NodeEditorCommandExecutor(this);
        _editorPanel.Content = (Control?)editor;

        // Defer, since the platform may still have callbacks queued for the control (e.g., for it being shown)
        if (oldControl != null) Application.Instance.AsyncInvoke(oldControl.Dispose);
    }

    /// <summary>
    /// Executes commands from the node editor, unless the text editor contains invalid text. Applying them would discard the text.
    /// </summary>
    /// <remarks>Some controls (e.g., check boxes) already react to the click that takes the focus away from the text editor, before it can be returned.</remarks>
    private sealed class NodeEditorCommandExecutor(StructureEditor<T> editor) : ICommandExecutor
    {
        public string? Path => editor.CommandManager.Path;

        public void Execute(IUndoCommand command)
        {
            if (editor._textEditor.HasUnappliedChanges) editor.RejectNodeEditorCommand(command);
            else editor.CommandManager.Execute(command);
        }
    }

    private void RejectNodeEditorCommand(IUndoCommand command)
    {
        // The change may have already been made before the command was created (see PreExecutedCommand), so it needs to be reverted rather than just ignored
        command.Execute();
        command.Undo();

        // Defer, since the control is still handling the user's input
        Application.Instance.AsyncInvoke(() =>
        {
            (_editorPanel.Content as INodeEditor)?.Refresh();
            if (_textEditor.HasUnappliedChanges) _textEditor.Focus();
        });
    }
    #endregion

    #region Context menu
    /// <summary>
    /// Provides the context menu for the target of a node in the tree; <c>null</c> to use targets implementing <see cref="IContextMenu"/>.
    /// </summary>
    /// <remarks>Called each time a menu is about to be shown, so the menu can reflect the target's current state. The editor disposes the menu after it has closed, so return a new instance each time.</remarks>
    public Func<object, ContextMenu?>? ContextMenuProvider { get; set; }

    private ContextMenu? GetContextMenu(object target)
        => ContextMenuProvider is {} provider
            ? provider(target)
            : (target as IContextMenu)?.GetContextMenu();

    private void TreeViewMouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Buttons != MouseButtons.Alternate) return;
        if (_treeView.GetCellAt(e.Location).Item is not TreeItem item) return;

        // Select the item first, so that context menu actions apply to it
        if (item != _selectedItem)
        {
            SetTreeSelection(item);
            OnUserSelected(item);
        }

        // The selection is refused while the text editor holds input that cannot be applied
        if (_selectedItem != item) return;

        CommitAndRebuild();
        if (_textEditor.HasUnappliedChanges) return;

        if (_selectedItem?.Node.Target is {} target && GetContextMenu(target) is {} menu)
        {
            e.Handled = true;
            menu.Closed += delegate { Application.Instance.AsyncInvoke(menu.Dispose); };
            menu.Show(_treeView);
        }
    }
    #endregion
}
