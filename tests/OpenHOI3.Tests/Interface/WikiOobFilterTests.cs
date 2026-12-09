using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Charts;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The order of battle's filters (<c>docs/mechanics/wiki.md</c>, section 4, <i>Filters</i>), read from its address's query
/// over <see cref="WikiOobTests.Germany"/>'s army: nine units in service - a theatre over an army group over a corps of two
/// divisions, a division and an air wing under the theatre, a fleet and a division under nothing - and six gone: a
/// division destroyed in a pocket under the corps, an army group disbanded and a division merged under it, a fleet sunk,
/// a division handed to Poland and one cut off.
/// </summary>
public class WikiOobFilterTests
{
	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	private static CWikiPage Oob(string query, bool many = false)
	{
		(CGameState state, CWiki wiki) = WikiOobTests.Germany(many);
		return wiki.Page(state, CWikiAddress.Parse("wiki://oob/ger" + query)!.Value)!;
	}

	private static CWikiTreeNode Tree(CWikiPage page) => page.Sections[0].Blocks.First(b => b.Chart is not null).Chart!.Tree!;

	private static List<CWikiFold> HistoryFolds(CWikiPage page) =>
		page.Sections.Single(s => s.Heading == "Historical units").Blocks.Where(b => b.Fold is not null).Select(b => b.Fold!).ToList();

	private static CWikiFilterGroup Group(CWikiPage page, string label) => page.Filters!.Groups.Single(g => g.Label == label);

	private static string[] Choices(CWikiFilterGroup group) => group.Options.Select(o => $"{new string('>', o.Depth)}{o.Label} {o.Count}{(o.Chosen ? " *" : "")}").ToArray();

	[Fact]
	public void A_query_is_read_case_aside_and_written_one_way()
	{
		(string id, var values) = CWikiQuery.Split("GER?name=1.%20Panzer&KIND=land&type=");
		Assert.Equal("GER", id);
		Assert.Equal(new[] { ("kind", "land"), ("name", "1. Panzer"), ("type", "") }, values.Select(v => (v.Key, v.Value)));
		// Its keys in order, its values escaped, an empty one left out.
		Assert.Equal("GER?kind=land&name=1.%20Panzer", CWikiQuery.Join(id, values));
		var address = new CWikiAddress(EWikiKind.Oob, "GER?kind=land");
		Assert.Equal("wiki://oob/GER?kind=land&name=a%26b", CWikiQuery.With(address, "name", "a&b").ToString());
		Assert.Equal("wiki://oob/GER", CWikiQuery.With(address, "kind", "").ToString());
		Assert.Equal("wiki://oob/GER", CWikiQuery.Without(address).ToString());
		Assert.Equal(("GER", "a&b"), (CWikiQuery.Split("GER?name=a%26b").Id, CWikiQuery.Split("GER?name=a%26b").Values["name"]));

		// The page's own address is its filters as read, however typed: a kind in lower case, the tag in capitals.
		CWikiPage page = Oob("?KIND=Air");
		Assert.Equal("wiki://oob/GER?kind=air", page.Address.ToString());
		Assert.Equal("Order of battle of Germany", page.Title);
	}

	[Fact]
	public void A_small_order_of_battle_has_no_bar_until_filtered_and_a_large_one_has_it_unfiltered()
	{
		Assert.Null(Oob("").Filters);
		CWikiFilterBar bar = Oob("", many: true).Filters!;
		Assert.Null(bar.Reset);
		Assert.Equal("", bar.Shown);
		Assert.Equal(new[] { "Kind", "Status", "Type", "Under" }, bar.Groups.Select(g => g.Label));
		Assert.Equal(EWikiFilterStyle.Chips, bar.Groups[0].Style);
		Assert.All(bar.Groups, g => Assert.True(g.Options[0].Chosen));
		Assert.Equal(("Name", "name", ""), (bar.SearchLabel, bar.SearchKey, bar.SearchText));
	}

