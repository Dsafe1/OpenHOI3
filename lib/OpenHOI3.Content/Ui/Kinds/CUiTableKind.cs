using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary>
/// <c>table</c>: rows and columns its screen gives under its name (<c>docs/mechanics/uilanguage.md</c>, section 10.2), laid by
/// what they hold, sorted by a press of a head, the rows in view alone drawn.
/// </summary>
public static class CUiTableKind
{
	public static readonly CUiKind Kind = new("table", EUiKindFamily.Part, CUiSharedKeys.Of("table", false,
		CUiSharedKeys.NodeKeys, CUiSharedKeys.ChildKeys, new[]
		{
			CUiKeys.Length("row") with { Default = "32", Doc = "how high a row is" },
			CUiKeys.Length("gap") with { Default = "0", Doc = "the room between one row and the next" },
			CUiKeys.Length("head") with { Default = "36", Doc = "how high the heads are" },
			CUiKeys.Name("head_style") with { Doc = "a head's: `chosen` where the rows are sorted by it, the fact `sort_reversed` where the greatest stands first" },
			CUiKeys.Name("sort_style") with { Doc = "the sign right behind the words of the head the rows are sorted by, `chosen` there, by the same fact" },
			CUiKeys.Word("justify", "start", "between") with { Default = "start", Doc = "where room is left that no column takes: past the last, or `between` them all" },
			CUiKeys.Name("row_style") with { Doc = "a row's: `odd`, `hover`, `chosen` where its screen marks it" },
			CUiKeys.Name("press_style") with { Doc = "a row's that a press does something with; the others' where not given" },
			CUiKeys.Name("names") with { Doc = "the first column's words, by the row's states" },
			CUiKeys.Name("words") with { Doc = "any other column's words" },
			CUiKeys.Name("figures") with { Doc = "a column of figures'" },
			CUiKeys.Number("dense", least: 0) with { Default = "2", Doc = "how much smaller a crowded table is written" },
			CUiKeys.Length("cell_pad") with { Default = "8", Doc = "the room kept at either side of a cell" },
			CUiKeys.Length("picture") with { Default = "24", Doc = "how large a head's picture is" },
			CUiKeys.Length("least_names") with { Default = "170", Doc = "the least the first column of words is kept to" },
			CUiKeys.Length("least_words") with { Default = "96", Doc = "the least any other is" },
			CUiKeys.Length("most_names") with { Doc = "the most room to spare widens the first column of words to" },
			CUiKeys.Length("most_words") with { Doc = "the most it widens any other to; the table is narrower than its room where no column takes more" },
			CUiKeys.Length("most_figures") with { Default = "0", Doc = "the most it widens a column of figures to, once the words have theirs" },
			CUiKeys.Length("after") with { Default = "0", Doc = "the room kept after a column of figures that one of words follows" },
			CUiKeys.Bool("flush") with { Default = "no", Doc = "whether the heads of figures end where the figures under them do" },
			CUiKeys.Bool("across") with { Default = "no", Doc = "whether columns that cannot all be read in its width are moved across, the first kept, by a rail at its foot or the wheel with Shift" },
			CUiWindowKind.Animation("enter") with { Doc = "how a table newly given comes in" },
			CUiKeys.Either(CUiKeys.Name("rail"), CUiKeys.Block("rail", _ => CUiListKind.Rail)) with { Doc = "its rail, as a list's" },
		}))
	{
		Doc = "rows and columns its screen gives under its name, sorted by their heads",
	};
}
