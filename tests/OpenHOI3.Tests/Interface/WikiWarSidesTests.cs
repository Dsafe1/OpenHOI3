using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A war's sides on its pages (<c>docs/mechanics/wiki.md</c>, section 4, the war page): a country that changed sides is
/// on both, each figure credited to the side it was on at the hour; a war whose battles went to an earlier war fought by
/// the same countries says where they were counted, not that none was fought; and a statement about the whole war names
/// a side by the faction that named it most of the war, else by the country that began it or was attacked.
/// </summary>
public class WikiWarSidesTests
{
	private static readonly CCountryTag Ger = new("GER"), Pol = new("POL"), Ita = new("ITA"), Fra = new("FRA"), Eng = new("ENG");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"POL" => "Poland",
		"ITA" => "Italy",
		"FRA" => "France",
		"ENG" => "United Kingdom",
		"GER_ADJ" => "German",
		"POL_ADJ" => "Polish",
		"ITA_ADJ" => "Italian",
		"FRA_ADJ" => "French",
		"ENG_ADJ" => "British",
		"axis" => "Axis",
		"allies" => "Allies",
		"BATTLE_OF" => "Battle of",
		_ => key,
	};

	/// <summary>An hour of 1939, a day from 1 September.</summary>
	private static long Day(int day, int hour = 0) => ((long)new CDate(1939, 9, 1).DayNumber + day) * CGameState.HoursPerDay + hour;

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	/// <summary>
	/// War 1, Germany (the Axis) against Poland (the Allies, with the United Kingdom) from day 0; France joins it on Poland's
	/// side on day 10, and Italy on Germany's, the same hour Italy begins war 2 against France, which ends on day 35. Italy
	/// surrenders on day 40 and joins war 1 on the Allies' side an hour after. At Nice (2), on day 20, Italy loses 1,000 men
	/// to France's 300 - a battle of war 1, the first war the two are opposed in; at Milan (3), on day 50, Italy, now an
	/// Ally, loses 2,000 men to Germany's 500. Read on day 60.
	/// </summary>
	private static (CGameState State, CWiki Wiki) Game()
	{
		var tags = new[] { Ger, Pol, Ita, Fra, Eng };
		var provinces = new List<CProvince> { new(0, "", isSea: false) };
		string[] names = { "Berlin", "Nice", "Milan", "Warsaw", "London" };
		CCountryTag[] holders = { Ger, Fra, Ita, Pol, Eng };
		for (int i = 0; i < names.Length; i++)
		{
			provinces.Add(new CProvince(i + 1, names[i], isSea: false) { Owner = holders[i], Controller = holders[i] });
		}
		var state = new CGameState(new CDate(1939, 9, 1), provinces, new[]
		{
			new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Faction = "axis", Capital = 1 },
			new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "", Faction = "allies", Capital = 4 },
			new CCountry { Tag = Ita, Name = "Italy", DefinitionFile = "", Capital = 3 },
			new CCountry { Tag = Fra, Name = "France", DefinitionFile = "", Faction = "allies", Capital = 2 },
			new CCountry { Tag = Eng, Name = "United Kingdom", DefinitionFile = "", Faction = "allies", Capital = 5 },
		});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var one = new CWar("War of German Aggression");
		one.Attackers.Add(Ger);
		one.Defenders.AddRange(new[] { Pol, Eng, Fra, Ita });
		var two = new CWar("War of Italian Aggression");
		state.Wars.Add(one);
		state.Playthrough.Start(state);
		// War 2 is begun in play, after the record began: one there at its start with both sides empty would be over before it.
		state.Wars.Add(two);

		CPlaythrough record = state.Playthrough;
		int Of(string text) => record.Texts.Of(text);
		void Row(string table, long hour, params int[] figures) => record.TableNamed(table)!.Add(hour, figures);
		void Side(long hour, int war, CCountryTag tag, int attacking, int joined) => Row("war_side", hour, war, Of(tag.Value), attacking, joined, 0, 0);
		int ger = Of("GER"), pol = Of("POL"), ita = Of("ITA"), fra = Of("FRA");

		Row("unit_created", Day(0), 100, ger, (int)EUnitKind.Division, 1, Of("infantry_brigade"), Of("1. Infanterie-Division"), 0);
		Row("unit_created", Day(0), 200, ita, (int)EUnitKind.Division, 3, Of("infantry_brigade"), Of("Divisione Roma"), 0);
		Row("unit_created", Day(0), 300, fra, (int)EUnitKind.Division, 2, Of("infantry_brigade"), Of("1re DI"), 0);
		Row("war_started", Day(0), 1, ger, pol);
		Side(Day(0), 1, Ger, 1, 1);
		Side(Day(0), 1, Pol, 0, 1);
		Side(Day(0), 1, Eng, 0, 1);
		Row("war_started", Day(10), 2, ita, fra);
		Side(Day(10), 2, Ita, 1, 1);
		Side(Day(10), 2, Fra, 0, 1);
		Side(Day(10), 1, Fra, 0, 1);
		Side(Day(10), 1, Ita, 1, 1);
		// The battle of Nice: the record gives it to war 1, the first the two are opposed in.
		Row("battle_started", Day(20), 1, (int)ECombatKind.Land, 2, 10_000, 8_000, 0, 0, 0, 0, 0, 0, 0, 0);
		Row("battle_country", Day(21), 1, ita, 1);
		Row("battle_country", Day(21), 1, fra, 2);
		Row("battle_unit", Day(21), 1, 200, ita, 1, 0, 0, 0, 0, 0, 10_000);
		Row("battle_unit", Day(21), 1, 300, fra, 2, 0, 0, 0, 0, 0, 3_000);
		Row("battle_ended", Day(21), 1, (int)ECombatKind.Land, 2, 0, 0, 2, 0, 0, 1, 0, 0, 0);
		Side(Day(35), 2, Ita, 1, 0);
		Side(Day(35), 2, Fra, 0, 0);
		Row("war_ended", Day(35), 2, (int)ESettlement.Script, ita, 0);
		// Italy surrenders and changes sides.
		Side(Day(40), 1, Ita, 1, 0);
		Side(Day(40, 1), 1, Ita, 0, 1);
		// The battle of Milan: Germany against Italy, now on Poland's side.
		Row("battle_started", Day(50), 2, (int)ECombatKind.Land, 3, 10_000, 8_000, 0, 0, 0, 0, 0, 0, 0, 0);
		Row("battle_country", Day(51), 2, ger, 1);
		Row("battle_country", Day(51), 2, ita, 2);
		Row("battle_unit", Day(51), 2, 100, ger, 1, 0, 0, 0, 0, 0, 5_000);
		Row("battle_unit", Day(51), 2, 200, ita, 2, 0, 0, 0, 0, 0, 20_000);
		Row("battle_ended", Day(51), 2, (int)ECombatKind.Land, 3, 0, 0, 1, 0, 0, 1, 0, 0, 0);
		state.SetClock(Day(60));
		return (state, new CWiki(Localise));
	}

	private static CWikiTable Casualties(CWikiPage page) =>
		page.Sections.Single(s => s.Heading == "Casualties").Blocks.Single(b => b.Table is not null).Table!;

	[Fact]
	public void A_country_that_changed_sides_is_on_both_with_what_it_lost_on_each()
	{
		(CGameState state, CWiki wiki) = Game();
		var r = new CWikiRecord(state, new CWikiWords(Localise));

		// Its side at each hour: Germany's until it left, Poland's from the hour it joined again.
		Assert.Equal(new[] { (Day(10), Day(40), 1), (Day(40, 1), -1L, 2) }, r.SideSpans(1)["ITA"].ToArray());
		Assert.Equal(1, r.SideAt(1, "ITA", Day(20)));
		Assert.Equal(2, r.SideAt(1, "ITA", Day(50)));
		Assert.Equal(0, r.SideIn(1, "ITA", Day(40)));
		Assert.Equal(new[] { 1, 2 }, r.SidesOf(1, "ITA"));
		// Germany and Italy were at war only once Italy had changed sides.
		Assert.False(r.AtWarAt("GER", "ITA", Day(20)));
		Assert.True(r.AtWarAt("GER", "ITA", Day(50)));

		// Each loss on the side it was on as its battle began: Nice's 1,000 men on Germany's side, Milan's 2,000 on Poland's.
		var bySide = r.WarLossesBySide(1);
		Assert.Equal(1_000, bySide[("ITA", 1)].Men);
		Assert.Equal(2_000, bySide[("ITA", 2)].Men);
		Assert.Equal(3_000, r.WarLosses(1)["ITA"].Men);

		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.War, "1"))!;
		CWikiTable casualties = Casualties(page);
		var rows = casualties.Rows.Select(row => (Says(row.Cells[0]), Says(row.Cells[1]))).ToList();
		// Italy a row on each side, with when it was on it: on Germany's from 11 September to 11 October, then on Poland's.
		Assert.Contains(rows, x => x.Item1.StartsWith("Italy (11 Sep", StringComparison.Ordinal) && x.Item2 == "1,000");
		Assert.Contains(rows, x => x.Item1.StartsWith("Italy (from 11 Oct", StringComparison.Ordinal) && x.Item2 == "2,000");
		// The sides' totals: the Axis' side Germany's 500 and Italy's 1,000; the Allies' France's 300 and Italy's 2,000.
		Assert.Contains(("Axis", "1,500"), rows);
		Assert.Contains(("Allies", "2,300"), rows);
		Assert.Equal(("Both sides", "3,800"), rows[^1]);
		Assert.Contains("Italy changed sides in it and is counted on both.", Says(page.Lead));
		// Listed on both sides in the infobox too.
		CWikiInfoRow belligerents = page.Infobox[page.Infobox.FindIndex(row => row.Label == "Belligerents") + 1];
		Assert.Contains("Italy", Says(belligerents.Left!));
		Assert.Contains("Italy", Says(belligerents.Right!));

		// Its own page: a row for each side of the war it was on.
		CWikiPage italy = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "ITA"))!;
		CWikiTable wars = italy.Sections.Single(s => s.Heading == "Wars").Blocks.Single(b => b.Table is not null).Table!;
		var ofWar1 = wars.Rows.Where(row => Says(row.Cells[0]) == "War of German Aggression").Select(row => Says(row.Cells[3])).ToList();
		Assert.Equal(new[] { "Changed sides", "Ongoing" }, ofWar1);
	}

	[Fact]
	public void A_country_gone_to_the_other_side_within_an_hour_keeps_the_side_it_joined()
	{
		(CGameState state, _) = Game();
		CPlaythrough record = state.Playthrough;
		// The United Kingdom, a defender from day 0, among the attackers on day 55, its leaving never told as it left: the
		// hourly look tells the attackers first, so it is told joining them and then leaving the defenders, the same hour.
		record.TableNamed("war_side")!.Add(Day(55), 1, record.Texts.Of("ENG"), 1, 1, 0, 0);
		record.TableNamed("war_side")!.Add(Day(55), 1, record.Texts.Of("ENG"), 0, 0, 0, 0);
		var r = new CWikiRecord(state, new CWikiWords(Localise));

		Assert.Equal(new[] { (Day(0), Day(55), 2), (Day(55), -1L, 1) }, r.SideSpans(1)["ENG"].ToArray());
		Assert.Equal(1, r.SideIn(1, "ENG", Day(58)));
		Assert.Equal(2, r.SideIn(1, "ENG", Day(54)));
	}

	/// <summary>The sentence of a country page's lead that names whom it is at war with.</summary>
	private static string AtWarWith(CWikiPage page) =>
		Says(page.Lead).Split(". ").Single(s => s.StartsWith("It is at war with", StringComparison.Ordinal));

	/// <summary>The record as it stood on a day from 1 September 1939, cut at that day's last hour.</summary>
	private static CWikiRecord AsOf(CGameState state, int day) =>
		new(state, new CWikiWords(Localise), CWikiAsOf.Hour((int)(Day(day) / CGameState.HoursPerDay)));

	[Fact]
	public void A_country_that_changed_sides_is_at_war_with_its_enemies_of_the_page_s_hour()
	{
		(CGameState state, CWiki wiki) = Game();
		// Today, on Poland's side: at war with Germany alone.
		CWikiPage today = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "ITA"))!;
		Assert.Equal("It is at war with Germany", AtWarWith(today));

		// On day 30 it was on Germany's side, in both wars: at war with Poland's side and France, never with Germany.
		Assert.Equal(1, AsOf(state, 30).SideIn(1, "ITA", AsOf(state, 30).Now));
		var then = new CWikiAddress(EWikiKind.Country, "ITA") with { AsOfDay = (int)(Day(30) / CGameState.HoursPerDay) };
		string past = AtWarWith(wiki.Page(state, then)!);
		Assert.Contains("Poland", past);
		Assert.Contains("United Kingdom", past);
		Assert.Contains("France", past);
		Assert.DoesNotContain("Germany", past);
	}

	[Fact]
	public void The_squares_are_seen_from_the_side_the_player_was_on_at_the_page_s_hour()
	{
		(CGameState state, _) = Game();
		// Today Italy is on the Allies' side, and the squares are theirs.
		string today = CWikiWarSquares.Text(new CWikiRecord(state, new CWikiWords(Localise)), 1, "ITA")!;
		Assert.Contains("Allies", today);
		Assert.DoesNotContain("Axis", today);

		// As of day 30 it was on the Axis' side: the squares are the Axis', though it joined the Allies later.
		string past = CWikiWarSquares.Text(AsOf(state, 30), 1, "ITA")!;
		Assert.Contains("Axis", past);
		Assert.DoesNotContain("Allies", past);

		// A game watched sees it from the side that began it.
		Assert.Contains("Axis", CWikiWarSquares.Text(new CWikiRecord(state, new CWikiWords(Localise)), 1, "")!);
	}

	[Fact]
	public void A_war_whose_battles_went_to_an_earlier_war_says_where_they_were_counted()
	{
		(CGameState state, CWiki wiki) = Game();
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.Equal(new[] { 1 }, r.WarsTakingBattles(2));
		Assert.Empty(r.WarsTakingBattles(1));

		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.War, "2"))!;
		string lead = Says(page.Lead);
		Assert.Contains("It ended on 6 October 1939. Its battles were counted in the War of German Aggression, which its countries were fighting against each other at the same time", lead);
		Assert.DoesNotContain("after no battles", lead);
		// No empty casualties band in its infobox.
		Assert.DoesNotContain(page.Infobox, row => row.Label is "Casualties and losses" or "Casualties" or "Losses");

		CWikiPage list = wiki.Page(state, new CWikiAddress(EWikiKind.Battles, "war-2"))!;
		Assert.StartsWith("Its battles were counted in the War of German Aggression", Says(list.Lead));
		Assert.DoesNotContain("No battle", Says(list.Lead));
	}

	[Fact]
	public void A_whole_war_names_each_side_by_the_faction_that_named_it_most_of_the_war()
	{
		(CGameState state, CWiki wiki) = Game();
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.War, "1"))!;
		// The Axis led by Germany and the Allies by Poland all through: named so, not "Germany's side" and "Poland's".
		Assert.Contains("In all, two countries were on the Axis' side and four on the Allies' side.", Says(page.Lead));

		var r = new CWikiRecord(state, new CWikiWords(Localise));
		var sides = CWikiBelligerents.Of(r, 1);
		Assert.Equal(("GER", "axis"), sides.Whole1);
		Assert.Equal(("POL", "allies"), sides.Whole2);
		Assert.Equal("Axis", sides.Label(1));
		// A side of no faction is named by its opener: Italy alone, in its own war.
		Assert.Equal(("ITA", ""), CWikiBelligerents.Of(r, 2).Whole1);
	}
}