	[Fact]
	public void Kind_leaves_its_units_and_the_headquarters_above_them()
	{
		CWikiPage page = Oob("?kind=air");
		// The wing and the theatre over it; nothing gone was a wing, so no history and no chart of divisions.
		Assert.Equal(new[] { "Current order of battle" }, page.Sections.Select(s => s.Heading));
		CWikiTreeNode top = Tree(page);
		Assert.Equal(new[] { "OKH" }, top.Children.Select(c => c.Name));
		Assert.Equal(new[] { "Lehrgeschwader" }, top.Children[0].Children.Select(c => c.Name));
		Assert.Equal(new[] { "one air wing" }, top.UnderWords);
		Assert.DoesNotContain(page.Sections[0].Blocks, b => b.Subheading == "Navy");
		Assert.Empty(page.Statistics);
		// The lead is the country's, whatever is filtered.
		Assert.StartsWith("Germany has three headquarters, four divisions, one fleet and one air wing.", Says(page.Lead));

		CWikiFilterBar bar = page.Filters!;
		Assert.Equal("1 of 9 units in service and 0 of 6 gone shown", bar.Shown);
		Assert.Equal(new CWikiAddress(EWikiKind.Oob, "GER"), bar.Reset);
		// Each kind counted with the other filters as they are: headquarters are the army's.
		Assert.Equal(new[] { "All 15", "Land 12", "Naval 2", "Air 1 *" }, Choices(Group(page, "Kind")));
		Assert.Equal("wiki://oob/GER?kind=naval", Group(page, "Kind").Options[2].Address.ToString());
		Assert.Equal("wiki://oob/GER", Group(page, "Kind").Options[0].Address.ToString());
		Assert.Equal("wiki://oob/GER?kind=air&name=x%20y", bar.Searched("x y").ToString());
		Assert.Equal("Filtered - Kind: Air. 1 of 9 units in service and 0 of 6 gone shown.", bar.Summary(new CWikiWords(k => k)));
	}

	[Fact]
	public void Status_leaves_the_units_gone_by_how_they_went_and_their_folds_alone()
	{
		CWikiPage page = Oob("?kind=land&status=gone");
		// Nothing in service; the fleet's fold is gone with the fleet.
		Assert.Equal(new[] { "Historical units" }, page.Sections.Select(s => s.Heading));
		Assert.Equal(new[] { "OKH", "I. Armeekorps", "Heeresgruppe Süd", "Divisions under no headquarters" }, HistoryFolds(page).Select(f => f.Label));
		Assert.Equal("0 of 9 units in service and 5 of 6 gone shown", page.Filters!.Shown);
		Assert.Equal(new[] { "All 12", "In service 7", "Gone 5 *", ">Destroyed 2", ">Lost at sea 0", ">Lost with its country 0", ">Merged or disbanded 2", ">Handed over 1" },
			Choices(Group(page, "Status")));
		// Where its divisions went, of those the filters leave, and saying so.
		CWikiBlock flow = page.Statistics.Single().Blocks.Single();
		Assert.Equal("Of the divisions the filters above leave.", flow.Note);
		Assert.Equal(4, flow.Chart!.Flows.Sum(f => f.Value));

		CWikiPage destroyed = Oob("?status=destroyed");
		Assert.Equal(new[] { "I. Armeekorps", "Divisions under no headquarters" }, HistoryFolds(destroyed).Select(f => f.Label));
		Assert.Equal(new[] { "Freikorps — cut off and lost at Warszawa" },
			HistoryFolds(destroyed)[1].Blocks.Single().Timeline!.Entries.Select(e => Says(e.Runs)));
		Assert.Equal(new[] { "Zerstörerflottille" }, HistoryFolds(Oob("?status=sea")).Single().Blocks.Single().Timeline!.Entries.Select(e => e.Runs[0].Text));
	}

	[Fact]
	public void Type_leaves_the_units_that_hold_it_and_lists_every_type_the_others_leave()
	{
		CWikiPage page = Oob("?type=artillery_brigade");
		CWikiTreeNode top = Tree(page);
		Assert.Equal(new[] { "OKH" }, top.Children.Select(c => c.Name));
		CWikiTreeNode corps = top.Children[0].Children.Single().Children.Single();
		Assert.Equal(new[] { "1. Infanterie-Division" }, corps.Children.Select(c => c.Name));
		Assert.DoesNotContain(page.Sections, s => s.Heading == "Historical units");
		// The types by their names in the game's words, each counted: a headquarters' own brigade is none of them; a unit
		// gone counts every type it held.
		Assert.Equal(new[] { "All 15", "Artillery 1 *", "Destroyers 1", "Infantry 9", "Interceptor 1" }, Choices(Group(page, "Type")));
		Assert.Equal("wiki://oob/GER?type=infantry_brigade", Group(page, "Type").Options[3].Address.ToString());
	}

