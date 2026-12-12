using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;
using Xunit;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// Battles' titles (<c>docs/mechanics/wiki.md</c>, section 2, <i>Its name</i>): a Capture, a Landing and an Action off, each
/// earned by a fact of the record, in their precedence; battles of one name told apart by year, numbered only within one,
/// by month in a year of more than nine, a Fall or a Capture never numbered; a title judged as the battle stood once over,
/// capitals as they were; every earlier title a former name that search and redirects reach; an air battle over a sea with
/// "the", and a numbered title with its capital first however the localisation orders it.
/// </summary>
public class WikiBattleTitleTests
{
	private static string Localise(string key) => key switch
	{
		"GER" => "Germany", "SOV" => "Soviet Union", "GER_ADJ" => "German", "SOV_ADJ" => "Soviet",
		"BATTLE_OF" => "Battle of",
		_ => key,
	};

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	/// <summary>An hour of a day counted from 1 January 1939, noon by default.</summary>
	private static long Day(int day, int hour = 12) => ((long)new CDate(1939, 1, 1).DayNumber + day) * CGameState.HoursPerDay + hour;

	/// <summary>
	/// Germany at war with the Soviet Union from 1 January 1939. Land: Kharkov (1, 5 victory points), Dolo (2, none), Berlin
	/// (3, 10), Odessa (4, 2), Moskva (5, the Soviet capital as the record began), Fastiv (6, none) - each the Soviet Union's
	/// and its core. Sea: the Gulf of Riga (10), The Narrows (11). A German division (100) and fleet (101) of six destroyers
	/// and one of nine (102).
	/// </summary>
	private sealed class CWorld
	{
		public CGameState State { get; }
		private readonly List<(long Hour, int Order, string Table, int[] Figures)> _rows = new();
		private int _next = 1;
		private int _order;

		public CWorld(Func<string, string>? localise = null)
		{
			var provinces = Enumerable.Range(0, 12).Select(id => new CProvince(id, "", isSea: false)).ToList();
			void Land(int id, string name, int points)
			{
				var p = new CProvince(id, name, isSea: false) { Owner = new CCountryTag("SOV"), Controller = new CCountryTag("SOV"), Points = points };
				p.Cores.Add(new CCountryTag("SOV"));
				provinces[id] = p;
			}
			Land(1, "Kharkov", 5);
			Land(2, "Dolo", 0);
			Land(3, "Berlin", 10);
			Land(4, "Odessa", 2);
			Land(5, "Moskva", 20);
			Land(6, "Fastiv", 0);
			provinces[10] = new CProvince(10, "Gulf of Riga", isSea: true);
			provinces[11] = new CProvince(11, "The Narrows", isSea: true);
			var countries = new[] { ("GER", 3), ("SOV", 5) }
				.Select(c => new CCountry { Tag = new CCountryTag(c.Item1), Name = Localise(c.Item1), DefinitionFile = "", Capital = c.Item2 }).ToArray();
			var types = new Dictionary<string, CSubUnitType> { ["destroyer"] = new CSubUnitType("destroyer", EUnitBranch.Naval) };
			State = new CGameState(new CDate(1939, 1, 1), provinces, countries) { SubUnitTypes = types };
			State.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
			var war = new CWar("Barbarossa");
			war.Attackers.Add(new CCountryTag("GER"));
			war.Defenders.Add(new CCountryTag("SOV"));
			State.Wars.Add(war);
			State.Playthrough.Start(State);
			Row("war_started", Day(0, 0), 1, Of("GER"), Of("SOV"));
			Row("war_side", Day(0, 0), 1, Of("GER"), 1, 1, 0, 0);
			Row("war_side", Day(0, 0), 1, Of("SOV"), 0, 1, 0, 0);
			Row("unit_created", Day(0, 0), 100, Of("GER"), (int)EUnitKind.Division, 3, Of("infantry_brigade"), Of("1. Infanterie-Division"), 0);
			foreach ((int fleet, int ships) in new[] { (101, 6), (102, 9) })
			{
				Row("unit_created", Day(0, 0), fleet, Of("GER"), (int)EUnitKind.Navy, 10, Of("destroyer"), Of($"Flotte {fleet}"), 0);
				for (int ship = 0; ship < ships; ship++)
				{
					Row("brigade_created", Day(0, 0), fleet * 100 + ship, fleet, Of("GER"), Of("destroyer"), Of($"Z{fleet * 100 + ship}"));
				}
			}
		}

		public int Of(string text) => State.Playthrough.Texts.Of(text);

		public void Row(string table, long hour, params int[] figures) => _rows.Add((hour, _order++, table, figures));

