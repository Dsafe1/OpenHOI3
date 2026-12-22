using System.Linq;
using OpenHOI3.Content.Ui.Registry;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary>
/// <c>place</c>: a <c>positionType</c> where a screen makes elements itself; in a declared window a container of any
/// kind, what the screen makes there its children, each in the style <c>item</c> names
/// (<c>docs/mechanics/uilanguage.md</c>, section 11.4). It takes every container's keys.
/// </summary>
public static class CUiPlaceKind
{
	/// <summary>The keys every child a screen makes at a place is given: an element's look and its size there.</summary>
	public static readonly CUiSchema Item = new("a place's items", new[]
	{
		CUiKeys.Name("style"),
		CUiKeys.Word("draw", "face", "own", "both"),
		CUiKeys.Word("fit", "stretch", "contain", "cover", "none", "scale_down", "as_declared", "shrink", "ellipsis", "wrap", "clip", "overflow"),
		CUiKeys.Length("width"), CUiKeys.Length("height"),
		CUiKeys.Number("least", least: 0),
		CUiKeys.Text("text") with { Bindable = true, Doc = "a button's words, in place of its own: `[element:self.country]` is what the element put there shows", Capability = "item_text" },
		CUiSharedKeys.Verbatim,
		CUiKeys.Block("animate", r => r.AnimationSchema) with { Repeats = true },
	});

	public static readonly CUiKind Kind = CUiElements.Make("place", "", new[] { "positiontype" },
		"where a screen makes elements itself", CUiSharedKeys.ContainerKeys,
		CUiRowKind.Own, CUiGridKind.Kind.Schema.Keys.Where(key => key.Name is "columns" or "rows"),
		CUiFlowKind.Kind.Schema.Keys.Where(key => key.Name is "line_gap" or "per_line" or "axis"), new[]
		{
			new CUiKey("as")
			{
				Types = new[] { CUiValueTypes.Word },
				WordsFrom = r => r.Kinds.Values.Where(kind => kind.Family == EUiKindFamily.Container).Select(kind => kind.Name),
				Doc = "the container it is",
			},
			CUiKeys.Either(CUiKeys.Name("item"), CUiKeys.Block("item", _ => Item)) with
			{
				Doc = "the style every child is given, or `{ style draw fit width height }`; a window made there is drawn by its own declaration",
			},
			CUiKeys.Point("origin") with { Doc = "where in a `free` place its point stands, from which a screen measures" },
			CUiKeys.Number("spread", least: 0) with { Default = "1", Doc = "how far from its point a pixel of the screen's is" },
			CUiKeys.Word("valign", "top", "centre", "bottom"),
		});
}
