using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Registry;

/// <summary>
/// A kind a block names by its <c>kind</c> key - a layer's, an animation's, a value's change - with the keys that kind
/// adds to those every block of its table takes.
/// </summary>
public sealed record CUiVariant(string Name, CUiSchema Schema) : CUiEntry(Name);