		/// <summary>A battle of one engagement from an hour to an hour; its number.</summary>
		public int Battle(ECombatKind kind, int province, long start, long end, string attacker = "GER", string defender = "SOV", int winner = 1)
		{
			int number = _next++;
			Row("battle_started", start, number, (int)kind, province, 10_000, 8_000, 0, 0, 0, 0, 0, 0, 0, 0);
			Row("battle_country", end, number, Of(attacker), 1);
			Row("battle_country", end, number, Of(defender), 2);
			Row("battle_ended", end, number, (int)kind, province, 0, 0, winner, 0, 0, 1, 0, 0, 0);
			return number;
		}

		/// <summary>A land battle of one engagement begun on a day at noon and won by the attackers at noon two days on.</summary>
		public int Land(int province, int day, string attacker = "GER", string defender = "SOV") => Battle(ECombatKind.Land, province, Day(day), Day(day + 2), attacker, defender);

		/// <summary>A province passing from one country to another.</summary>
		public void Taken(int province, long hour, string from, string to) => Row("province_controller", hour, province, Of(from), Of(to));

		/// <summary>The German division put ashore by the first fleet on a province, onto an enemy's ground.</summary>
		public void Landed(int province, long hour) => Row("unit_carried", hour, 100, 101, 0, province, 1);

		/// <summary>A fleet's row in a battle at sea.</summary>
		public void Fought(int battle, int fleet, long end) => Row("battle_unit", end, battle, fleet, Of("GER"), 1, 0, 0, 0, 0, 0, 0);

		/// <summary>The rows written in the order of their hours, and the game read on a day.</summary>
		public CGameState Read(int day)
		{
			foreach (var row in _rows.OrderBy(r => r.Hour).ThenBy(r => r.Order))
			{
				State.Playthrough.TableNamed(row.Table)!.Add(row.Hour, row.Figures);
			}
			_rows.Clear();
			State.SetClock(Day(day, 0));
			return State;
		}
	}

	[Fact]
	public void Attackers_who_take_a_town_capture_it_and_its_battle_was_the_battle_of_it_before()
	{
		var world = new CWorld();
		int capture = world.Land(1, 10);
		world.Taken(1, Day(12), "SOV", "GER");
		// Dolo, of no victory points and no city: taken, it is still a battle.
		int village = world.Land(2, 10);
		world.Taken(2, Day(12), "SOV", "GER");
		CGameState state = world.Read(200);
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.Equal("Capture of Kharkov", r.BattleName(capture));
		Assert.Equal(EWikiBattleForm.Capture, r.BattleForm(capture));
		Assert.Equal(new[] { "Battle of Kharkov" }, r.BattleFormerNames(capture));
		Assert.Equal("Battle of Dolo", r.BattleName(village));
		Assert.Empty(r.BattleFormerNames(village));
	}

	[Fact]
	public void A_fleet_putting_troops_ashore_makes_a_landing_of_either_camp_in_the_first_three_days_only()
	{
		var world = new CWorld();
		// The division lands at Odessa as the battle begins; the Soviet Union attacks it there, the game's defender.
		int landing = world.Battle(ECombatKind.Land, 4, Day(10), Day(11), "SOV", "GER", winner: 2);
		world.Landed(4, Day(10));
		// At Fastiv it lands on the fourth day: no landing of the battle's.
		int late = world.Battle(ECombatKind.Land, 6, Day(10), Day(16));
		world.Landed(6, Day(14));
		CGameState state = world.Read(200);
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.Equal("Landing at Odessa", r.BattleName(landing));
		Assert.Equal("Battle of Fastiv", r.BattleName(late));
	}

	[Fact]
	public void A_small_fight_at_sea_in_a_day_is_an_action_and_one_of_more_than_eight_ships_a_battle()
	{
		var world = new CWorld();
		int action = world.Battle(ECombatKind.Naval, 10, Day(10, 2), Day(10, 8));
		world.Fought(action, 101, Day(10, 8));
		int fleet = world.Battle(ECombatKind.Naval, 11, Day(20, 2), Day(20, 8));
		world.Fought(fleet, 102, Day(20, 8));
		// Over two days: a battle, whatever its size.
		int longer = world.Battle(ECombatKind.Naval, 11, Day(100, 20), Day(101, 4));
		world.Fought(longer, 101, Day(101, 4));
		CGameState state = world.Read(300);
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.Equal("Action off the Gulf of Riga", r.BattleName(action));
		Assert.Equal(EWikiBattleForm.Action, r.BattleForm(action));
		Assert.Equal("First Battle of The Narrows", r.BattleName(fleet));
		Assert.Equal("Second Battle of The Narrows", r.BattleName(longer));
		// Until its lull is past it might still grow: a battle.
		var then = new CWikiRecord(state, new CWikiWords(Localise), Day(11));
		Assert.Equal("Battle of the Gulf of Riga", then.BattleName(action));
		Assert.Equal(new[] { "Battle of the Gulf of Riga" }, r.BattleFormerNames(action));
	}

