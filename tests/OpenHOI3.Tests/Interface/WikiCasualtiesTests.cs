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
/// A country's losses (<c>docs/mechanics/wiki.md</c>, section 4, <i>Casualties by war</i>): men summed exact and rounded
/// once, never a row at a time; a war whose battles all went to an earlier war a dash, not noughts; and what it lost in
/// battles of wars it was never in, and of none, rows of their own, so that the total is all it lost.
/// </summary>
public class WikiCasualtiesTests
{
	private static readonly CCountryTag Ger = new("GER"), Pol = new("POL"), Eng = new("ENG"), Ita = new("ITA"), Jap = new("JAP"), Chi = new("CHI");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"POL" => "Poland",
		"ENG" => "United Kingdom",
		"ITA" => "Italy",
		"JAP" => "Japan",
		"CHI" => "China",
		_ => key,
	};

	/// <summary>An hour of 1939, a day from 1 September.</summary>
	private static long Day(int day) => ((long)new CDate(1939, 9, 1).DayNumber + day) * CGameState.HoursPerDay;

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	/// <summary>
	/// War 1, Germany against Poland and the United Kingdom from day 0, Italy joining Germany on day 5; war 2, Italy against
	/// the United Kingdom from day 10, its one battle going to war 1, the first the two are opposed in; war 3, Japan against
	/// China. The United Kingdom loses, at Warsaw on day 20, 1,000.5 men in each of two divisions (Germany 100.5); at Tobruk
	/// on day 30, against Italy, 200; at Nanking on day 40, beside China against Japan - a battle of war 3, which it is not
	/// in - 100; and at Belfast on day 45, against rebels - a battle of no war - 50. Read on day 60.
	/// </summary>
	private static (CGameState State, CWiki Wiki) Game()
	{
		var tags = new[] { Ger, Pol, Eng, Ita, Jap, Chi };
		string[] names = { "Berlin", "Warsaw", "London", "Tobruk", "Tokyo", "Nanking", "Belfast" };
		CCountryTag[] holders = { Ger, Pol, Eng, Ita, Jap, Chi, Eng };
		var provinces = new List<CProvince> { new(0, "", isSea: false) };
		for (int i = 0; i < names.Length; i++)
		{
			provinces.Add(new CProvince(i + 1, names[i], isSea: false) { Owner = holders[i], Controller = holders[i] });
		}
		var state = new CGameState(new CDate(1939, 9, 1), provinces,
			tags.Select((t, i) => new CCountry { Tag = t, Name = Localise(t.Value), DefinitionFile = "", Capital = i + 1 }).ToArray());
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var one = new CWar("War of German Aggression");
		one.Attackers.AddRange(new[] { Ger, Ita });
		one.Defenders.AddRange(new[] { Pol, Eng });
		var two = new CWar("War of Italian Aggression");
		two.Attackers.Add(Ita);
		two.Defenders.Add(Eng);
		var three = new CWar("War of Japanese Aggression");
		three.Attackers.Add(Jap);
		three.Defenders.Add(Chi);
		state.Wars.AddRange(new[] { one, two, three });
		state.Playthrough.Start(state);

		CPlaythrough record = state.Playthrough;
		int Of(string text) => record.Texts.Of(text);
		void Row(string table, long hour, params int[] figures) => record.TableNamed(table)!.Add(hour, figures);
		void Side(long hour, int war, CCountryTag tag, int attacking) => Row("war_side", hour, war, Of(tag.Value), attacking, 1, 0, 0);
		void Division(int unit, CCountryTag owner, string name) =>
			Row("unit_created", Day(0), unit, Of(owner.Value), (int)EUnitKind.Division, 1, Of("infantry_brigade"), Of(name), 0);
		// An engagement on land: who stood on each side, what each unit lost in thousandths of strength, the war it went to.
		void Battle(int number, int day, int province, int war, CCountryTag[] attackers, CCountryTag[] defenders, params (int Unit, CCountryTag Owner, int Side, int Lost)[] lost)
		{
			Row("battle_started", Day(day), number, (int)ECombatKind.Land, province, 10_000, 8_000, 0, 0, 0, 0, 0, 0, 0, 0);
			foreach (CCountryTag tag in attackers)
			{
				Row("battle_country", Day(day + 1), number, Of(tag.Value), 1);
			}
			foreach (CCountryTag tag in defenders)
			{
				Row("battle_country", Day(day + 1), number, Of(tag.Value), 2);
			}
			foreach ((int unit, CCountryTag owner, int side, int strength) in lost)
			{
				Row("battle_unit", Day(day + 1), number, unit, Of(owner.Value), side, 0, 0, 0, 0, 0, strength);
			}
			Row("battle_ended", Day(day + 1), number, (int)ECombatKind.Land, province, 0, 0, 1, 0, 0, war, 0, 0, 0);
		}

		Division(100, Ger, "1. Infanterie-Division");
		Division(200, Ita, "Divisione Roma");
		Division(300, Eng, "1st Infantry Division");
		Division(301, Eng, "2nd Infantry Division");
		Division(400, Jap, "1st Division");
		Row("war_started", Day(0), 1, Of("GER"), Of("POL"));
		Side(Day(0), 1, Ger, 1);
		Side(Day(0), 1, Pol, 0);
		Side(Day(0), 1, Eng, 0);
		Side(Day(5), 1, Ita, 1);
		Row("war_started", Day(10), 2, Of("ITA"), Of("ENG"));
		Side(Day(10), 2, Ita, 1);
		Side(Day(10), 2, Eng, 0);
		Row("war_started", Day(10), 3, Of("JAP"), Of("CHI"));
		Side(Day(10), 3, Jap, 1);
		Side(Day(10), 3, Chi, 0);
		Battle(1, 20, 2, 1, new[] { Ger }, new[] { Eng }, (100, Ger, 1, 1_005), (300, Eng, 2, 10_005), (301, Eng, 2, 10_005));
		Battle(2, 30, 4, 1, new[] { Ita }, new[] { Eng }, (200, Ita, 1, 0), (300, Eng, 2, 2_000));
		Battle(3, 40, 6, 3, new[] { Jap }, new[] { Chi, Eng }, (400, Jap, 1, 0), (301, Eng, 2, 1_000));
		Battle(4, 45, 7, 0, new[] { new CCountryTag("REB") }, new[] { Eng }, (300, Eng, 2, 500));
		state.SetClock(Day(60));
		return (state, new CWiki(Localise));
	}

	private static CWikiTable Casualties(CWikiPage page) =>
		page.Statistics.Single(s => s.Heading == "Casualties by war").Blocks.Single(b => b.Table is not null).Table!;

	[Fact]
	public void Men_are_the_rows_strength_summed_exact_and_rounded_once()
	{
		(CGameState state, _) = Game();
		var r = new CWikiRecord(state, new CWikiWords(Localise));

		// Two divisions of 1,000.5 men each and one of 200 lost in war 1: 2,201, where rounding each row first gave 2,200.
		Assert.Equal(22_010, r.WarLosses(1)["ENG"].LandStrength);
		Assert.Equal(2_201, r.WarLosses(1)["ENG"].Men);
		// The battle at Warsaw, both sides: 2,101 men, not 2,100.
		Assert.Equal(2_101, r.LandMenLost(1));
		// Against Germany: 2,001 men lost, 100 inflicted; the record book's year and the enemies' table agree.
		CWikiEnemy germany = r.Enemies("ENG").Single(e => e.Country == "GER");
		Assert.Equal((2_001L, 100L), (germany.MenLost, germany.EnemyMenLost));
		CWikiCareerYear year = new CWikiRecordBook(r).CountryYears("ENG").Single();
		Assert.Equal(2_001 + 200 + 100 + 50, year.MenLost);
	}

	[Fact]
	public void A_war_whose_battles_went_to_an_earlier_war_has_a_dash_and_says_where_they_were_counted()
	{
		(CGameState state, CWiki wiki) = Game();
		CWikiTable table = Casualties(wiki.Page(state, new CWikiAddress(EWikiKind.Country, "ENG"))!);
		var row = table.Rows.Single(x => Says(x.Cells[0]) == "War of Italian Aggression").Cells;
		Assert.All(row.Skip(1), cell => Assert.Equal("–", Says(cell)));
		Assert.Equal("Its battles were counted in the War of German Aggression, which its countries were fighting against each other at the same time: a battle goes to the first war its two sides are opposed in.",
			row[0].Single(x => x.Hint is not null).Hint);
	}

	[Fact]
	public void Losses_in_wars_it_was_never_in_and_in_none_are_rows_of_their_own_and_in_the_total()
	{
		(CGameState state, CWiki wiki) = Game();
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		var others = r.LossesInOtherWars("ENG");
		Assert.Equal(new[] { 0, 3 }, others.Keys);
		Assert.Equal((50L, 100L), (others[0].Men, others[3].Men));

		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "ENG"))!;
		var rows = Casualties(page).Rows.Select(x => (Says(x.Cells[0]), Says(x.Cells[1]), x.Total)).ToList();
		Assert.Equal(new[]
		{
			("War of German Aggression", "2,201", false),
			("War of Italian Aggression", "–", false),
			("Beside others in the War of Japanese Aggression", "100", false),
			("Outside any war", "50", false),
			("Total", "2,351", true),
		}, rows);
		// The war the battle went to is a link to its page.
		var beside = Casualties(page).Rows[2].Cells[0];
		Assert.Contains(beside, x => x.Link == new CWikiAddress(EWikiKind.War, "3"));
		// The lead says what the total says.
		Assert.Contains("losing 2,351 men in its battles on land", Says(page.Sections.Single(s => s.Heading == "Wars").Blocks[0].Paragraph!));
	}
}