	[Fact]
	public void Under_leaves_what_a_headquarters_commands_or_commanded_last_the_gone_ones_too()
	{
		CWikiPage page = Oob("?under=2");
		CWikiTreeNode okh = Tree(page).Children.Single();
		Assert.Equal(new[] { "Heeresgruppe Nord" }, okh.Children.Select(c => c.Name));
		Assert.Equal(new[] { "1. Infanterie-Division", "2. Infanterie-Division" }, okh.Children[0].Children.Single().Children.Select(c => c.Name));
		Assert.Equal(new[] { "I. Armeekorps" }, HistoryFolds(page).Select(f => f.Label));
		// The headquarters in the tree's order, a step in a level, each followed by those gone that served under it last.
		Assert.Equal(new[] { "All 15", "OKH 10", ">Heeresgruppe Nord 4 *", ">>I. Armeekorps 3", ">Heeresgruppe Süd 1" }, Choices(Group(page, "Under")));

		// A headquarters gone: what served under it last.
		CWikiPage sud = Oob("?under=22");
		Assert.Equal(new[] { "Historical units" }, sud.Sections.Select(s => s.Heading));
		Assert.Equal(new[] { "Heeresgruppe Süd" }, HistoryFolds(sud).Select(f => f.Label));
		Assert.Equal("Heeresgruppe Süd (army group) — itself disbanded on 11 October 1939", Says(HistoryFolds(sud)[0].Blocks[0].Paragraph!));
	}

	[Fact]
	public void Name_finds_a_unit_or_its_commander_case_and_accents_aside_and_filters_combine()
	{
		CWikiPage kempski = Oob("?name=KEMPSKI");
		Assert.Equal(new[] { "1. Infanterie-Division" }, Tree(kempski).Children.Single().Children.Single().Children.Single().Children.Select(c => c.Name));
		Assert.Equal("1 of 9 units in service and 0 of 6 gone shown", kempski.Filters!.Shown);
		Assert.Equal("KEMPSKI", kempski.Filters.SearchText);

		CWikiPage sud = Oob("?name=sud");
		Assert.Equal(new[] { "Historical units" }, sud.Sections.Select(s => s.Heading));
		Assert.Equal(new[] { "Heeresgruppe Süd (army group) — disbanded" }, HistoryFolds(sud).Single().Blocks[1].Timeline!.Entries.Select(e => Says(e.Runs)));

		CWikiPage both = Oob("?kind=land&name=infanterie");
		Assert.Equal("2 of 9 units in service and 2 of 6 gone shown", both.Filters!.Shown);
		Assert.Equal(new[] { "I. Armeekorps", "Heeresgruppe Süd" }, HistoryFolds(both).Select(f => f.Label));
		Assert.Equal(new[] { "All 4", "Land 4 *", "Naval 0", "Air 0" }, Choices(Group(both, "Kind")));
	}

	[Fact]
	public void Units_that_share_an_id_are_told_apart()
	{
		// Carrier air groups of one id, as BlackICE's may be: the one whose commander is searched for shows alone.
		(CGameState state, CWiki wiki) = WikiOobTests.Germany();
		CCountry germany = state.Country(new CCountryTag("GER"))!;
		foreach ((int leaderId, string commander) in new[] { (105, "Echols"), (106, "Born") })
		{
			var group = new CUnit(EUnitKind.Air, germany.Tag) { Id = 50, Location = 1, Name = "2nd CAG" };
			var leader = new CLeader(leaderId) { Country = germany.Tag, Rank = 1, Type = ELeaderType.Air, Name = commander, Skill = 1, Unit = group };
			group.Leader = leader;
			state.Leaders[leaderId] = leader;
			germany.Units.Add(group);
		}
		CWikiPage page = wiki.Page(state, CWikiAddress.Parse("wiki://oob/GER?name=echols")!.Value)!;
		CWikiBlock air = page.Sections[0].Blocks.SkipWhile(b => b.Subheading != "Air force").Skip(1).First();
		Assert.Equal(new[] { "2nd CAG, led by Echols" }, air.List!.Items.Select(Says));
	}

	[Fact]
	public void Filters_that_leave_nothing_say_so_and_what_cannot_be_read_is_told()
	{
		CWikiPage none = Oob("?name=zzz");
		Assert.Equal("No unit is left by these filters.", Says(none.Sections.Single().Blocks.Single().Paragraph!));
		Assert.Equal("", none.Sections.Single().Heading);
		Assert.Empty(none.Statistics);
		Assert.Equal("0 of 9 units in service and 0 of 6 gone shown", none.Filters!.Shown);

		// A choice no filter offers and a filter the page has not: left out and told, the page shown whole.
		CWikiPage wrong = Oob("?kind=sea&colour=red");
		Assert.Equal("wiki://oob/GER", wrong.Address.ToString());
		Assert.Equal(new[] { "Current order of battle", "Historical units" }, wrong.Sections.Select(s => s.Heading));
		Assert.Equal(new[] { "“colour” is no filter of this page, and is left out; its filters: kind, status, type, under, name.", "“sea” is no choice of kind, and is left out." },
			wrong.Filters!.Faults);
		Assert.Null(wrong.Filters.Reset);
	}
}
