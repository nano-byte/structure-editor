// Copyright Bastian Eicher
// Licensed under the MIT License

using System;

namespace NanoByte.StructureEditor.EtoForms;

/// <summary>
/// Controls which <see cref="ITextEditor"/> implementation is used by <see cref="StructureEditor{T}"/>.
/// </summary>
public static class TextEditorFactory
{
    /// <summary>
    /// Creates the <see cref="ITextEditor"/> for new <see cref="StructureEditor{T}"/> instances. Defaults to <see cref="ValidatingTextEditor"/>.
    /// </summary>
    /// <remarks>Set this during application startup to use a more capable text editor (e.g., with syntax highlighting).</remarks>
    public static Func<ITextEditor> Default { get; set => field = value ?? throw new ArgumentNullException(nameof(value)); } = () => new ValidatingTextEditor();
}
