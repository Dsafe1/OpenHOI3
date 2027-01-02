using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Content.Ui;

/// <summary>
/// One layer of a style (<c>docs/mechanics/uilanguage.md</c>, section 9.2), under a name of the style's own: its kind,
/// one of the registry's, and its keys. A key no kind has, where the layer has a material, is the material's parameter,
/// kept unchecked for the shading language's check.
/// </summary>
public sealed record CUiLayer(string Name, string Kind, CUiProps Props, int Line);
