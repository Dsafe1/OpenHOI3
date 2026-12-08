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
using OpenHOI3.Sim.Wars;
using Xunit;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A campaign's Result in its infobox (<c>docs/mechanics/wiki.md</c>, section 4, <i>Campaign</i>;
/// <see cref="CWikiCampaignResult"/>): an invasion closed by its land's country surrendering the other side's victory;
/// one still being fought "Ongoing"; else judged by the ground its battles were fought over - a side that took more than
/// the other by a quarter of those provinces and by two at least won it, else it is inconclusive, read no later than the
/// war's last hour - a faction with no adjective named around its name; and none where the record began at a load as it
/// may have been fought.
/// </summary>
public class WikiCampaignResultTests
{
	private static string Localise(string key) => key switch
	{
		"GER" => "Germany", "POL" => "Poland", "ENG" => "United Kingdom", "allies" => "Allies",
		"GER_ADJ" => "German", "POL_ADJ" => "Polish", "ENG_ADJ" => "British",
		_ => key,
	};

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	/// <summary>An hour of a day counted from 1 January 1939, noon by default.</summary>
	private static long Day(int day, int hour = 12) => ((long)new CDate(1939, 1, 1).DayNumber + day) * CGameState.HoursPerDay + hour;

	/// <summary>
	/// Berlin (1); Poland's ten provinces, Warszawa (2) to 11, ten pixels apart; London (30). Germany on Poland from 1
	/// January 1939, the United Kingdom on Poland's side - with Poland in the Allies where <paramref name="allies"/>.
	/// </summary>
	private sealed class CWorld
	{
		public CGameState State { get; }
		private readonly List<(long Hour, int Order, string Table, int[] Figures)> _rows = new();
		private int _next = 1;
		private int _order;

		public CWorld(bool allies = false)
		{
			var provinces = Enumerable.Range(0, 40).Select(id => new CProvince(id, "", isSea: false)).ToList();
			void Put(int id, string name, string owner, int x)
			{
				var p = new CProvince(id, name, isSea: false) { Owner = new CCountryTag(owner), Controller = new CCountryTag(owner), CentreX = x, CentreY = 100, Continent = "europe" };
				p.Cores.Add(new CCountryTag(owner));
				provinces[id] = p;
			}
			Put(1, "Berlin", "GER", 100);
			for (int id = 2; id <= 11; id++)
			{
				Put(id, id == 2 ? "Warszawa" : $"Poland{id}", "POL", 200 + 10 * (id - 2));
			}
			Put(30, "London", "ENG", 60);
			var countries = new[] { ("GER", 1), ("POL", 2), ("ENG", 30) }
				.Select(c => new CCountry { Tag = new CCountryTag(c.Item1), Name = Localise(c.Item1), DefinitionFile = "", Capital = c.Item2,
					Faction = allies && c.Item1 != "GER" ? "allies" : "" }).ToArray();
			State = new CGameState(new CDate(1939, 1, 1), provinces, countries) { MapWidth = 1000 };
			State.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
			var war = new CWar("GER on POL");
			war.Attackers.Add(new CCountryTag("GER"));
			war.Defenders.Add(new CCountryTag("POL"));
			war.Defenders.Add(new CCountryTag("ENG"));
			State.Wars.Add(war);
			State.Playthrough.Start(State);
			Row("war_started", Day(0, 0), 1, Of("GER"), Of("POL"));
			Row("war_side", Day(0, 0), 1, Of("GER"), 1, 1, 0, 0);
			Row("war_side", Day(0, 0), 1, Of("POL"), 0, 1, 0, 0);
			Row("war_side", Day(0, 0), 1, Of("ENG"), 0, 1, 0, 0);
		}

		public int Of(string text) => State.Playthrough.Texts.Of(text);

		public void Row(string table, long hour, params int[] figures) => _rows.Add((hour, _order++, table, figures));

		/// <summary>
		/// A land battle of one engagement at a province, begun on a day at noon and lasting a day, with
		/// <paramref name="beside"/> in the attackers' camp too; where <paramref name="taken"/>, the province passing to the
		/// attacker as it ended.
		/// </summary>
		public void Battle(int province, int day, string attacker, string defender, bool taken = false, string beside = "")
		{
			int number = _next++;
			Row("battle_started", Day(day), number, (int)ECombatKind.Land, province, 10_000, 8_000, 0, 0, 0, 0, 0, 0, 0, 0);
			Row("battle_country", Day(day + 1), number, Of(attacker), 1);
			Row("battle_country", Day(day + 1), number, Of(defender), 2);
			if (beside.Length > 0)
			{
				Row("battle_country", Day(day + 1), number, Of(beside), 1);
			}
			Row("battle_ended", Day(day + 1), number, (int)ECombatKind.Land, province, 0, 0, 2, 0, 0, 1, 0, 0, 0);
			if (taken)
			{
				Row("province_controller", Day(day + 1), province, Of(defender), Of(attacker));
			}
		}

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