	[Fact]
	public void A_fall_comes_before_a_landing_and_a_landing_before_a_capture()
	{
		var world = new CWorld();
		int fall = world.Land(3, 10);
		world.Landed(3, Day(10));
		world.Taken(3, Day(12), "SOV", "GER");
		int landing = world.Land(1, 10);
		world.Landed(1, Day(10));
		world.Taken(1, Day(12), "SOV", "GER");
		CGameState state = world.Read(200);
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.Equal("Fall of Berlin", r.BattleName(fall));
		Assert.Equal("Landing at Kharkov", r.BattleName(landing));
	}

	[Fact]
	public void A_capital_falls_only_as_it_stood_when_fought()
	{
		var world = new CWorld();
		int kharkov = world.Land(1, 10);
		world.Taken(1, Day(12), "SOV", "GER");
		CGameState state = world.Read(200);
		// Kharkov the Soviet capital now, after its battle: it was taken, not fallen.
		state.Country(new CCountryTag("SOV"))!.Capital = 1;
		Assert.Equal("Capture of Kharkov", new CWikiRecord(state, new CWikiWords(Localise)).BattleName(kharkov));
	}

	[Fact]
	public void Battles_of_a_name_are_told_apart_by_year_and_numbered_only_within_one()
	{
		var world = new CWorld();
		int y39 = world.Land(2, 10);
		int a40 = world.Land(2, 400), b40 = world.Land(2, 500);
		// Fastiv's two, both of 1939: numbered, no year.
		int f1 = world.Land(6, 30), f2 = world.Land(6, 60);
		CGameState state = world.Read(800);
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.Equal("Battle of Dolo (1939)", r.BattleName(y39));
		Assert.Equal("First Battle of Dolo (1940)", r.BattleName(a40));
		Assert.Equal("Second Battle of Dolo (1940)", r.BattleName(b40));
		Assert.Equal(("Battle of Dolo (1940)", 2), r.Numbered(b40));
		Assert.Equal("Battle of Dolo", r.BattleBareName(b40));
		Assert.Equal("First Battle of Fastiv", r.BattleName(f1));
		Assert.Equal("Second Battle of Fastiv", r.BattleName(f2));
		// The first was the Battle of Dolo alone, then of 1939 alone; the First of 1940 was never numbered otherwise.
		Assert.Equal(new[] { "Battle of Dolo" }, r.BattleFormerNames(y39));
		Assert.Equal(new[] { "Battle of Dolo (1940)" }, r.BattleFormerNames(a40));
	}

	[Fact]
	public void A_year_of_more_than_nine_is_told_by_month_and_never_reads_tenth()
	{
		var world = new CWorld();
		// Ten at Dolo in 1939, a month apart but two in March; and one in 1940.
		var battles = new List<int>();
		foreach (int day in new[] { 10, 40, 60, 75, 100, 130, 165, 195, 225, 256 })
		{
			battles.Add(world.Land(2, day));
		}
		int next = world.Land(2, 400);
		CGameState state = world.Read(800);
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.Equal("Battle of Dolo (January 1939)", r.BattleName(battles[0]));
		Assert.Equal("First Battle of Dolo (March 1939)", r.BattleName(battles[2]));
		Assert.Equal("Second Battle of Dolo (March 1939)", r.BattleName(battles[3]));
		Assert.Equal("Battle of Dolo (1940)", r.BattleName(next));
		Assert.DoesNotContain(r.AllBattles(), b => r.Numbered(b).Number >= 10);
	}

	[Fact]
	public void A_fall_or_a_capture_is_never_numbered_but_dated()
	{
		var world = new CWorld();
		int first = world.Land(3, 250);
		world.Taken(3, Day(252), "SOV", "GER");
		int back = world.Land(3, 260, "SOV", "GER");
		world.Taken(3, Day(262), "GER", "SOV");
		int second = world.Land(3, 300);
		world.Taken(3, Day(302), "SOV", "GER");
		int later = world.Land(3, 400);
		CGameState state = world.Read(800);
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.Equal("Fall of Berlin (September 1939)", r.BattleName(first));
		Assert.Equal("Fall of Berlin (October 1939)", r.BattleName(second));
		Assert.Equal(0, r.Numbered(second).Number);
		Assert.Equal("Liberation of Berlin", r.BattleName(back));
		Assert.Equal("Battle of Berlin", r.BattleName(later));
		// Before the second fell, the first was the Fall of Berlin alone; the Battle of Berlin it was while fought is the
		// later battle's title now, and so no former name of its.
		Assert.Equal(new[] { "Fall of Berlin" }, r.BattleFormerNames(first));
	}

