// Copyright Bastian Eicher
// Licensed under the MIT License

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows.Forms;
using AwesomeAssertions;
using NanoByte.Common;
using NanoByte.Common.Controls;
using NanoByte.Common.Undo;
using NanoByte.StructureEditor.WinForms;
using Xunit;

namespace NanoByte.StructureEditor;

public class InvalidInputFacts
{
    public class Link
    {
        [System.Xml.Serialization.XmlIgnore]
        public Uri? Href { get; set; }
    }

    private class LinkEditor : NodeEditorBase<Link>
    {
        public LinkEditor() => Bind(new UriTextBox(), PropertyPointer.ForNullable(() => Target!.Href));
    }

    private class NestedLinkEditor : NodeEditorBase<Link>
    {
        public NestedLinkEditor() => Bind(new LinkEditor(), () => Target!);
    }

    [Fact]
    public void InvalidUriIsReported() => Run<LinkEditor>(new Link(), (editor, textBox) =>
    {
        editor.TryCommitPendingChanges().Should().BeTrue();
        textBox.Text = "not a uri";
        editor.TryCommitPendingChanges().Should().BeFalse();
        textBox.Text = "";
        editor.TryCommitPendingChanges().Should().BeTrue();
    });

    [Fact]
    public void InvalidUriInNestedEditorIsReported() => Run<NestedLinkEditor>(new Link(), (editor, textBox) =>
    {
        textBox.Text = "not a uri";
        editor.TryCommitPendingChanges().Should().BeFalse();
    });

    [Fact]
    public void ExistingValueIsNotReported() => Run<LinkEditor>(new Link {Href = new("relative", UriKind.Relative)}, (editor, textBox) =>
    {
        textBox.IsValid.Should().BeFalse();
        editor.TryCommitPendingChanges().Should().BeTrue();
    });

    private class DerivedUri(string uri) : Uri(uri)
    {
        public override bool Equals(object? obj) => obj is DerivedUri other && base.Equals(other);
        public override int GetHashCode() => base.GetHashCode();
    }

    [Fact]
    public void UnchangedDerivedUriIsNotApplied()
    {
        var uri = new DerivedUri("http://example.com/");
        var link = new Link {Href = uri};
        Run<LinkEditor>(link, (editor, textBox) =>
        {
            using var form = new Form {Controls = {editor}};
            form.ActiveControl = textBox;

            editor.TryCommitPendingChanges().Should().BeTrue();
            link.Href.Should().BeSameAs(uri);
            editor.CommandManager.UndoEnabled.Should().BeFalse();
        });
    }

    public class LinkList
    {
        public List<Link> Links { get; } = [];
    }

    [Fact]
    public void InvalidTextBlocksRemove() => RunSta(() =>
    {
        var link = new Link();
        var list = new LinkList {Links = {link}};

        using var editor = new StructureEditor<LinkList>(() => new());
        editor.DescribeRoot("List").AddList("Link", x => x.Links);
        editor.Open(CommandManager.For(list));
        _ = GetControls(editor).OfType<TreeView>().Single().Handle; // Selection events require a handle
        editor.SelectedTarget = link;

        var textEditor = GetControls(editor).OfType<ValidatingTextEditor>().Single();
        string validText = textEditor.TextEditor.Text;
        textEditor.TextEditor.Text = "invalid";
        editor.Remove();
        list.Links.Should().Equal(link);
        textEditor.TextEditor.Text.Should().Be("invalid");

        textEditor.TextEditor.Text = validText;
        editor.Remove();
        list.Links.Should().BeEmpty();
    });

    private static void Run<TEditor>(Link link, Action<StructureEditor<Link>, UriTextBox> test)
        where TEditor : INodeEditor<Link>, new()
        => RunSta(() =>
        {
            using var editor = new StructureEditor<Link>();
            editor.DescribeRoot<TEditor>("Link");
            editor.Open(CommandManager.For(link));
            _ = GetControls(editor).OfType<TreeView>().Single().Handle; // Selection events require a handle
            test(editor, GetControls(editor).OfType<UriTextBox>().Single());
        });

    private static void RunSta(Action action)
    {
        Exception? exception = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                exception = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (exception != null) ExceptionDispatchInfo.Capture(exception).Throw();
    }

    private static IEnumerable<Control> GetControls(Control parent)
        => parent.Controls.Cast<Control>().SelectMany(x => GetControls(x).Prepend(x));
}
