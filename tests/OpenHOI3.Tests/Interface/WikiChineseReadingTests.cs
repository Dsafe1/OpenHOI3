using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Charsets;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Charts;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The Wiki in a Chinese game hands out its texts read as they are drawn - a name or a localisation's line held a
/// character a byte, read as the GBK pairs it is - against <c>docs/mechanics/interface.md</c>, section 6, <i>Text of
/// another character set</i>, and the Wiki's own section 5. What a text names is left as it is held.
/// </summary>
public class WikiChineseReadingTests
{
	/// <summary>首页 as a Chinese game holds it: its four bytes, a character each.</summary>
	private const string HomeHeld = "Ê×Ò³";

	/// <summary>测试 as it is held.</summary>
	private const string TestHeld = "²âÊÔ";

	private static string Read(string text) => CGbkText.Decode(text);

	[Fact]
	public void EveryTextOfAPageIsReadWhereverItsModelKeepsIt()
	{
		var page = new CWikiPage(new CWikiAddress(EWikiKind.Country, TestHeld), "CSV TITLE " + TestHeld)
		{
			InfoboxTitle = TestHeld,
			Flag = TestHeld,
		};
		page.Infobox.Add(new CWikiInfoRow { Label = HomeHeld, Value = new List<CWikiRun> { CWikiRun.Plain(TestHeld) } });
		page.Lead.Add(new CWikiRun(HomeHeld, new CWikiAddress(EWikiKind.Country, HomeHeld)) { Hint = TestHeld });
		var table = new CWikiTable();
		table.Columns.Add((HomeHeld, false));
		table.Rows.Add((new List<List<CWikiRun>> { new() { CWikiRun.Plain(TestHeld) } }, false));
		table.Keys.Add(new System.IComparable[] { TestHeld });
		var chart = new CWikiChart();
		chart.Lines.Add((TestHeld, 1));
		chart.Tips.Add(HomeHeld);
		chart.Marks.Add(new CWikiChartMark(1, default, HomeHeld, TestHeld));
		var card = new CWikiPage(new CWikiAddress(EWikiKind.Country, "GER"), HomeHeld);
		var section = new CWikiSection(TestHeld);
		section.Blocks.Add(new CWikiBlock { Subheading = HomeHeld, Table = table });
		section.Blocks.Add(new CWikiBlock { Chart = chart, Card = card });
		page.Sections.Add(section);

		CWikiReading.Read(page, Read);

		Assert.Equal("CSV TITLE 测试", page.Title);
		Assert.Equal("测试", page.InfoboxTitle);
		Assert.Equal("首页", page.Infobox[0].Label);
		Assert.Equal("测试", page.Infobox[0].Value![0].Text);
		Assert.Equal("首页", page.Lead[0].Text);
		Assert.Equal("测试", page.Lead[0].Hint);
		Assert.Equal("测试", page.Sections[0].Heading);
		Assert.Equal("首页", page.Sections[0].Blocks[0].Subheading);
		Assert.Equal("首页", table.Columns[0].Header);
		Assert.Equal("测试", table.Rows[0].Cells[0][0].Text);
		Assert.Equal("测试", chart.Lines[0].Label);
		Assert.Equal("首页", chart.Tips[0]);
		Assert.Equal("首页", chart.Marks[0].Label);
		Assert.Equal("测试", chart.Marks[0].Tip);
		Assert.Equal("首页", card.Title);
	}

	[Fact]
	public void WhatATextNamesIsLeftAsItIsHeld()
	{
		var page = new CWikiPage(new CWikiAddress(EWikiKind.Country, TestHeld), HomeHeld) { Flag = TestHeld, Picture = TestHeld };
		page.Lead.Add(new CWikiRun(HomeHeld, new CWikiAddress(EWikiKind.Country, HomeHeld), Flag: TestHeld));
		var table = new CWikiTable();
		table.Keys.Add(new System.IComparable[] { TestHeld });
		var section = new CWikiSection("Units");
		section.Blocks.Add(new CWikiBlock { Table = table });
		page.Sections.Add(section);

		CWikiReading.Read(page, Read);

		// An address, a flag's tag, a picture's key and a table's sort keys are looked up by what they hold.
		Assert.Equal(TestHeld, page.Address.Id);
		Assert.Equal(TestHeld, page.Flag);
		Assert.Equal(TestHeld, page.Picture);
		Assert.Equal(HomeHeld, page.Lead[0].Link!.Value.Id);
		Assert.Equal(TestHeld, page.Lead[0].Flag);
		Assert.Equal(TestHeld, table.Keys[0][0]);
	}

	[Fact]
	public void AWesternGameOrATextReadAlreadyIsLeftAlone()
	{
		// Read twice, or read where a word of the localisation was read already and a name beside it was not.
		var page = new CWikiPage(new CWikiAddress(EWikiKind.Country, "GER"), "首页 " + TestHeld);
		page.Lead.Add(CWikiRun.Plain("Küstenflieger"));
		CWikiReading.Read(page, Read);
		CWikiReading.Read(page, Read);
		Assert.Equal("首页 测试", page.Title);
		// A Western name with no pair of two high bytes is not taken for Chinese.
		Assert.Equal("Küstenflieger", page.Lead[0].Text);
	}

	[Fact]
	public void TheWordsAreReadOnlyWhereAReadingIsGiven()
	{
		string Localise(string key) => key == "WIKI_BAR_HOME" ? "CSV HOME " + HomeHeld : key;
		var western = new CWikiWords(Localise);
		var chinese = new CWikiWords(Localise, Read);

		Assert.Equal("CSV HOME " + HomeHeld, western.Text("WIKI_BAR_HOME", "Home"));
		Assert.Equal("CSV HOME 首页", chinese.Text("WIKI_BAR_HOME", "Home"));
		Assert.Equal("Home", chinese.Text("WIKI_BAR_MISSING", "Home"));
		Assert.True(chinese.Has("WIKI_BAR_HOME"));
		Assert.False(chinese.Has("WIKI_BAR_MISSING"));
		Assert.Equal("测试", chinese.Read(TestHeld));
		Assert.Equal(TestHeld, western.Read(TestHeld));
	}

	[Fact]
	public void ALineOfChineseIsCutIntoPiecesBetweenItsCharacters()
	{
		Assert.Equal(new[] { "The ", "Battle ", "of ", "Berlin" }, CWideText.Pieces("The Battle of Berlin"));
		Assert.Equal(new[] { "CSV ", "TITLE ", "测", "试", "文", "章" }, CWideText.Pieces("CSV TITLE 测试文章"));
		// No piece begins with a mark that closes.
		Assert.Equal(new[] { "德", "国，", "法", "国" }, CWideText.Pieces("德国，法国"));
		Assert.Equal(new[] { "a ", " ", "b" }, CWideText.Pieces("a  b"));
		Assert.Empty(CWideText.Pieces(""));
		Assert.True(CWideText.Pieces("中文").SequenceEqual(new[] { "中", "文" }));
	}
}
