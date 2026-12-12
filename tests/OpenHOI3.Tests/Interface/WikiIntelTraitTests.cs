using System;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Settings;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A trait's commanders under the rule on the Wiki's intelligence (<c>docs/mechanics/wiki.md</c>, section 10): a foreign
/// commander's trait earned in play is not his to the reader until the day his country's records are known to, on the
/// trait's page, the index of traits, the trait's category and his own page; one his history gave him, and the reader's
/// own side's, are.
/// </summary>
public sealed class WikiIntelTraitTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Sov = new("SOV");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"SOV" => "Soviet Union",
		"desert_fox" => "Desert Fox",
		_ => key,
	};

	/// <summary>
	/// 1 March 1941, the record begun on 1 January 1940: Rommel (Germany) and Zhukov (the Soviet Union) earned Desert Fox on
	/// 1 June 1940, Koniev had it from his history; the Soviet records known, with no spies, a year back - to 1 March 1940.
	/// </summary>
	private static (CGameState State, CWiki Wiki) World(EWikiIntelRule rule)
	{
		var state = new CGameState(new CDate(1940, 1, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(2, "Moscow", isSea: false) { Owner = Sov, Controller = Sov },
			},
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1, Faction = "axis" },
				new CCountry { Tag = Sov, Name = "Soviet Union", DefinitionFile = "", Capital = 2, Faction = "comintern" },
			})
		{
			Traits = new[] { new CTrait("desert_fox") },
		};
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		state.GamePlay.WikiIntel = rule;
		state.FogOfWar = true;
		state.SpyCheat = false;
		state.Playthrough.Start(state);
		CTrait fox = state.Traits[0];
		foreach ((int id, CCountryTag tag, string name) in new[] { (501, Ger, "Rommel"), (502, Sov, "Zhukov"), (503, Sov, "Koniev") })
		{
			var leader = new CLeader(id) { Country = tag, Rank = 2, Type = ELeaderType.Land, Name = name, Skill = 4 };
			leader.Traits.Add(fox);
			state.Leaders[id] = leader;
		}
		CPlaythrough record = state.Playthrough;
		long earned = (long)new CDate(1940, 6, 1).DayNumber * CGameState.HoursPerDay;
		record.TableNamed("leader_trait")!.Add(earned, 501, record.Texts.Of("desert_fox"));
		record.TableNamed("leader_trait")!.Add(earned, 502, record.Texts.Of("desert_fox"));
		state.SetClock((long)new CDate(1941, 3, 1).DayNumber * CGameState.HoursPerDay);
		return (state, new CWiki(Localise));
	}

	private static string Says(CWikiPage page, CWikiWords w) => string.Join("\n", CWikiPageText.Lines(page, w).Select(l => l.Line));

	[Fact]
	public void A_foreign_trait_earned_after_what_is_known_of_his_country_is_left_out_of_every_list_of_it()
	{
		(CGameState state, CWiki wiki) = World(EWikiIntelRule.Discovery);
		var address = new CWikiAddress(EWikiKind.Trait, "desert_fox");

		// Read by Germany: Rommel's, earned and dated, and Koniev's from his history; Zhukov's earning is not known yet.
		CWikiPage trait = wiki.Page(state, address, "GER")!;
		string text = Says(trait, wiki.Words);
		Assert.Contains("Rommel", text, StringComparison.Ordinal);
		Assert.Contains("Koniev", text, StringComparison.Ordinal);
		Assert.DoesNotContain("Zhukov", text, StringComparison.Ordinal);
		Assert.Contains(trait.Infobox, row => row.Label == "Earned in play" && string.Concat(row.Value!.Select(x => x.Text)) == "1");

		// The trait's category, as its page links it.
		CWikiPage category = wiki.Page(state, new CWikiAddress(EWikiKind.Category, CWikiTraitPage.CategoryKey("desert_fox")), "GER")!;
		string members = Says(category, wiki.Words);
		Assert.Contains("Koniev", members, StringComparison.Ordinal);
		Assert.DoesNotContain("Zhukov", members, StringComparison.Ordinal);

		// Zhukov's own page, which the reader may open: no Desert Fox among his traits yet.
		CWikiPage zhukov = wiki.Page(state, new CWikiAddress(EWikiKind.Leader, "502"), "GER")!;
		Assert.DoesNotContain(zhukov.Infobox, row => row.Label == "Traits");

		// The index of traits counts two commanders holding it and one earning.
		CWikiPage index = wiki.Page(state, new CWikiAddress(EWikiKind.Traits, ""), "GER")!;
		Assert.Contains(index.Sections.SelectMany(s => s.Blocks).Select(b => b.Table).OfType<CWikiTable>().SelectMany(t => t.Keys),
			keys => Equals(keys[4], 2) && Equals(keys[5], 1));

		// Nobody's country, the whole record: all three, both earnings.
		CWikiPage open = wiki.Page(state, address, "")!;
		Assert.Contains("Zhukov", Says(open, wiki.Words), StringComparison.Ordinal);
		Assert.Contains(open.Infobox, row => row.Label == "Earned in play" && string.Concat(row.Value!.Select(x => x.Text)) == "2");
	}

	[Fact]
	public void Under_the_rule_open_the_trait_lists_are_whole()
	{
		(CGameState state, CWiki wiki) = World(EWikiIntelRule.Open);
		CWikiPage trait = wiki.Page(state, new CWikiAddress(EWikiKind.Trait, "desert_fox"), "GER")!;
		Assert.Contains("Zhukov", Says(trait, wiki.Words), StringComparison.Ordinal);
		Assert.Contains(wiki.Page(state, new CWikiAddress(EWikiKind.Leader, "502"), "GER")!.Infobox, row => row.Label == "Traits");
	}
}
