// Copyright Bastian Eicher
// Licensed under the MIT License

namespace NanoByte.StructureEditor;

/// <summary>
/// A control that may hold user input that cannot be applied because it is invalid.
/// </summary>
public interface IInputValidation
{
    /// <summary>
    /// Indicates whether the control currently holds user input that cannot be applied because it is invalid.
    /// </summary>
    bool HasInvalidInput { get; }
}
