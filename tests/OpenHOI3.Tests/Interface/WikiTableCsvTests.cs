using System.Collections.Generic;
using OpenHOI3.Interface.Wiki;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A Wiki table saved as comma-separated values (<c>docs/mechanics/wiki.md</c>, section 5): its words as shown, quoted as
/// RFC 4180 has it, in the order the window sorted it with the totals last, and the name each table of a page is saved by.
/// </summary>
public class WikiTableCsvTests
{
	private static List<CWikiRun> Words(params CWikiRun[] runs) => new(runs);

	private static CWikiTable Table()
	{
		var table = new CWikiTable { Sortable = true, Cap = 1 };
		table.Columns.Add(("Country", false));
		table.Columns.Add(("Battle, place", false));
		table.Columns.Add(("Losses", true));
		table.Rows.Add((new List<List<CWikiRun>>
		{
			Words(new CWikiRun("Germany", new CWikiAddress(EWikiKind.Country, "GER"), Flag: "GER", FlagOnly: true)),
			Words(new CWikiRun("Battle of Kiev", new CWikiAddress(EWikiKind.Battle, "7")), CWikiRun.HintMark("A rule")),
			Words(CWikiRun.Plain("1,234")),
		}, false));
		table.Rows.Add((new List<List<CWikiRun>>
		{
			Words(new CWikiRun("Poland", Flag: "POL")),
			Words(CWikiRun.Plain("The \"Bzura\"\nline")),
			Words(CWikiRun.Plain("56"), new CWikiRun(" (2 days)") { Spark = null }),
		}, false));
		table.Rows.Add((new List<List<CWikiRun>> { Words(CWikiRun.Plain("Total")), Words(), Words(CWikiRun.Plain("1,290")) }, true));
		return table;
	}

	[Fact]
	public void A_table_is_its_headings_then_its_rows_with_links_and_flags_as_their_words()
	{
		Assert.Equal(
			"Country,\"Battle, place\",Losses\r\n"
			+ "Germany,Battle of Kiev,\"1,234\"\r\n"
			+ "Poland,\"The \"\"Bzura\"\"\nline\",56 (2 days)\r\n"
			+ "Total,,\"1,290\"\r\n",
			CWikiTableCsv.Write(Table()));
	}

	[Fact]
	public void Rows_follow_the_order_shown_every_row_written_past_a_cap_and_the_total_last()
	{
		string csv = CWikiTableCsv.Write(Table(), new[] { 1, 0 });
		Assert.Equal(
			"Country,\"Battle, place\",Losses\r\n"
			+ "Poland,\"The \"\"Bzura\"\"\nline\",56 (2 days)\r\n"
			+ "Germany,Battle of Kiev,\"1,234\"\r\n"
			+ "Total,,\"1,290\"\r\n",
			csv);
	}

	[Fact]
	public void A_table_without_headings_has_no_heading_line_and_a_short_row_is_padded()
	{
		var table = new CWikiTable();
		table.Columns.Add(("", false));
		table.Columns.Add(("", true));
		table.Rows.Add((new List<List<CWikiRun>> { Words(CWikiRun.Plain(" padded ")) }, false));
		Assert.Equal("\" padded \",\r\n", CWikiTableCsv.Write(table));
	}

	[Fact]
	public void A_name_of_the_games_is_written_as_drawn()
	{
		// Held as the byte Windows-1252 gives š, 0x9A; written as the character.
		Assert.Equal("Brašov", CWikiTableCsv.Escape("Bra\u009Aov"));
	}

