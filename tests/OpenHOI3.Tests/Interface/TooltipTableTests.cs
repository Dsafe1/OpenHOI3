using System.Collections.Generic;
using OpenHOI3.Interface.Tooltips.Tables;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A table in a tooltip: how it travels inside the tooltip's text, how the box takes it back out a row a line, and
/// where its columns and cells stand, against <c>docs/mechanics/builtin.md</c>, section 8.
/// </summary>
public class TooltipTableTests
{
	/// <summary>Each character one wide: what a font that does not measure gives.</summary>
	private static float Chars(string text) => text.Length;

	private static CTooltipTable Costs() =>
		new CTooltipTable(ETooltipTableAlign.Left, ETooltipTableAlign.Right, ETooltipTableAlign.Right)
			.Header("", "IC", "Days")
			.Group("§WInfantry")
			.Row(1, "Base", "§Y2§W", "100")
			.Total("Unit", "3.8", "100");

	[Fact]
	public void A_table_comes_back_out_of_its_text_as_it_went_in()
	{
		CTooltipTable table = Costs();
		string text = table.Encode();
		Assert.Equal(CTooltipTable.Start, text[0]);
		Assert.Equal(CTooltipTable.End, text[^1]);

		CTooltipTable back = CTooltipTable.Decode(text)!;
		Assert.Equal(table.Columns, back.Columns);
		Assert.Equal("H0||IC|Days\nG0|§WInfantry\nR1|Base|§Y2§W|100\nT0|Unit|3.8|100", back.Describe());
	}

	[Fact]
	public void A_cell_cannot_end_its_row_or_its_table_early_and_a_row_holds_no_more_cells_than_columns()
	{
		var table = new CTooltipTable(ETooltipTableAlign.Left, ETooltipTableAlign.Right)
			.Row("two\nlines", "a" + CTooltipTable.CellMark + "b" + CTooltipTable.End, "third");
		Assert.Equal("R0|two lines|ab", CTooltipTable.Decode(table.Encode())!.Describe());
	}

	[Fact]
	public void What_is_not_a_table_is_not_read_as_one()
	{
		Assert.Null(CTooltipTable.Decode("plain"));
		Assert.Null(CTooltipTable.Decode(CTooltipTable.Start + "L" + CTooltipTable.RowMark + "X0cell" + CTooltipTable.End));
		// Left in the text where it stands.
		string text = "a " + CTooltipTable.Start + "Q" + CTooltipTable.End + " b";
		Assert.Equal(text, CTooltipTableText.Placeholders(text, out List<CTooltipTable> tables));
		Assert.Empty(tables);
	}

	[Fact]
	public void The_box_lays_a_table_out_as_a_line_a_row_on_lines_of_its_own()
	{
		string text = "Head" + Costs().Encode() + "after\n" + new CTooltipTable(ETooltipTableAlign.Left).Row("x").Encode();
		string laid = CTooltipTableText.Placeholders(text, out List<CTooltipTable> tables);

		Assert.Equal(2, tables.Count);
		string[] lines = laid.Split('\n');
		Assert.Equal(new[]
		{
			"Head", CTooltipTableText.Placeholder(0, 0), CTooltipTableText.Placeholder(0, 1), CTooltipTableText.Placeholder(0, 2),
			CTooltipTableText.Placeholder(0, 3), "after", CTooltipTableText.Placeholder(1, 0),
		}, lines);

		// A row's line as the layout gives it back: with the colour in force carried in front of it.
		Assert.True(CTooltipTableText.TryRow("§Y" + CTooltipTableText.Placeholder(1, 0), out int table, out int row));
		Assert.Equal((1, 0), (table, row));
		Assert.False(CTooltipTableText.TryRow("after", out _, out _));
	}

	[Fact]
	public void A_text_with_no_table_is_left_as_it_is()
	{
		Assert.Equal("Line one\nLine two", CTooltipTableText.Placeholders("Line one\nLine two", out List<CTooltipTable> tables));
		Assert.Empty(tables);
		Assert.Equal("Line one", CTooltipTableText.Describe("Line one"));
	}

	[Fact]
	public void A_column_is_its_widest_cell_with_padding_each_side_and_a_step_counts_in_the_first()
	{
		CTooltipTableLayout layout = CTooltipTableLayout.Lay(Costs(), Chars);
		float pad = 2 * CTooltipTableLayout.Padding;

		// The first column: "Base" four, set in a step; "Unit" four; the group's caption is "Infantry", eight with its step
		// none - which is not more than the columns together, so it widens nothing. Colour escapes measure nothing.
		Assert.Equal(new[] { 4 + CTooltipTableLayout.Step + pad, 3 + pad, 4 + pad }, layout.Widths);
		Assert.Equal(new[] { 0f, layout.Widths[0], layout.Widths[0] + layout.Widths[1] }, layout.Lefts);
		Assert.Equal(layout.Widths[0] + layout.Widths[1] + layout.Widths[2], layout.Width);
	}

	[Fact]
	public void A_cell_stands_after_its_padding_or_against_the_right_of_a_column_of_figures()
	{
		CTooltipTableLayout layout = CTooltipTableLayout.Lay(Costs(), Chars);
		const float pad = CTooltipTableLayout.Padding;

		// "Base", a step in; its "2" against the right of the IC column, its escapes not counted.
		Assert.Equal(pad + CTooltipTableLayout.Step, layout.TextX(2, 0));
		Assert.Equal(layout.Lefts[1] + layout.Widths[1] - pad - 1f, layout.TextX(2, 1));
		// The group's caption after the padding; the total's "3.8" against the right of its column.
		Assert.Equal(pad, layout.TextX(1, 0));
		Assert.Equal(layout.Lefts[1] + layout.Widths[1] - pad - 3f, layout.TextX(3, 1));
	}

	[Fact]
	public void A_caption_wider_than_every_column_together_widens_the_first()
	{
		var table = new CTooltipTable(ETooltipTableAlign.Left, ETooltipTableAlign.Right)
			.Group("A very long caption across")
			.Row("a", "1");
		CTooltipTableLayout layout = CTooltipTableLayout.Lay(table, Chars);

		Assert.Equal(26 + 2 * CTooltipTableLayout.Padding, layout.Width);
		Assert.Equal(1 + 2 * CTooltipTableLayout.Padding, layout.Widths[1]);
	}
}
