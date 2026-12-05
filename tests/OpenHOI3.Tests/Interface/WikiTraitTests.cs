using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A trait's page, <c>wiki://trait/desert_fox</c>, and their index, <c>wiki://traits</c> (<c>docs/mechanics/wiki.md</c>,
/// section 4): what it does in the tooltip's words, how a battle earns it in words, who has it, when it was earned; the
/// links to it from a leader's page and his country's commanders; search, and the category of those with it.
/// </summary>
public class WikiTraitTests
{
	private static readonly CCountryTag Ger = new("GER");

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	private static CTrait Trait(string key, bool land, bool sea, bool air, params CTraitEffect[] effects)
	{
		var trait = new CTrait(key) { AllowedLand = land, AllowedSea = sea, AllowedAir = air };
		trait.Effects.AddRange(effects);
		return trait;
	}

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"desert_fox" => "Desert Fox",
		"old_guard" => "Old Guard",
		"bad_general" => "Meddling General",
		"trickster" => "Trickster",
		"desert" => "Desert",
		"woods" => "Woods",
		"forest" => "Forest",
		"TRAIT_TERRAIN_ATTACK" => "Attack bonus in terrain §Y$TYPE$§!",
		"TRAIT_XP_GAIN" => "Experience Gain",
		"TRAIT_SURPRISE_CHANCE" => "Surprise Chance",
		"BM_LACK_OF_SUPPLIES" => "Lack of Supplies",
		"BM_RADIO" => "Radio",
		"BM_ENCIRCLEMENT_PENALTY" => "Encirclement Penalty",
		"LAND_RANK1" => "Maj. General",
		_ => key,
	};

	private static (CGameState State, CWiki Wiki, CLeader Rommel) World()
	{
		CTrait fox = Trait("desert_fox", true, false, false,
			new CTraitEffect(ETraitEffect.TerrainAttack, CFixedPoint.Parse("0.1"), "desert"),
			new CTraitEffect(ETraitEffect.TerrainDefence, CFixedPoint.Parse("0.1"), "desert"));
		CTrait guard = Trait("old_guard", true, true, true, new CTraitEffect(ETraitEffect.XpGain, CFixedPoint.Parse("-0.5"), ""));
		CTrait bad = Trait("bad_general", true, false, false);
		CTrait trickster = Trait("trickster", true, true, false, new CTraitEffect(ETraitEffect.SurpriseChance, CFixedPoint.Parse("0.07"), ""));
		// BlackICE's way of writing a trickster's: one of three modifiers, and no commander with either of two traits.
		var tricks = new CCombatCondition(ECombatCondition.All);
		var any = new CCombatCondition(ECombatCondition.Any);
		any.Children.Add(new CCombatCondition(ECombatCondition.HasCombatModifier, name: "BM_LACK_OF_SUPPLIES"));
		any.Children.Add(new CCombatCondition(ECombatCondition.None) { Children = { new CCombatCondition(ECombatCondition.HasCombatModifier, name: "BM_RADIO") } });
		any.Children.Add(new CCombatCondition(ECombatCondition.HasCombatModifier, name: "BM_ENCIRCLEMENT_PENALTY"));
		var not = new CCombatCondition(ECombatCondition.None);
		var either = new CCombatCondition(ECombatCondition.Any);
		either.Children.Add(new CCombatCondition(ECombatCondition.Trait, name: "old_guard"));
		either.Children.Add(new CCombatCondition(ECombatCondition.Trait, name: "bad_general"));
		not.Children.Add(either);
		tricks.Children.Add(any);
		tricks.Children.Add(not);
		var woods = new CCombatCondition(ECombatCondition.All);
		var ground = new CCombatCondition(ECombatCondition.Any);
		ground.Children.Add(new CCombatCondition(ECombatCondition.Terrain, name: "desert"));
		ground.Children.Add(new CCombatCondition(ECombatCondition.IsAttacker, wanted: false));
		ground.Children.Add(new CCombatCondition(ECombatCondition.Terrain, name: "woods"));
		woods.Children.Add(ground);
		var gainable = new CGainableTraits(new List<CGainableTrait>
		{
			new(ECombatKind.Land, fox) { HoursRequired = 710, Condition = woods },
			new(ECombatKind.Land, trickster) { HoursRequired = 1875, Condition = tricks },
			new(ECombatKind.Naval, trickster) { HoursRequired = 375 },
		});
		var state = new CGameState(new CDate(1936, 1, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Tobruk", isSea: false) { Owner = Ger, Controller = Ger } },
			new[] { new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 } })
		{
			Traits = new[] { guard, fox, bad, trickster },
			GainableTraits = gainable,
		};
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		CCountry germany = state.Country(Ger)!;
		CLeader Leader(int id, string name, int skill, params CTrait[] traits)
		{
			var leader = new CLeader(id) { Name = name, Country = Ger, Type = ELeaderType.Land, Rank = 1, Skill = skill, MaxSkill = 9 };
			leader.Traits.AddRange(traits);
			state.Leaders[id] = leader;
			germany.ActiveLeaders.Add(leader);
			return leader;
		}
		CLeader rommel = Leader(1, "Rommel", 4, guard);
		Leader(2, "Guderian", 5, guard, trickster);
		state.Playthrough.Start(state);
		// Rommel earns the Desert Fox on the first day: the record tells it at the day's turn.
		CDate before = state.Date;
		rommel.Traits.Add(fox);
		for (int hour = 0; hour < CGameState.HoursPerDay; hour++)
		{
			state.AdvanceOneHour();
		}
		state.Playthrough.RunHour(state, before);
		return (state, new CWiki(Localise), rommel);
	}

	[Fact]
	public void A_traits_page_says_what_it_does_how_a_battle_earns_it_who_has_it_and_when_it_was_earned()
	{
		(CGameState state, CWiki wiki, _) = World();
		CWikiPage page = wiki.Page(state, CWikiTraitPage.Address("desert_fox"))!;
		Assert.Equal("Desert Fox", page.Title);
		Assert.Equal("Army", Says(page.Infobox.Single(r => r.Label == "Services").Value!));
		Assert.Equal("Land battles (710 hours)", Says(page.Infobox.Single(r => r.Label == "Earned in battle").Value!));
		Assert.Equal(new CWikiAddress(EWikiKind.Category, "traits-desert_fox"), page.Infobox.Single(r => r.Label == "Commanders with it").Value!.Single().Link);
		Assert.Equal("Desert Fox is a trait of army commanders. A commander earns it in land battles. One commander has it now, and it has been earned once since 1 January 1936.",
			Says(page.Lead));

		// The tooltip's words, without its colours; terrain defence, which the game leaves unlabelled, labelled.
		CWikiSection effects = page.Sections.Single(s => s.Heading == "Effects");
		Assert.Equal(new[] { "Attack bonus in terrain Desert +10%", "Defence bonus in terrain Desert +10%" }, effects.Blocks[0].List!.Items.Select(Says));

		// The terrains of a group told once, wherever they stand in it.
		CWikiSection earning = page.Sections.Single(s => s.Heading == "Earned in battle");
		Assert.Equal("In land battles: 710 hours fought in desert or woods or defending.", Says(earning.Blocks[0].Paragraph!));

		CWikiTable holders = page.Sections.Single(s => s.Heading == "Commanders with it").Blocks.Single().Table!;
		Assert.True(holders.Sortable);
		Assert.Equal(new[] { "Commander", "Country", "Rank", "Skill", "Earned" }, holders.Columns.Select(c => c.Header));
		Assert.Equal("Rommel", Says(holders.Rows.Single().Cells[0]));
		Assert.Equal("2 Jan 1936", Says(holders.Rows.Single().Cells[4]));

		CWikiFold year = page.Sections.Single(s => s.Heading == "Earned since 1 January 1936").Blocks.Single().Fold!;
		Assert.Equal("1936", year.Label);
		CWikiEntry entry = year.Blocks.Single().Timeline!.Entries.Single();
		Assert.Equal("2 January", entry.When);
		Assert.Equal("Germany: Rommel", Says(entry.Runs));
		Assert.Equal(new CWikiAddress(EWikiKind.Leader, "1"), entry.Runs.Last().Link);
	}

	[Fact]
	public void A_condition_is_told_as_what_it_asks_a_not_turning_each_test_it_holds()
	{
		(CGameState state, CWiki wiki, _) = World();
		CWikiPage page = wiki.Page(state, CWikiTraitPage.Address("trickster"))!;
		Assert.Equal("Trickster is a trait of army and navy commanders. A commander earns it in land battles or naval battles. One commander has it now.", Says(page.Lead));
		CWikiList earned = page.Sections.Single(s => s.Heading == "Earned in battle").Blocks[0].List!;
		Assert.Equal(new[]
		{
			"In land battles: 1,875 hours fought with “Lack of Supplies” or “Encirclement Penalty” or without “Radio” and under no commander with Old Guard or Meddling General.",
			"In naval battles: 375 hours fought.",
		}, earned.Items.Select(Says));
		// The traits a condition names are links to their pages.
		Assert.Contains(earned.Items[0], r => r.Link == CWikiTraitPage.Address("bad_general"));

		// A trait no battle earns says so, and has no section of earning.
		CWikiPage guard = wiki.Page(state, CWikiTraitPage.Address("old_guard"))!;
		Assert.Contains("No battle earns it", Says(guard.Lead));
		Assert.Equal("No", Says(guard.Infobox.Single(r => r.Label == "Earned in battle").Value!));
		Assert.DoesNotContain(guard.Sections, s => s.Heading == "Earned in battle");
		// Both have it, of one service: no column of services.
		CWikiTable holders = guard.Sections.Single(s => s.Heading == "Commanders with it").Blocks.Single().Table!;
		Assert.Equal(new[] { "Guderian", "Rommel" }, holders.Rows.Select(r => Says(r.Cells[0])));
		Assert.DoesNotContain(holders.Columns, c => c.Header == "Service");
	}

	[Fact]
	public void The_index_lists_every_trait_in_the_files_order_and_a_leaders_traits_are_links()
	{
		(CGameState state, CWiki wiki, _) = World();
		Assert.Equal(CWikiTraitsPage.Address, CWikiAddress.Parse("wiki://traits"));
		CWikiPage index = wiki.Page(state, CWikiTraitsPage.Address)!;
		Assert.Equal("Traits of commanders", index.Title);
		CWikiTable table = index.Sections.Single().Blocks.Single().Table!;
		Assert.Equal(new[] { "Old Guard", "Desert Fox", "Meddling General", "Trickster" }, table.Rows.Select(r => Says(r.Cells[0])));
		Assert.Equal(table.Rows.Count, table.Keys.Count);
		Assert.Equal("All", Says(table.Rows[0].Cells[1]));
		Assert.Equal("Land battles (1,875 hours)\nNaval battles (375 hours)", Says(table.Rows[3].Cells[2]));
		Assert.Equal("2", Says(table.Rows[0].Cells[4]));
		Assert.Contains("The game knows four traits a commander may have: two earned in battle", Says(index.Lead));

		// The leader's page and his country's commanders link each of his traits.
		CWikiPage rommel = wiki.Page(state, new CWikiAddress(EWikiKind.Leader, "1"))!;
		List<CWikiRun> traits = rommel.Infobox.Single(r => r.Label == "Traits").Value!;
		Assert.Equal("Old Guard\nDesert Fox", Says(traits));
		Assert.Equal(new[] { CWikiTraitPage.Address("old_guard"), CWikiTraitPage.Address("desert_fox") }, traits.Where(r => r.Link is not null).Select(r => r.Link!.Value));
		CWikiTable army = wiki.Page(state, new CWikiAddress(EWikiKind.Leaders, "GER"))!.Sections[0].Blocks.Single().Table!;
		List<CWikiRun> cell = army.Rows.Single(r => Says(r.Cells[0]) == "Guderian").Cells[5];
		Assert.Equal("Old Guard, Trickster", Says(cell));
		Assert.Equal(CWikiTraitPage.Address("trickster"), cell.Last().Link);

		// And his page is in the category of each: those with it now.
		Assert.Contains(rommel.Categories, r => r.Text == "Commanders with Desert Fox" && r.Link == new CWikiAddress(EWikiKind.Category, "traits-desert_fox"));
		CWikiPage category = wiki.Page(state, new CWikiAddress(EWikiKind.Category, "traits-old_guard"))!;
		Assert.Equal("Commanders with Old Guard", category.Title);
	}

	[Fact]
	public void Search_finds_a_trait_by_its_name_and_the_index()
	{
		(CGameState state, CWiki wiki, _) = World();
		var found = wiki.Search(state, "desert fox");
		Assert.Equal(CWikiTraitPage.Address("desert_fox"), found[0].Address);
		Assert.Equal("Trait, Army", found[0].Kind);
		Assert.Contains(wiki.Search(state, "traits"), f => f.Address == CWikiTraitsPage.Address);
		// An address of no trait is no page.
		Assert.Null(wiki.Page(state, CWikiTraitPage.Address("no_such_trait")));
	}
}
