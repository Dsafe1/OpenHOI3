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
using Xunit;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// What the record keeps once read so a page is quick (<c>docs/mechanics/wiki.md</c>, section 7, *Build times*): the rows
/// that moved units to a province, which the table keeps no index of, and a war's campaigns with the sideshows left out -
/// each the same as reading the table afresh, and the same asked twice.
/// </summary>
public class WikiSpeedTests
{
	private static readonly CCountryTag Ger = new("GER"), Pol = new("POL"), Swe = new("SWE");

	private static long Day(int day, int hour = 0) => ((long)new CDate(1939, 1, 1).DayNumber + day) * CGameState.HoursPerDay + hour;

	/// <summary>
	/// Germany at war with Poland and Sweden: five land battles against Poland at 1 to 5 a day apart, one against Sweden at
	/// 6, Sweden's land; a division (100) and a fleet (101) moving about. Read on day 50.
	/// </summary>
	private static CGameState State()
	{
		var provinces = new List<CProvince> { new(0, "", isSea: false) };
		for (int id = 1; id <= 8; id++)
		{
			provinces.Add(new CProvince(id, "P" + id, isSea: false) { Owner = id == 6 ? Swe : Ger, Controller = id == 6 ? Swe : Ger });
		}
		var state = new CGameState(new CDate(1939, 1, 1), provinces, new[]
		{
			new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 },
			new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "", Capital = 7 },
			new CCountry { Tag = Swe, Name = "Sweden", DefinitionFile = "", Capital = 8 },
		});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var war = new CWar("War");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		war.Defenders.Add(Swe);
		state.Wars.Add(war);
		state.Playthrough.Start(state);

		CPlaythrough record = state.Playthrough;
		int Of(string text) => record.Texts.Of(text);
		void Row(string table, long hour, params int[] figures) => record.TableNamed(table)!.Add(hour, figures);
		int ger = Of("GER"), pol = Of("POL"), swe = Of("SWE");
		Row("unit_created", Day(0), 100, ger, (int)EUnitKind.Division, 1, Of("infantry_brigade"), Of("1. Infanterie-Division"), 0);
		Row("unit_moved", Day(1), 100, 2);
		Row("unit_moved", Day(2), 100, 3);
		Row("unit_moved", Day(3), 100, 2);
		Row("unit_moved", Day(4), 101, 2);
		Row("unit_moved", Day(5), 100, 5);
		Row("war_started", Day(10), 1, ger, pol);
		for (int battle = 1; battle <= 6; battle++)
		{
			int enemy = battle == 6 ? swe : pol;
			Row("battle_started", Day(10 + battle), battle, (int)ECombatKind.Land, battle, 10_000, 8_000, 0, 0, 0, 0, 0, 0, 100, 100);
			Row("battle_country", Day(11 + battle), battle, ger, 1);
			Row("battle_country", Day(11 + battle), battle, enemy, 2);
			Row("battle_ended", Day(11 + battle), battle, (int)ECombatKind.Land, battle, 0, 0, 2, 0, 0, 1, 0, 0, 0);
		}
		state.SetClock(Day(50));
		return state;
	}

	[Fact]
	public void The_moves_to_a_province_are_the_rows_its_column_holds_in_order_and_grow_with_the_table()
	{
		CGameState state = State();
		var r = new CWikiRecord(state, new CWikiWords(key => key));
		CPlaythroughTable moved = r.T("unit_moved");
		int column = CWikiRecord.C(moved, "province");
		for (int province = 0; province <= 9; province++)
		{
			Assert.Equal(moved.Where(column, province), r.MovedTo(province).ToList());
		}
		Assert.Equal(new[] { 0, 2, 3 }, r.MovedTo(2).ToList());
		Assert.Equal(0, r.MovedTo(-1).Count);
		Assert.Equal(0, r.MovedTo(1_000).Count);

		// A row recorded after the first asking is in the next.
		moved.Add(Day(45), 100, 2);
		Assert.Equal(new[] { 0, 2, 3, 5 }, r.MovedTo(2).ToList());
	}

	[Fact]
	public void A_wars_campaigns_and_its_sideshows_are_the_same_asked_twice()
	{
		var r = new CWikiRecord(State(), new CWikiWords(key => key));
		var first = r.Campaigns(1, out int smaller);
		// Five battles on one land are a campaign; the one on Sweden's, a sixth of the war's, is a sideshow.
		Assert.Single(first);
		Assert.Equal(new[] { 1, 2, 3, 4, 5 }, first[0].Battles);
		Assert.Equal(1, smaller);
		var again = r.Campaigns(1, out int smallerAgain);
		Assert.Same(first, again);
		Assert.Equal(1, smallerAgain);
		Assert.Same(first[0], r.CampaignOf(3));
		Assert.Null(r.CampaignOf(6));
	}
}
