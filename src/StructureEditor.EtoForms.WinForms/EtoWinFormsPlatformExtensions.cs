// Copyright Bastian Eicher
// Licensed under the MIT License

using System;
using NanoByte.Common;

namespace NanoByte.StructureEditor.EtoForms;

/// <summary>
/// Extension methods for setting up the Eto.Forms WinForms platform for NanoByte.StructureEditor.EtoForms.
/// </summary>
public static class EtoWinFormsPlatformExtensions
{
    extension(Eto.WinForms.Platform platform)
    {
        /// <summary>
        /// Registers better native controls for <see cref="StructureEditor{T}"/>s.
        /// </summary>
        /// <returns>The platform, to pass to the <see cref="Eto.Forms.Application"/>.</returns>
        /// <remarks>Call this before creating any controls. Also applies the native handlers and styles from NanoByte.Common.EtoForms.WinForms, so there is no need to call <c>ApplyNanoByte()</c> yourself.</remarks>
        public Eto.WinForms.Platform ApplyStructureEditor()
        {
            #region Sanity checks
            if (platform == null) throw new ArgumentNullException(nameof(platform));
            #endregion

            platform.ApplyNanoByte();
            platform.Add<ITextEditor>(() => new WinFormsTextEditor());
            return platform;
        }
    }
}