	/// <summary>The campaign's Result as its infobox gives it, and the hint behind its "[?]"; null where it has none.</summary>
	private static (string Text, string? Hint)? Result(CGameState state)
	{
		var wiki = new CWiki(Localise);
		CWikiCampaign campaign = Assert.Single(new CWikiRecord(state, wiki.Words).Campaigns(1, out _));
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Campaign, campaign.Id.ToString()))!;
		CWikiInfoRow? row = page.Infobox.FirstOrDefault(row => row.Label == "Result");
		return row is null ? null : (Says(row.Value!), row.Value!.Select(run => run.Hint).LastOrDefault(hint => hint is not null));
	}

	/// <summary>Ten battles over Poland's ten provinces, a day apart from day 1, Germany taking those <paramref name="taken"/> names.</summary>
	private static CWorld Fought(Func<int, bool> taken, bool allies = false)
	{
		var world = new CWorld(allies);
		for (int i = 0; i < 10; i++)
		{
			world.Battle(2 + i, 1 + 2 * i, "GER", "POL", taken(2 + i));
		}
		return world;
	}

	[Fact]
	public void An_invasion_closed_by_its_countrys_surrender_is_the_other_sides_victory_and_says_so()
	{
		CWorld world = Fought(province => province <= 4);
		world.Row("surrender", Day(21), world.Of("POL"), world.Of("GER"), 1, 500, 0);
		Assert.Equal(("German victory; Poland surrendered", null), Result(world.Read(60)));
	}

	[Fact]
	public void A_campaign_still_being_fought_is_ongoing()
	{
		// Its last battle ended on day 20, its lull of a week not yet past, its ground not changed hands.
		CWorld world = Fought(province => province <= 6);
		Assert.Equal(("Ongoing", null), Result(world.Read(22)));
	}

	[Fact]
	public void A_side_that_took_a_quarter_of_the_ground_fought_over_more_than_the_other_won_and_the_figures_are_behind_its_hint()
	{
		// Germany took four of the ten provinces fought over, and Poland took one of them back: its own again, no gain of its.
		CWorld world = Fought(province => province <= 5);
		world.Battle(3, 25, "POL", "GER", taken: true);
		(string text, string? hint) = Result(world.Read(60))!.Value;
		Assert.Equal("German victory", text);
		Assert.Equal("Judged by the ground: of the 10 provinces its battles were fought in, Germany took three and Poland none between its opening and"
			+ " two days after its last battle ended. A side wins where it took more than the other by a quarter of them, and by two at least; else the campaign is"
			+ " inconclusive.", hint);
		// A quarter of ten is two and a half: two provinces more is not enough, three are.
		Assert.Equal("Inconclusive", Result(Fought(province => province <= 3).Read(60))!.Value.Text);
		Assert.Equal("German victory", Result(Fought(province => province <= 4).Read(60))!.Value.Text);
	}

	[Fact]
	public void One_province_is_never_clearly_more_however_small_the_ground()
	{
		// Ten battles over two provinces, Germany taking one.
		var world = new CWorld();
		for (int i = 0; i < 10; i++)
		{
			world.Battle(2 + i % 2, 1 + 2 * i, "GER", "POL", taken: i == 9);
		}
		Assert.Equal("Inconclusive", Result(world.Read(60))!.Value.Text);
	}

	[Fact]
	public void A_faction_with_no_adjective_wins_by_its_name()
	{
		// Poland and the United Kingdom, both of the Allies, attack ten provinces Germany held as they opened and take six.
		var world = new CWorld(allies: true);
		for (int i = 0; i < 10; i++)
		{
			world.Battle(2 + i, 1 + 2 * i, "POL", "GER", taken: i < 6, beside: "ENG");
			if (i >= 6)
			{
				world.Row("province_controller", Day(0, 1), 2 + i, world.Of("POL"), world.Of("GER"));
			}
		}
		// Its name where an adjective stands, as an encyclopedia words a victory: never "Victory for the Allies".
		Assert.Equal("Allies victory", Result(world.Read(60))!.Value.Text);
	}

	[Fact]
	public void The_ground_is_read_before_the_war_ends_and_its_countries_leave_it()
	{
		// The war ends the hour after the last battle, its countries leaving it: Germany's three provinces are its side's at
		// the war's last hour, and no side's two days after the battle.
		CWorld world = Fought(province => province <= 4);
		foreach ((string tag, int attacking) in new[] { ("GER", 1), ("POL", 0), ("ENG", 0) })
		{
			world.Row("war_side", Day(20, 13), 1, world.Of(tag), attacking, 0, 0, 0);
		}
		world.Row("war_ended", Day(20, 13), 1, (int)ESettlement.Peace, world.Of("POL"), world.Of("GER"));
		(string text, string? hint) = Result(world.Read(60))!.Value;
		Assert.Equal("German victory", text);
		Assert.StartsWith("Judged by the ground: of the 10 provinces its battles were fought in, Germany took three and Poland none between its opening and the war's end.", hint);
	}

	[Fact]
	public void A_campaign_opened_soon_after_a_record_begun_at_a_load_has_no_result()
	{
		CWorld world = Fought(province => province <= 6);
		CGameState state = world.Read(60);
		state.Playthrough.BeganAtLoad = true;
		Assert.Null(Result(state));
	}
}
