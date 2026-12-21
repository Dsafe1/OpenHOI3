using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary>
/// <c>block = { name = ... }</c>: a hole a <c>use</c> fills with a block of that name, holding what it shows unfilled
/// (<c>docs/mechanics/uilanguage.md</c>, section 12.1). Written as a scalar, <c>block = header</c> is instead a
/// container's own name for itself, which a patch may replace.
/// </summary>
public static class CUiBlockKind
{
	public static readonly CUiKind Kind = new("block", EUiKindFamily.Hole, new CUiSchema("block", new[]
	{
		CUiKeys.Name("name"),
	})
	{
		TakesNodes = true,
	})
	{
		Doc = "a hole a template's use fills",
	};
}
