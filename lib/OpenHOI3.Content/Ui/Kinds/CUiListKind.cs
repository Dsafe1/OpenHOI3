using System.Collections.Generic;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary>
/// <c>list</c>: a <c>listboxType</c> a screen fills with rows (<c>docs/mechanics/uilanguage.md</c>, sections 10.3 and 16):
/// scrolled by the pixel (<c>glide</c>) or a row at a time, its rail a style, its columns a set's.
/// </summary>
public static class CUiListKind
{
	public static readonly CUiKind Kind = CUiElements.Make("list", "CGuiListBox", new[] { "listboxtype" },
		"a list of the .gui files", new[]
		{
			CUiKeys.Word("scroll", "glide", "rows") with
			{
				Default = "rows", WordCapabilities = new Dictionary<string, string> { ["glide"] = "glide" },
			},
			CUiKeys.Name("rail") with { Doc = "the style its rail is drawn in" },
			CUiKeys.Length("row_height"),
			CUiKeys.Name("columns") with { Doc = "a columns set's name" },
			CUiKeys.Bool("fill"),
			CUiKeys.Integer("pin", least: 0) with { Doc = "its first rows kept in view" },
			CUiKeys.Integer("sample_rows", least: 0) with { Doc = "how many rows the check measures it with" },
		});
}
