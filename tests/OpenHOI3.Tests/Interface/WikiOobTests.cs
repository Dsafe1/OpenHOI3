using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Charts;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A country's order of battle in the Wiki, <c>wiki://oob/GER</c> (<c>docs/mechanics/wiki.md</c>, section 4): its units
/// now as a tree of folds in the browser's order, and its units gone by the headquarters each served under last, with
/// when and how each went - the AI's first-week reshuffle left out.
/// </summary>
public class WikiOobTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"POL" => "Poland",
		"infantry_brigade" => "Infantry",
		"artillery_brigade" => "Artillery",
		"interceptor" => "Interceptor",
		"destroyer" => "Destroyers",
		_ => key,
	};

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	/// <summary>
	/// Germany's army as the browser holds it: a theatre over an army group over a corps of two divisions, a division and
	/// an air wing straight under the theatre, a fleet and a division under nothing - and, with <paramref name="many"/>,
	/// 60 more garrisons under nothing. Its record: units gone in each way, and one merged in the first days. The
	/// filters' tests read it too (<see cref="WikiOobFilterTests"/>).
	/// </summary>
	internal static (CGameState State, CWiki Wiki) Germany(bool many = false)
	{
		var state = new CGameState(new CDate(1939, 9, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(2, "Warszawa", isSea: false) { Owner = Pol, Controller = Pol }, new CProvince(3, "Nordsee", isSea: true) },
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 },
				new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "", Capital = 2 },
			});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		CSubUnitType Type(string key, EUnitBranch branch)
		{
			var type = new CSubUnitType(key, branch);
			type.Stats.Values.Set(CSubUnitType.MaxStrength, CFixedPoint.FromInt(3));
			return type;
		}
		CSubUnitType infantry = Type("infantry_brigade", EUnitBranch.Land), artillery = Type("artillery_brigade", EUnitBranch.Land);
		CSubUnitType interceptor = Type("interceptor", EUnitBranch.Air), destroyer = Type("destroyer", EUnitBranch.Naval);
		CCountry germany = state.Country(Ger)!;
		CUnit Unit(EUnitKind kind, int id, string name, CUnit? parent, params CSubUnitType[] brigades)
		{
			var unit = new CUnit(kind, Ger) { Id = id, Location = 1, Name = name, Parent = parent };
			for (int i = 0; i < brigades.Length; i++)
			{
				var brigade = new CSubUnit(brigades[i]) { Id = id * 10 + i, Unit = unit };
				brigade.Strength = brigade.Stats[CSubUnitType.MaxStrength];
				unit.SubUnits.Add(brigade);
			}
			(parent?.Children ?? germany.Units).Add(unit);
			return unit;
		}
		CUnit okh = Unit(EUnitKind.Theatre, 1, "OKH", null);
		var brauchitsch = new CLeader(101) { Country = Ger, Rank = 4, Type = ELeaderType.Land, Name = "Brauchitsch", Skill = 3, Unit = okh };
		okh.Leader = brauchitsch;
		state.Leaders[brauchitsch.Id] = brauchitsch;
		CUnit nord = Unit(EUnitKind.ArmyGroup, 2, "Heeresgruppe Nord", okh);
		CUnit corps = Unit(EUnitKind.Corps, 3, "I. Armeekorps", nord);
		CUnit first = Unit(EUnitKind.Division, 4, "1. Infanterie-Division", corps, infantry, infantry, infantry, artillery);
		var kempski = new CLeader(104) { Country = Ger, Rank = 1, Type = ELeaderType.Land, Name = "Kempski", Skill = 2, Unit = first };
		first.Leader = kempski;
		state.Leaders[kempski.Id] = kempski;
		Unit(EUnitKind.Division, 5, "2. Infanterie-Division", corps, infantry, infantry, infantry);
		Unit(EUnitKind.Division, 6, "Wachtruppe", okh, infantry);
		Unit(EUnitKind.Air, 7, "Lehrgeschwader", okh, interceptor, interceptor);
		Unit(EUnitKind.Navy, 8, "Kriegsmarine", null, destroyer, destroyer);
		Unit(EUnitKind.Division, 9, "Grenzwacht", null, infantry);
		for (int i = 0; many && i < 60; i++)
		{
			Unit(EUnitKind.Division, 1000 + i, $"Garrison {i}", null, infantry);
		}
		state.Playthrough.Start(state);

		CPlaythrough record = state.Playthrough;
		int Of(string text) => record.Texts.Of(text);
		void Row(string table, long hour, params int[] figures) => record.TableNamed(table)!.Add(hour, figures);
		long start = state.TotalHours;
		long Day(int days) => start + days * CGameState.HoursPerDay;
		int ger = Of("GER");
		// In service at the start: four units under the corps, the theatre and an army group of the south, one under nothing.
		Row("unit_created", start, 20, ger, (int)EUnitKind.Division, 1, Of("infantry_brigade"), Of("10. Infanterie-Division"), 3);
		Row("unit_created", start, 21, ger, (int)EUnitKind.Division, 1, Of("infantry_brigade"), Of("Passing"), 3);
		Row("unit_created", start, 22, ger, (int)EUnitKind.ArmyGroup, 1, Of("ArmyGroup"), Of("Heeresgruppe Süd"), 1);
		Row("unit_created", start, 23, ger, (int)EUnitKind.Division, 1, Of("infantry_brigade"), Of("3. Infanterie-Division"), 22);
		Row("unit_created", start, 24, ger, (int)EUnitKind.Navy, 3, Of("destroyer"), Of("Zerstörerflottille"), 0);
		Row("unit_created", start, 25, ger, (int)EUnitKind.Division, 1, Of("infantry_brigade"), Of("Legion Condor"), 1);
		// The AI's first days: merged on the second, no part of the history.
		Row("unit_removed", Day(2), 21, ger, 1, (int)EUnitRemoval.Merged, 0);
		Row("unit_created", Day(10), 26, ger, (int)EUnitKind.Division, 1, Of("infantry_brigade"), Of("Freikorps"), 0);
		// Each holding a brigade, as a unit does.
		foreach (int unit in new[] { 20, 21, 22, 23, 24, 25 })
		{
			Row("brigade_created", start, unit * 10, unit, ger, Of("infantry_brigade"), Of($"Brigade {unit}"));
		}
		Row("brigade_created", Day(10), 260, 26, ger, Of("infantry_brigade"), Of("Brigade 26"));
		// The AI's fleet of nothing, made and disbanded in an hour: no unit gone.
		Row("unit_created", Day(15), 27, ger, (int)EUnitKind.Navy, 3, Of("Navy"), Of(""), 1);
		Row("unit_removed", Day(15), 27, ger, 3, (int)EUnitRemoval.Disbanded, 0);
		Row("unit_removed", Day(12), 26, ger, 2, (int)EUnitRemoval.CutOff, 0);
		// Lost in an encirclement at Warszawa.
		Row("pocket_started", Day(14), 1, ger, Of("POL"), 0, 2, 3, 1, 10_000, 0, (int)Day(13));
		Row("pocket_unit", Day(20), 1, 20, ger, (int)EUnitRemoval.NoRetreat, (int)Day(20));
		Row("unit_removed", Day(20), 20, ger, 2, (int)EUnitRemoval.NoRetreat, 0);
		// Merged: its brigade went to the 1. Infanterie-Division in the hour it went.
		Row("brigade_moved", Day(30), 230, 23, 4);
		Row("unit_removed", Day(30), 23, ger, 1, (int)EUnitRemoval.Merged, 0);
		Row("unit_removed", Day(40), 22, ger, 1, (int)EUnitRemoval.Disbanded, 0);
		Row("unit_removed", Day(50), 24, ger, 3, (int)EUnitRemoval.Sunk, 0);
		Row("unit_owner", Day(60), 25, ger, Of("POL"));
		return (state, new CWiki(Localise));
	}

	private static CWikiPage Oob(bool many = false)
	{
		(CGameState state, CWiki wiki) = Germany(many);
		return wiki.Page(state, new CWikiAddress(EWikiKind.Oob, "ger"))!;
	}

	[Fact]
	public void The_address_names_a_country_and_the_lead_counts_what_it_has_and_has_lost()
	{
		Assert.Equal(new CWikiAddress(EWikiKind.Oob, "GER"), CWikiAddress.Parse("wiki://oob/GER"));
		Assert.Equal("wiki://oob/GER", new CWikiAddress(EWikiKind.Oob, "GER").ToString());
		CWikiPage page = Oob();
		Assert.Equal("Order of battle of Germany", page.Title);
		Assert.Equal("GER", page.Flag);
		Assert.False(page.HasInfobox);
		Assert.Equal("Germany has three headquarters, four divisions, one fleet and one air wing. "
			+ "Since the start it has lost two divisions and one fleet; three more have been merged, disbanded or handed over.", Says(page.Lead));
		Assert.Equal(new CWikiAddress(EWikiKind.Country, "GER"), page.Lead[0].Link);
		Assert.Equal(new[] { "Current order of battle", "Historical units" }, page.Sections.Select(s => s.Heading));
	}

	[Fact]
	public void The_current_order_of_battle_is_a_tree_then_the_same_as_folds_in_the_browsers_order()
	{
		CWikiSection current = Oob().Sections[0];
		Assert.Equal("Army", current.Blocks[0].Subheading);
		CWikiChart chart = current.Blocks[1].Chart!;
		Assert.Equal(EWikiChartStyle.Tree, chart.Style);
		Assert.NotNull(current.Blocks[1].Hint);
		// The country at the top, its headquarters and its division under nothing under it in the browser's order.
		CWikiTreeNode top = chart.Tree!;
		Assert.Equal(("Germany", 0, 0), (top.Name, top.Key, top.Size));
		Assert.Equal(new CWikiAddress(EWikiKind.Country, "GER"), top.Link);
		Assert.Equal(new[] { "OKH", "Grenzwacht" }, top.Children.Select(c => c.Name));
		Assert.Equal(new[] { "one division" }, top.LeafWords);
		Assert.Equal(new[] { "four divisions", "one air wing" }, top.UnderWords);
		CWikiTreeNode okh = top.Children[0];
		// A theatre's six crosses, as the game's counter marks it; its commander, where it stands, its page.
		Assert.Equal((1, 6, true), (okh.Key, okh.Size, okh.Headquarters));
		Assert.Equal("Brauchitsch", okh.Commander);
		Assert.Equal(new CWikiAddress(EWikiKind.Leader, "101"), okh.CommanderLink);
		Assert.NotEqual("", okh.Rank);
		Assert.Equal(("Berlin", new CWikiAddress(EWikiKind.Province, "1")), (okh.Place, okh.PlaceLink));
		Assert.Equal(new CWikiAddress(EWikiKind.Unit, "1"), okh.Link);
		Assert.Equal(new[] { "Heeresgruppe Nord", "Wachtruppe", "Lehrgeschwader" }, okh.Children.Select(c => c.Name));
		// A division of one brigade and an air wing one cross, a division of more two; a division commands nothing.
		Assert.Equal(new[] { 5, 1, 1 }, okh.Children.Select(c => c.Size));
		CWikiTreeNode corps = okh.Children[0].Children.Single();
		Assert.Equal(3, corps.Size);
		CWikiTreeNode first = corps.Children[0];
		Assert.Equal((2, false, "", "Kempski"), (first.Size, first.Headquarters, first.Place, first.Commander));
		Assert.Equal("1. Infanterie-Division\nDivision: Infantry ×3, Artillery\nStrength 100%, organisation 100", first.Tip);
		Assert.Equal(0, first.Note);

		// Under it, shut, the same as folds: what each division holds and its strength, in the browser's order.
		CWikiFold list = current.Blocks[2].Fold!;
		Assert.Equal(("The army as a list", "four divisions and one air wing", false), (list.Label, list.Count, list.Open));
		CWikiFold okhFold = list.Blocks[0].Fold!;
		Assert.Equal(("OKH", "three divisions and one air wing"), (okhFold.Label, okhFold.Count));
		Assert.Equal("OKH (theatre command), led by Brauchitsch, at Berlin", Says(okhFold.Blocks[0].Paragraph!));
		Assert.Equal(new CWikiAddress(EWikiKind.Unit, "1"), okhFold.Blocks[0].Paragraph![0].Link);
		CWikiFold nord = okhFold.Blocks[1].Fold!;
		Assert.Equal(("Heeresgruppe Nord", "two divisions"), (nord.Label, nord.Count));
		Assert.Equal(new[] { "Wachtruppe (Infantry) — strength 100%, organisation 100", "Lehrgeschwader (Interceptor ×2) — strength 100%, organisation 100" },
			okhFold.Blocks[2].List!.Items.Select(Says));
		CWikiFold corpsFold = nord.Blocks[1].Fold!;
		Assert.True(okhFold.Open && nord.Open && corpsFold.Open);
		var division = corpsFold.Blocks[1].List!.Items[0];
		Assert.Equal("1. Infanterie-Division (Infantry ×3, Artillery), led by Kempski — strength 100%, organisation 100", Says(division));
		Assert.True(division[^1].Muted);
		Assert.Equal(new CWikiAddress(EWikiKind.Leader, "104"), division.Single(run => run.Text == "Kempski").Link);
		Assert.Equal("Grenzwacht (Infantry) — strength 100%, organisation 100", Says(list.Blocks[1].List!.Items.Single()));
		// The fleet under nothing under its own heading.
		Assert.Equal("Navy", current.Blocks[3].Subheading);
		Assert.Equal("Kriegsmarine (Destroyers ×2) — strength 100%, organisation 100", Says(current.Blocks[4].List!.Items.Single()));
		Assert.DoesNotContain(current.Blocks, b => b.Note is not null);
	}

	[Fact]
	public void Each_box_of_the_tree_carries_the_kind_of_unit_it_stands_for()
	{
		CWikiTreeNode top = Oob().Sections[0].Blocks[1].Chart!.Tree!;
		// The country at the top is no unit; a theatre, an army group and a corps are headquarters.
		Assert.Equal(EWikiUnitTint.None, top.Tint);
		CWikiTreeNode okh = top.Children[0];
		Assert.Equal(new[] { EWikiUnitTint.Headquarters, EWikiUnitTint.Land }, top.Children.Select(c => c.Tint));
		Assert.Equal(new[] { EWikiUnitTint.Headquarters, EWikiUnitTint.Land, EWikiUnitTint.Air }, okh.Children.Select(c => c.Tint));
		CWikiTreeNode corps = okh.Children[0].Children.Single();
		Assert.Equal(EWikiUnitTint.Headquarters, corps.Tint);
		Assert.All(corps.Children, division => Assert.Equal(EWikiUnitTint.Land, division.Tint));
		// A fleet, which stands in the tree where a headquarters commands it; an army.
		Assert.Equal(EWikiUnitTint.Naval, CWikiOobPage.Tint(EUnitKind.Navy));
		Assert.Equal(EWikiUnitTint.Headquarters, CWikiOobPage.Tint(EUnitKind.Army));
	}

	[Fact]
	public void A_large_army_stands_its_many_units_as_one_box_and_opens_only_its_topmost_folds()
	{
		CWikiSection current = Oob(many: true).Sections[0];
		CWikiChart chart = current.Blocks[1].Chart!;
		Assert.Equal(new[] { "61 divisions" }, chart.Tree!.LeafWords);
		// The country's 61 divisions under nothing are one box that opens them; the theatre's few are shown as they are.
		var words = new CWikiWords(Localise);
		CWikiChartDrawing shut = CWikiTreeLayout.Lay(chart, words);
		CWikiShape stack = shut.Shapes.Single(s => s.Toggle == CWikiTreeLayout.LeavesKey(0));
		Assert.Equal("Show these units", stack.Tip);
		Assert.DoesNotContain(shut.Shapes, s => s.Text == "Garrison 0");
		CWikiChartDrawing opened = CWikiTreeLayout.Lay(chart, words, key => key == CWikiTreeLayout.LeavesKey(0) ? true : null);
		Assert.Contains(opened.Shapes, s => s.Text == "Garrison 0");
		Assert.True(opened.Width > shut.Width);
		CWikiFold okh = current.Blocks[2].Fold!.Blocks[0].Fold!;
		Assert.True(okh.Open);
		Assert.False(okh.Blocks[1].Fold!.Open);
		CWikiList free = current.Blocks[2].Fold!.Blocks[1].List!;
		Assert.Equal(61, free.Items.Count);
		Assert.Equal(CWikiOobPage.Cap, free.Cap);
	}

	[Fact]
	public void Units_gone_are_grouped_by_their_last_headquarters_each_with_how_it_went()
	{
		CWikiSection history = Oob().Sections[1];
		var folds = history.Blocks.Where(b => b.Fold is not null).Select(b => b.Fold!).ToList();
		// Headquarters in service in the tree's order, then those gone, then those under none by kind.
		Assert.Equal(new[] { "OKH", "I. Armeekorps", "Heeresgruppe Süd", "Divisions under no headquarters", "Fleets" }, folds.Select(f => f.Label));
		Assert.All(folds, f => Assert.True(f.Open));
		Assert.Equal("two units", folds[0].Count);
		Assert.Equal("OKH (theatre command) — still in service", Says(folds[0].Blocks[0].Paragraph!));
		Assert.Equal(new[] { "Heeresgruppe Süd (army group) — disbanded", "Legion Condor — passed to Poland" },
			folds[0].Blocks[1].Timeline!.Entries.Select(e => Says(e.Runs)));
		// Lost in a pocket, linked to it; the AI's first-days merge is not there.
		var lost = folds[1].Blocks[1].Timeline!.Entries.Single();
		Assert.Equal("21 Sep 1939", lost.When);
		Assert.Equal("10. Infanterie-Division — destroyed with no way to retreat in the Warszawa pocket", Says(lost.Runs));
		Assert.Equal(new CWikiAddress(EWikiKind.Pocket, "1"), lost.Runs.Single(run => run.Text == "Warszawa pocket").Link);
		Assert.DoesNotContain(folds.SelectMany(f => f.Blocks).Where(b => b.Timeline is not null).SelectMany(b => b.Timeline!.Entries), e => Says(e.Runs).Contains("Passing"));
		// A headquarters gone says how; a merged unit names what it was merged into.
		Assert.Equal("Heeresgruppe Süd (army group) — itself disbanded on 11 October 1939", Says(folds[2].Blocks[0].Paragraph!));
		var merged = folds[2].Blocks[1].Timeline!.Entries.Single();
		Assert.Equal("3. Infanterie-Division — merged into 1. Infanterie-Division", Says(merged.Runs));
		Assert.Equal(new CWikiAddress(EWikiKind.Unit, "4"), merged.Runs[^1].Link);
		Assert.Equal("Freikorps — cut off and lost at Warszawa", Says(folds[3].Blocks.Single().Timeline!.Entries.Single().Runs));
		Assert.Equal("Zerstörerflottille — sunk at Nordsee", Says(folds[4].Blocks.Single().Timeline!.Entries.Single().Runs));
	}

	[Fact]
	public void The_country_page_links_here_and_search_finds_it()
	{
		(CGameState state, CWiki wiki) = Germany();
		CWikiPage country = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "GER"))!;
		var row = country.Infobox.Single(r => r.Label == "Order of battle");
		Assert.Equal("four divisions", Says(row.Value!));
		Assert.Equal(CWikiOobPage.Address("GER"), row.Value![0].Link);
		Assert.Contains(wiki.Search(state, "order of battle germany"), f => f.Address == CWikiOobPage.Address("GER"));
		// A country with no units and none gone has no such row, and no page in search.
		Assert.DoesNotContain(wiki.Page(state, new CWikiAddress(EWikiKind.Country, "POL"))!.Infobox, r => r.Label == "Order of battle");
		Assert.DoesNotContain(wiki.Search(state, "order of battle poland"), f => f.Address.Kind == EWikiKind.Oob);
	}
}
