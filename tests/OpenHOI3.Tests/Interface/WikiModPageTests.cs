using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenHOI3.Content.Mods;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A mod's own page (<c>docs/mechanics/wiki.md</c>, section 4, <i>A mod's page</i>): what its <c>.mod</c> file says, its
/// readme's first paragraph, its decisions taken - those with a title each a row, those without counted together - and
/// the brigades of its unit types that came into service and were built; and the lists' index linking it.
/// </summary>
public sealed class WikiModPageTests : IDisposable
{
	private static readonly CCountryTag Ger = new("GER");

	private readonly string _folder = Path.Combine(Path.GetTempPath(), "openhoi3-wikimod-" + Guid.NewGuid().ToString("N"));

	public WikiModPageTests()
	{
		Directory.CreateDirectory(Path.Combine(_folder, "units"));
		File.WriteAllText(Path.Combine(_folder, "readme.txt"), "# Test Mod\nA mod of new tanks\nfor the tests.\n\nThe second paragraph is not shown.\n");
		File.WriteAllText(Path.Combine(_folder, "units", "heavy_tank_brigade.txt"), "heavy_tank_brigade = {\n\ttype = land\n}\n");
	}

	public void Dispose() => Directory.Delete(_folder, recursive: true);

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"heavy_tank_brigade" => "Heavy Tanks",
		"tank_decision_title" => "Build the heavy tanks",
		_ => key,
	};

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	private static long Hour(int month, int day) => (long)new CDate(1940, month, day).DayNumber * CGameState.HoursPerDay;

	private CMod Mod() => new("Test Mod", "TestMod.mod", "mod/TestMod.mod", _folder, "mod/TestMod", null, null,
		new[] { "history/units" }, new[] { "Base Mod" });

	/// <summary>
	/// The record from 1 January 1940, read on 1 June: Germany takes the mod's titled decision twice and its untitled one
	/// once, and the base game's decision once; an infantry brigade of the install's there as the record began, and three
	/// heavy tank brigades - a type whose file is in the mod's folder - come into service in March, one of them delivered by
	/// production.
	/// </summary>
	private static CGameState Game()
	{
		var state = new CGameState(new CDate(1940, 1, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger } },
			new[] { new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 } })
		{
			Decisions = new[]
			{
				new CDecision("tank_decision", EDecisionGroup.Political, "mod/TestMod/decisions/tanks.txt", 1),
				new CDecision("tank_bookkeeping", EDecisionGroup.Political, "mod/TestMod/decisions/tanks.txt", 20),
				new CDecision("base_decision", EDecisionGroup.Political, "decisions/base.txt", 1),
			},
		};
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		state.Playthrough.Start(state);
		CPlaythrough record = state.Playthrough;
		int Of(string text) => record.Texts.Of(text);
		int ger = Of("GER");
		// The install's infantry as the record began, on its first day; the mod's tanks after it.
		record.TableNamed("brigade_created")!.Add(Hour(1, 1), 104, 12, ger, Of("infantry_brigade"), Of("1. Infanterie"));
		record.TableNamed("brigade_created")!.Add(Hour(3, 1), 101, 10, ger, Of("heavy_tank_brigade"), Of("1. Schwere Panzer"));
		record.TableNamed("brigade_created")!.Add(Hour(3, 2), 102, 10, ger, Of("heavy_tank_brigade"), Of("2. Schwere Panzer"));
		record.TableNamed("brigade_created")!.Add(Hour(3, 3), 103, 11, ger, Of("heavy_tank_brigade"), Of("3. Schwere Panzer"));
		record.TableNamed("produced")!.Add(Hour(3, 3), ger, Of("heavy_tank_brigade"), 11, 103);
		record.TableNamed("decision")!.Add(Hour(4, 1), ger, Of("tank_decision"));
		record.TableNamed("decision")!.Add(Hour(4, 2), ger, Of("tank_bookkeeping"));
		record.TableNamed("decision")!.Add(Hour(4, 3), ger, Of("tank_decision"));
		record.TableNamed("decision")!.Add(Hour(4, 4), ger, Of("base_decision"));
		state.SetClock(Hour(6, 1));
		return state;
	}

	private CWiki Wiki() => new(Localise) { LaidMods = new[] { Mod() } };

	[Fact]
	public void A_mods_page_says_what_its_file_says_and_what_of_it_the_record_saw()
	{
		CGameState state = Game();
		CWikiPage page = Wiki().Page(state, CWikiAddress.Parse("wiki://mod/Test Mod")!.Value)!;
		Assert.Equal("Test Mod", page.Title);
		Assert.Equal("mod/TestMod.mod", Says(page.Infobox.Single(row => row.Label == "Descriptor").Value!));
		Assert.Equal("mod/TestMod", Says(page.Infobox.Single(row => row.Label == "Folder").Value!));
		Assert.Equal("Base Mod", Says(page.Infobox.Single(row => row.Label == "Depends on").Value!));
		Assert.Equal("1", Says(page.Infobox.Single(row => row.Label == "Folders replaced").Value!));
		// One mod laid: no order to give.
		Assert.DoesNotContain(page.Infobox, row => row.Label == "Laid");

		string lead = Says(page.Lead);
		Assert.StartsWith("Test Mod is a modification laid over the game in this playthrough, replacing one of the install's folders whole.", lead);
		Assert.Contains("two of its decisions were taken three times in all", lead);
		Assert.Contains("three brigades, ships and air groups of its unit types came into service", lead);

		// Its readme's first paragraph, a heading's marks taken off.
		CWikiSection readme = page.Sections.Single(s => s.Heading == "In its own words");
		Assert.Equal("Test Mod\nA mod of new tanks\nfor the tests.", Says(readme.Blocks[0].Paragraph!));

		// Its decisions: the titled one a row, the untitled one counted; the base game's none of them.
		CWikiSection decisions = page.Sections.Single(s => s.Heading == "Its decisions in this playthrough");
		var table = decisions.Blocks.First(b => b.Table is not null).Table!;
		Assert.Equal(new[] { "Build the heavy tanks", "2" }, table.Rows.Single().Cells.Select(Says));
		Assert.Contains(decisions.Blocks, b => b.Paragraph is { } p && Says(p) == "And one decision with no title, taken once in all.");

		// Its unit types: three into service, one of them built; the install's infantry left out.
		var units = page.Sections.Single(s => s.Heading == "Its unit types in this playthrough").Blocks.Single().Table!;
		Assert.Equal(new[] { "Heavy Tanks", "3", "1" }, units.Rows.Single().Cells.Select(Says));
	}

	[Fact]
	public void The_lists_index_links_each_mod_and_a_name_no_mod_has_is_no_page()
	{
		CGameState state = Game();
		CWiki wiki = Wiki();
		CWikiPage lists = wiki.Page(state, CWikiAddress.Parse("wiki://lists")!.Value)!;
		var mods = lists.Sections.Single(s => s.Heading == "Modifications").Blocks.Single().List!.Items.Single();
		Assert.Equal("Test Mod", Says(mods));
		Assert.Equal("wiki://mod/Test Mod", mods[0].Link.ToString());
		// Asked by name in any case; a name no mod has is no page, and the base game lists none.
		Assert.Equal("Test Mod", wiki.Page(state, CWikiAddress.Parse("wiki://mod/test mod")!.Value)!.Title);
		Assert.Null(wiki.Page(state, CWikiAddress.Parse("wiki://mod/Other Mod")!.Value));
		Assert.DoesNotContain(new CWiki(Localise).Page(state, CWikiAddress.Parse("wiki://lists")!.Value)!.Sections, s => s.Heading == "Modifications");
	}
}