	[Fact]
	public void A_page_of_an_earlier_day_shows_the_title_as_it_stood_then()
	{
		var world = new CWorld();
		int kharkov = world.Battle(ECombatKind.Land, 1, Day(10), Day(11), winner: 2);
		world.Battle(ECombatKind.Land, 1, Day(20), Day(22));
		world.Taken(1, Day(22), "SOV", "GER");
		int other = world.Land(1, 500, "SOV", "GER");
		CGameState state = world.Read(800);
		var words = new CWikiWords(Localise);
		Assert.Equal("Capture of Kharkov", new CWikiRecord(state, words).BattleName(kharkov));
		// On day 15 the battle was being fought, the ground not taken, and no other at Kharkov.
		var then = new CWikiRecord(state, words, Day(15));
		Assert.Equal("Battle of Kharkov", then.BattleName(kharkov));
		Assert.False(then.IsEngagement(other));
	}

	[Fact]
	public void An_air_battle_over_a_sea_takes_the_and_a_numbered_title_starts_with_a_capital()
	{
		string Inverted(string key) => key == "WIKI_NUMBERED_BATTLE" ? "$NAME$, the $ORDINAL$" : Localise(key);
		var world = new CWorld();
		int one = world.Battle(ECombatKind.Air, 10, Day(10), Day(11));
		int two = world.Battle(ECombatKind.Air, 10, Day(30), Day(31));
		int narrows = world.Battle(ECombatKind.Air, 11, Day(10), Day(11));
		CGameState state = world.Read(800);
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.Equal("First air battle over the Gulf of Riga", r.BattleName(one));
		Assert.Equal("Air battle over The Narrows", r.BattleName(narrows));
		Assert.Equal("Air battle over the Gulf of Riga, the Second", new CWikiRecord(state, new CWikiWords(Inverted)).BattleName(two));
	}

	[Fact]
	public void A_former_title_finds_its_battle_and_a_bare_name_two_share_leads_to_the_page_that_tells_them_apart()
	{
		var world = new CWorld();
		int capture = world.Land(1, 10);
		world.Taken(1, Day(12), "SOV", "GER");
		int y39 = world.Land(2, 10);
		int y40 = world.Land(2, 400);
		CGameState state = world.Read(800);
		var wiki = new CWiki(Localise);

		var found = wiki.Search(state, "battle of kharkov");
		var redirect = CWikiAddress.RedirectTo(new CWikiAddress(EWikiKind.Battle, capture.ToString()), "Battle of Kharkov");
		Assert.Equal(redirect, found[0].Address);
		Assert.Equal("Former name, Capture of Kharkov", found[0].Kind);
		CWikiPage page = wiki.Page(state, redirect)!;
		Assert.Equal("Capture of Kharkov", page.Title);
		Assert.Equal("(Redirected from Battle of Kharkov)", Says(page.Hatnotes[0]));

		var dolo = wiki.Search(state, "battle of dolo");
		Assert.Equal(new CWikiAddress(EWikiKind.Disambiguation, "Battle of Dolo"), dolo[0].Address);
		CWikiPage both = wiki.Page(state, dolo[0].Address)!;
		Assert.Equal("Battle of Dolo may refer to:", Says(both.Lead));
		Assert.Equal(new[] { "Battle of Dolo (1939)", "Battle of Dolo (1940)" },
			both.Sections[0].Blocks.Select(b => b.List).OfType<CWikiList>().Single().Items.Select(item => item[0].Text));
		Assert.Equal(new CWikiAddress(EWikiKind.Battle, y40.ToString()), both.Sections[0].Blocks.Select(b => b.List).OfType<CWikiList>().Single().Items[1][0].Link);
		// And each battle's page names the other.
		CWikiPage first = wiki.Page(state, new CWikiAddress(EWikiKind.Battle, y39.ToString()))!;
		Assert.Contains(first.Hatnotes, h => Says(h) == "For other battles at Dolo, see the Battle of Dolo (1940).");
	}

	[Fact]
	public void A_battle_titled_by_a_form_is_in_its_category()
	{
		var world = new CWorld();
		int capture = world.Land(1, 10);
		world.Taken(1, Day(12), "SOV", "GER");
		int action = world.Battle(ECombatKind.Naval, 10, Day(10, 2), Day(10, 8));
		world.Fought(action, 101, Day(10, 8));
		CGameState state = world.Read(300);
		var categories = new CWikiCategories(new CWikiRecord(state, new CWikiWords(Localise)));
		Assert.Contains(new CWikiAddress(EWikiKind.Battle, capture.ToString()), categories.Members("captures", CWikiAccess.Open(state, categories.Record)));
		Assert.Contains(new CWikiAddress(EWikiKind.Battle, action.ToString()), categories.Members("actions", CWikiAccess.Open(state, categories.Record)));
		Assert.Equal("Captures of towns", categories.Title("captures"));
		Assert.Equal("Naval actions", categories.Title("actions"));
	}
}
