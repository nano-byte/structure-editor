// Copyright Bastian Eicher
// Licensed under the MIT License

using System.Linq;
using AwesomeAssertions;
using NanoByte.Common.Collections;
using NanoByte.Common.Controls;
using NanoByte.Common.Undo;
using NanoByte.StructureEditor.Sample.Controls;
using NanoByte.StructureEditor.Sample.Model;
using NanoByte.StructureEditor.WinForms;
using Xunit;

namespace NanoByte.StructureEditor;

public class LineBreakFacts
{
    [Theory]
    [InlineData("Line 1\nLine 2")]
    [InlineData("Line 1\r\nLine 2")]
    public void DisplayedWithoutModifyingValue(string street)
    {
        var address = new Address {Street = street};
        var commandManager = CommandManager.For(address);
        using var editor = new AddressEditor {Target = address, CommandExecutor = commandManager};
        var textBox = editor.Controls.OfType<HintTextBox>().Single(x => x.HintText == "Street");

        textBox.Text.Should().Be("Line 1\r\nLine 2", because: "text boxes do not display \\n as a line break");

        editor.ActiveControl = textBox;
        editor.Validate();
        address.Street.Should().Be(street);
        commandManager.UndoEnabled.Should().BeFalse();

        textBox.Text = "Line 1\r\nLine 3";
        editor.Validate();
        address.Street.Should().Be("Line 1\r\nLine 3");
        commandManager.UndoEnabled.Should().BeTrue();
    }

    [Fact]
    public void DisplayedInLocalizableTextBox()
    {
        using var editor = new LocalizableTextBox {Target = new LocalizableStringCollection {"Line 1\nLine 2"}};
        editor.TextBox.Text.Should().Be("Line 1\r\nLine 2");
    }
}
