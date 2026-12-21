namespace OpenHOI3.Content.Ui.Values;

/// <summary>
/// One key of a block and its value. <see cref="Unchecked"/> marks a key no schema of the block's had, kept because its
/// meaning is known only later - a material's parameter on a layer's change, a template's parameter on a use.
/// </summary>
public sealed record CUiProp(string Key, CUiValue Value, int Line)
{
	public bool Unchecked { get; init; }
}
