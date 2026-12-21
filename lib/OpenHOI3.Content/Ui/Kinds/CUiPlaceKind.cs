using System.Linq;
using OpenHOI3.Content.Ui.Registry;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary>
/// <c>place</c>: a <c>positionType</c> where a screen makes elements itself; in a declared window a container of any
/// kind, what the screen makes there its children, each given <c>item</c>, a style or a template
/// (<c>docs/mechanics/uilanguage.md</c>, section 11.4). It takes every container's keys.
/// </summary>
public static class CUiPlaceKind
{
	public static readonly CUiKind Kind = CUiElements.Make("place", "", new[] { "positiontype" },
		"where a screen makes elements itself", CUiSharedKeys.ContainerKeys,
		CUiRowKind.Own, CUiGridKind.Kind.Schema.Keys.Where(key => key.Name is "columns" or "rows"),
		CUiFlowKind.Kind.Schema.Keys.Where(key => key.Name is "line_gap" or "per_line"), new[]
		{
			new CUiKey("as")
			{
				Types = new[] { CUiValueTypes.Word },
				WordsFrom = r => r.Kinds.Values.Where(kind => kind.Family == EUiKindFamily.Container).Select(kind => kind.Name),
				Doc = "the container it is",
			},
			CUiKeys.Name("item") with { Doc = "a style, or a template, every child is given", Since = CUiVersion.Later },
			CUiKeys.Word("valign", "top", "centre", "bottom"),
		}) with { Since = CUiVersion.Later };   // what a screen makes at a place is not yet put into it (src/Ui)
}