	[Fact]
	public void The_file_is_utf8_after_a_byte_order_mark()
	{
		byte[] bytes = CWikiTableCsv.Bytes("Brašov,–\r\n");
		Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, bytes[..3]);
		Assert.Equal("Brašov,–\r\n", System.Text.Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3));
		Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, CWikiTableCsv.Bytes(""));
	}

	[Fact]
	public void Words_that_begin_as_a_formula_does_are_kept_words_and_a_figure_stays_a_figure()
	{
		Assert.Equal("\"'=HYPERLINK(\"\"http://x\"\",\"\"3. Panzer\"\")\"", CWikiTableCsv.Escape("=HYPERLINK(\"http://x\",\"3. Panzer\")"));
		Assert.Equal("'+Panzer", CWikiTableCsv.Escape("+Panzer"));
		Assert.Equal("'-cmd", CWikiTableCsv.Escape("-cmd"));
		Assert.Equal("'@SUM(A1)", CWikiTableCsv.Escape("@SUM(A1)"));
		Assert.Equal("'\tx", CWikiTableCsv.Escape("\tx"));
		Assert.Equal("\"'\rx\"", CWikiTableCsv.Escape("\rx"));
		Assert.Equal("'-", CWikiTableCsv.Escape("-"));
		// Figures as printed are numbers, not words.
		Assert.Equal("-20", CWikiTableCsv.Escape("-20"));
		Assert.Equal("\"-1,234\"", CWikiTableCsv.Escape("-1,234"));
		Assert.Equal("+3.5", CWikiTableCsv.Escape("+3.5"));
		Assert.Equal("-12%", CWikiTableCsv.Escape("-12%"));
		Assert.Equal("\"+1,234,567.25\"", CWikiTableCsv.Escape("+1,234,567.25"));
		// Not a figure: grouped wrongly, or words after.
		Assert.Equal("\"'-12,34\"", CWikiTableCsv.Escape("-12,34"));
		Assert.Equal("'+5 (3 days)", CWikiTableCsv.Escape("+5 (3 days)"));
		// Words beginning otherwise are left alone; the en dash of an empty cell is no minus.
		Assert.Equal("–", CWikiTableCsv.Escape("–"));
		Assert.Equal("3. Panzer-Division", CWikiTableCsv.Escape("3. Panzer-Division"));
	}

	[Fact]
	public void Each_table_is_named_by_its_subheading_fold_or_section_and_a_shared_name_numbered()
	{
		var page = new CWikiPage(new CWikiAddress(EWikiKind.Country, "GER"), "Germany");
		static CWikiTable Drawn()
		{
			var table = new CWikiTable();
			table.Columns.Add(("Name", false));
			table.Rows.Add((new List<List<CWikiRun>> { Words(CWikiRun.Plain("x")) }, false));
			return table;
		}
		CWikiTable a = Drawn(), b = Drawn(), c = Drawn(), d = Drawn(), e = Drawn();
		// A table with no rows is not drawn, so neither named nor counted: the next is still "Battles (2)", the last "table 5".
		var silent = new CWikiTable();
		silent.Columns.Add(("Name", false));
		var history = new CWikiSection("History");
		history.Blocks.Add(new CWikiBlock { Table = a });
		history.Blocks.Add(new CWikiBlock { Subheading = "Battles" });
		history.Blocks.Add(new CWikiBlock { Table = b });
		var fold = new CWikiFold { Label = "1939" };
		fold.Blocks.Add(new CWikiBlock { Table = c });
		history.Blocks.Add(new CWikiBlock { Fold = fold });
		history.Blocks.Add(new CWikiBlock { Table = silent });
		history.Blocks.Add(new CWikiBlock { Table = d });
		page.Sections.Add(history);
		page.Footer.Add(new CWikiBlock { Table = e });
		Dictionary<CWikiTable, string> captions = CWikiTableCsv.Captions(page, n => $"table {n}");
		Assert.Equal("History", captions[a]);
		Assert.Equal("Battles (1)", captions[b]);
		Assert.Equal("1939", captions[c]);
		Assert.Equal("Battles (2)", captions[d]);
		Assert.Equal("table 5", captions[e]);
		Assert.False(captions.ContainsKey(silent));
		Assert.Equal("Germany 1939-09-01 country-GER - A_B", CWikiTableCsv.FileStem("Germany 1939-09-01 country-GER", "A/B"));
	}
}
