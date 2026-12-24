// Copyright Bastian Eicher
// Licensed under the MIT License

using System;
using Eto;
using Eto.Forms;
#if WINDOWS
using NanoByte.StructureEditor.EtoForms;
#endif

namespace NanoByte.StructureEditor.Sample;

public static class Program
{
    [STAThread]
    public static void Main()
    {
        using var app = new Application(GetPlatform());
        app.Run(new MainForm());
    }

    private static Platform GetPlatform()
#if WINDOWS
        => new Eto.WinForms.Platform().ApplyStructureEditor();
#else
        => Platform.Detect;
#endif
}
