using System.Collections.Generic;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary>
/// <c>list</c>: a <c>listboxType</c> a screen fills with rows (<c>docs/mechanics/uilanguage.md</c>, sections 10.3 and 16):
/// scrolled by the pixel (<c>glide</c>) or a row at a time, its rail a style, its columns a set's.
/// </summary>
public static class CUiListKind
{
	/// <summary>A list's rail: the strip kept free at its right while it scrolls, the track's style, the thumb's, its width and the room before it.</summary>
	public static readonly CUiSchema Rail = new("a list's rail", new[]
	{
		CUiKeys.Name("style") with { Doc = "the track's" }, CUiKeys.Name("thumb") with { Doc = "the thumb's" },
		CUiKeys.Number("width", least: 1) with { Default = "@size.rail_width", Doc = "8 where the theme has no such token" },
		CUiKeys.Number("gap", least: 0) with { Default = "@size.rail_gap", Doc = "4 where the theme has no such token" },
	});

	/// <summary>How high a list's rows are where they share its height: no less than one figure, no more than the other.</summary>
	public static readonly CUiSchema Share = new("the height a list's rows share", new[]
	{
		CUiKeys.Length("least") with { Default = "0", Doc = "under this the list scrolls" },
		CUiKeys.Length("most") with { Doc = "over this they leave room at the foot; none where not given" },
	});

	public static readonly CUiKind Kind = CUiElements.Make("list", "CGuiListBox", new[] { "listboxtype" },
		"a list of the .gui files", new[]
		{
			CUiKeys.Word("scroll", "glide", "rows", "none") with
			{
				Doc = "by the pixel, by the row, or `none`: as high as its rows, all shown, for a `scroll` it stands in to move",
				Default = "rows", WordCapabilities = new Dictionary<string, string> { ["glide"] = "glide" },
			},
			CUiKeys.Either(CUiKeys.Name("rail"), CUiKeys.Block("rail", _ => Rail)) with
			{
				Doc = "the style of its rail's thumb, or `{ style thumb width gap }`; a gliding list's",
			},
			CUiKeys.Length("row_height") with { Since = CUiVersion.Later },
			CUiKeys.Name("columns") with { Doc = "a columns set's name", Since = CUiVersion.Later },
			CUiKeys.Bool("fill") with { Since = CUiVersion.Later },
			CUiKeys.Length("gap") with { Default = "0", Doc = "the room between one row and the next", Capability = "list_gap" },
			CUiKeys.Length("border") with { Doc = "how far in from its box its rows begin, all round: its file's where not given", Capability = "list_gap" },
			CUiKeys.Number("across", least: 1) with { Default = "1", Doc = "how many of a gliding list's rows stand side by side, `gap` between them", Capability = "list_across" },
			CUiKeys.Block("share", _ => Share) with
			{
				Doc = "its rows share its height, as many as there are, each at least so high and higher where what it holds needs it (with `uneven`)", Capability = "list_share",
			},
			CUiKeys.Bool("uneven") with { Doc = "its rows each as high as it is, scrolled together by their heights" },
			CUiKeys.Name("pin") with { Doc = "a row's window: the rows over the first of it stay in view, it and all under it scroll together; each row as high as it is" },
			CUiKeys.Integer("sample_rows", least: 0) with { Doc = "how many rows the check measures it with" },
		});
}
