using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Mods;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The Wiki's page about itself (<c>docs/mechanics/wiki.md</c>, section 4, <i>About the Wiki</i>): <c>wiki://special</c>,
/// how to use it first, the software it was told of and nothing it was not, the mods in their order as their <c>.mod</c> files give them, and the
/// credits with the forum a web link; found by search.
/// </summary>
public sealed class WikiSpecialPageTests
{
	private static readonly CCountryTag Ger = new("GER");

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	private static CGameState Game()
	{
		var state = new CGameState(new CDate(1940, 1, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger } },
			new[] { new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 } });
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		state.Playthrough.Start(state);
		return state;
	}

	private static CMod Mod(string name, string file, string? engine = null) =>
		new(name, file + ".mod", "mod/" + file + ".mod", null, "mod/" + file, null, null, Array.Empty<string>(), Array.Empty<string>(), engine);

	private static List<string> Row(CWikiTable table, int row) => table.Rows[row].Cells.Select(Says).ToList();

	[Fact]
	public void Its_address_needs_no_id()
	{
		Assert.Equal(CWikiSpecialPage.Address, CWikiAddress.Parse("wiki://special"));
		Assert.Equal(CWikiSpecialPage.Address, CWikiAddress.Parse("Special"));
		Assert.Equal("wiki://special", CWikiSpecialPage.Address.ToString());
	}

	[Fact]
	public void It_names_the_software_it_was_told_of_the_mods_in_order_and_who_built_it()
	{
		CGameState state = Game();
		var wiki = new CWiki(key => key)
		{
			LaidMods = new[] { Mod("BlackICE GitHub", "BlackICE", engine: "openhoi3-0.9"), Mod("Base Mod", "BaseMod") },
			EngineFacts = new CWikiEngineFacts("openhoi3-0.9.1", "FBB3-AB63", 1234, "4.7.1.stable.mono.official", "LuaJIT 2.1 (interpreter)"),
		};
		CWikiPage page = wiki.Page(state, CWikiAddress.Parse("wiki://special")!.Value)!;
		Assert.Equal("About the Wiki", page.Title);
		// No line under the title; the lead says what the Wiki is for, ending "Create your own story."
		Assert.Empty(page.From);
		string lead = string.Concat(page.Lead.Select(run => run.Text));
		Assert.StartsWith("This wiki is a tool that lets you fully immerse yourself", lead);
		Assert.EndsWith("\n\nCreate your own story.", lead);
		Assert.Equal(new[] { "How to use the Wiki", "Version", "Modifications", "URL commands", "Credits" }, page.Sections.Select(s => s.Heading));

		// First how to use it: a list, each item its name in bold and what it says.
		List<List<CWikiRun>> howTo = page.Sections[0].Blocks.Single().List!.Items;
		Assert.Equal(new[] { "Alt+Click.", "Tabs.", "The window.", "Your notes." }, howTo.Select(item => item[0].Text));
		Assert.All(howTo, item => Assert.True(item[0].Bold));
		Assert.StartsWith("Alt+Click. Hold Alt and click something in the game to open its page here", Says(howTo[0]));
		Assert.Contains("Ctrl+Click a link, or click it with the middle button, to open it in a new tab", Says(howTo[1]));
		Assert.Contains("Tabs are not saved with the game.", Says(howTo[1]));
		Assert.Contains("resize", Says(howTo[2]));
		Assert.Contains("New article", Says(howTo[3]));
		Assert.Contains("Talk tab", Says(howTo[3]));

		CWikiTable version = page.Sections[1].Blocks.Single().Table!;
		Assert.Equal(new[] { "OpenHOI3", "openhoi3-0.9.1" }, Row(version, 0));
		Assert.Equal(new[] { "Play checksum", "FBB3-AB63" }, Row(version, 1));
		Assert.Equal(new[] { "Godot Engine", "4.7.1.stable.mono.official" }, Row(version, 2));
		Assert.Equal(new[] { "Lua, for the game's scripts", "LuaJIT 2.1 (interpreter)" }, Row(version, 3));
		Assert.Equal("Hearts of Iron III: Their Finest Hour", Row(version, 4)[0]);
		Assert.StartsWith("HoI3 v4.02 (", Row(version, 4)[1]);
		Assert.Equal(new[] { "Rules", "Enhanced, with every fix" }, Row(version, 5));

		// The table alone: its first column, "Order", says which mod a file is looked for in first.
		CWikiTable mods = page.Sections[2].Blocks.Single().Table!;
		Assert.Equal(new[] { "Order", "Name", "Descriptor", "Folder", "Made for engine" }, mods.Columns.Select(c => c.Header));
		Assert.Equal(new[] { "1", "BlackICE GitHub", "mod/BlackICE.mod", "mod/BlackICE", "openhoi3-0.9" }, Row(mods, 0));
		Assert.Equal(new[] { "2", "Base Mod", "mod/BaseMod.mod", "mod/BaseMod", "" }, Row(mods, 1));
		Assert.Equal(new CWikiAddress(EWikiKind.Mod, "BlackICE GitHub"), mods.Rows[0].Cells[1].Single().Link);

		// Every URL command under its name, its parameters in a table, and its example a link that runs it.
		CWikiSection commands = page.Sections[3];
		Assert.Equal(CWikiCommands.All.Select(c => c.Name), commands.Blocks.Where(b => b.Subheading is not null).Select(b => b.Subheading));
		Assert.Equal(CWikiCommands.All.Count, commands.Blocks.Count(b => b.Table is not null));
		Assert.Equal(new[] { "page (needed)", "n", "caption", "sort", "desc" },
			commands.Blocks.First(b => b.Table is not null && b.Table.Rows.Count == 5).Table!.Rows.Select(row => Says(row.Cells[0])));
		Assert.Contains(commands.Blocks, b => b.Paragraph is { } p && Says(p) == "Written wiki://export/chart?page=…&n=…");
		CWikiAddress[] examples = commands.Blocks.Where(b => b.Paragraph is not null).SelectMany(b => b.Paragraph!)
			.Where(run => run.Link is { Kind: EWikiKind.Export }).Select(run => run.Link!.Value).ToArray();
		Assert.Equal(CWikiCommands.All.Select(c => c.Example), examples.Select(a => a.ToString()));

		List<CWikiRun> credits = page.Sections[4].Blocks.Single().Paragraph!;
		Assert.Equal("The Wiki was built by the BlackICE team. Problems with it can be reported on the BlackICE forum.", Says(credits));
		CWikiRun forum = credits.Single(r => r.Url is not null);
		Assert.Equal("the BlackICE forum", forum.Text);
		Assert.Equal("https://forum.paradoxplaza.com/forum/forums/blackice.467/", forum.Url);

		Assert.Contains(wiki.Search(state, "about the wiki"), f => f.Address == CWikiSpecialPage.Address);
		Assert.Contains(wiki.Search(state, "special:version"), f => f.Address == CWikiSpecialPage.Address);
	}

	[Fact]
	public void What_it_was_not_told_is_left_out_and_the_base_game_has_no_mods()
	{
		CGameState state = Game();
		CWikiPage page = new CWiki(key => key).Page(state, CWikiSpecialPage.Address)!;
		CWikiTable version = page.Sections[1].Blocks.Single().Table!;
		Assert.Equal(new[] { "Rules" }, version.Rows.Select(r => Says(r.Cells[0])));
		Assert.Equal("None: the game is played as installed.", Says(page.Sections[2].Blocks.Single().Paragraph!));
		// An engine run from its sources names no version, and says so.
		CWikiPage sources = new CWiki(key => key) { EngineFacts = new CWikiEngineFacts(EngineVersion: "") }.Page(state, CWikiSpecialPage.Address)!;
		Assert.Equal(new[] { "OpenHOI3", "Run from its sources" }, Row(sources.Sections[1].Blocks.Single().Table!, 0));
	}

	[Fact]
	public void Only_an_http_or_https_address_opens_in_the_browser()
	{
		Assert.True(CWikiRun.IsWebAddress("https://forum.paradoxplaza.com/forum/forums/blackice.467/"));
		Assert.True(CWikiRun.IsWebAddress("http://example.com/"));
		Assert.False(CWikiRun.IsWebAddress("file:///etc/passwd"));
		Assert.False(CWikiRun.IsWebAddress("javascript:alert(1)"));
		Assert.False(CWikiRun.IsWebAddress("forum.paradoxplaza.com"));
		Assert.False(CWikiRun.IsWebAddress(null));
	}
}
