using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Saves;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The wars the playthrough record finds over, or left, as it begins or goes on from a save
/// (<c>docs/mechanics/playthrough.md</c>, section 2): a war with a side empty and no end told is written as over before the
/// record, once; a country entering a loaded game takes off its wars for owning no land is told as leaving at the load,
/// as it would have been with the record going on, and a second load tells nothing more.
/// </summary>
public class PlaythroughWarsFoundOverTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");
	private static readonly CCountryTag Cze = new("CZE");

	/// <summary>
	/// Germany, Poland and Czechoslovakia, a province each, with Germany at war with Poland and Czechoslovakia in the first
	/// war and with Czechoslovakia alone in the second.
	/// </summary>
	private static CGameState World()
	{
		var state = new CGameState(new CDate(1939, 9, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(2, "Warszawa", isSea: false) { Owner = Pol, Controller = Pol },
				new CProvince(3, "Praha", isSea: false) { Owner = Cze, Controller = Cze },
			},
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 },
				new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "", Capital = 2 },
				new CCountry { Tag = Cze, Name = "Czechoslovakia", DefinitionFile = "", Capital = 3 },
			});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var first = new CWar("first");
		state.Wars.Add(first);
		CWarSides.Join(state, first, Ger, attacking: true);
		CWarSides.Join(state, first, Pol, attacking: false);
		CWarSides.Join(state, first, Cze, attacking: false);
		var second = new CWar("second");
		state.Wars.Add(second);
		CWarSides.Join(state, second, Ger, attacking: true);
		CWarSides.Join(state, second, Cze, attacking: false);
		return state;
	}

	/// <summary>Prague given to Germany with no annexation: Czechoslovakia owns nothing and stays on its wars, as the game keeps it.</summary>
	private static void PragueToGermany(CGameState state)
	{
		CProvince praha = state.Province(3);
		praha.Owner = Ger;
		praha.Controller = Ger;
	}

	private static void Hour(CGameState state)
	{
		CDate before = state.Date;
		state.AdvanceOneHour();
		state.Playthrough.RunHour(state, before);
	}

	private static CPlaythroughTable T(CGameState state, string name) => state.Playthrough.TableNamed(name)!;

	/// <summary>Every row of every table, its texts as texts: two records alike are alike here.</summary>
	private static List<string> Rows(CGameState state)
	{
		var rows = new List<string>();
		foreach (CPlaythroughTable table in state.Playthrough.Tables)
		{
			for (int row = 0; row < table.Count; row++)
			{
				rows.Add(table.Name + " " + table.Hours[row] + ": " + string.Join(",", Enumerable.Range(0, table.Columns.Length)
					.Select(c => table.IsText[c] ? state.Playthrough.Texts.Text(table[row, c]) : table[row, c].ToString())));
			}
		}
		return rows;
	}

	private static List<string> Rows(CGameState state, string table) =>
		Rows(state).Where(row => row.StartsWith(table + " ", StringComparison.Ordinal)).ToList();

	private static string Save(CGameState state)
	{
		var writer = new CSaveTextWriter();
		CSavePlaythrough.Write(writer, state);
		return writer.Text;
	}

	/// <summary>
	/// The save read into a game made as the save's, as the loader reads and enters it: forgotten, read, the wars' sides
	/// kept, the landless taken off their wars, and the record started - the sides not kept, as a loader before
	/// 2026-12-07 entered it, where <paramref name="keepSides"/> is false.
	/// </summary>
	private static CGameState Load(string save, long hour, Action<CGameState> asSaved, bool keepSides = true)
	{
		CGameState loaded = World();
		while (loaded.TotalHours < hour)
		{
			loaded.AdvanceOneHour();
		}
		asSaved(loaded);
		loaded.Playthrough.Clear();
		var report = new CSaveReport();
		CSavePlaythrough.Read(loaded, ClausewitzParser.Parse(save).Children.Single(node => node.Key == CSavePlaythrough.Key), report);
		Assert.Empty(report.UnreadKeys);
		if (keepSides)
		{
			loaded.Playthrough.KeepSidesAtEntry(loaded);
		}
		CWarSides.RemoveLandless(loaded);
		loaded.Playthrough.Start(loaded);
		return loaded;
	}

	/// <summary>The record begun, an hour played, Prague handed to Germany and an hour more: Czechoslovakia owns nothing and is on both wars still.</summary>
	private static CGameState Played()
	{
		CGameState state = World();
		state.Playthrough.Start(state);
		Hour(state);
		PragueToGermany(state);
		Hour(state);
		Assert.Contains(Cze, state.Wars[1].Defenders);
		Assert.Empty(Rows(state, "war_side"));
		return state;
	}

	[Fact]
	public void A_war_over_as_the_record_begins_is_written_over_before_it_at_its_first_hour_and_never_again()
	{
		CGameState state = World();
		// Czechoslovakia gone from the second war before anything was recorded, as in a save from before the record: its
		// side is empty, and the game keeps the war.
		CWarSides.Leave(state, state.Wars[1], Cze);
		state.Playthrough.Start(state);
		long first = state.TotalHours;

		CPlaythroughTable ended = T(state, "war_ended");
		Assert.Equal(new[] { $"war_ended {first}: 2,{(int)ESettlement.BeforeRecord},," }, Rows(state, "war_ended"));
		Assert.Empty(Rows(state, "war_side"));

		// The hour's look finds nothing new, and a save and load writes it no second time.
		Hour(state);
		Hour(state);
		Assert.Equal(1, ended.Count);
		CGameState loaded = Load(Save(state), state.TotalHours, game => CWarSides.Leave(game, game.Wars[1], Cze));
		Assert.Equal(Rows(state), Rows(loaded));
	}

	[Fact]
	public void A_country_entering_a_load_takes_off_its_wars_is_told_leaving_at_the_load_as_with_the_record_going_on()
	{
		CGameState straight = Played();
		string save = Save(straight);
		long load = straight.TotalHours;

		CGameState loaded = Load(save, load, PragueToGermany);
		// What the record tells where the entry is run with it going on: Czechoslovakia leaving each war, how and by whom not
		// known, and the second war's end, its side emptied by that leaving.
		CWarSides.RemoveLandless(straight);
		Assert.Equal(new[]
		{
			$"war_side {load}: 1,CZE,0,0,{(int)ESettlement.Unknown},",
			$"war_side {load}: 2,CZE,0,0,{(int)ESettlement.Unknown},",
		}, Rows(straight, "war_side"));
		Assert.Equal(new[] { $"war_ended {load}: 2,{(int)ESettlement.Unknown},CZE," }, Rows(straight, "war_ended"));
		Assert.Equal(Rows(straight), Rows(loaded));

		// Nothing told again at the next hour.
		Hour(straight);
		Hour(loaded);
		Assert.Equal(Rows(straight), Rows(loaded));
	}

	[Fact]
	public void A_second_load_tells_nothing_more()
	{
		CGameState played = Played();
		CGameState once = Load(Save(played), played.TotalHours, PragueToGermany);
		Hour(once);
		List<string> told = Rows(once);

		CGameState twice = Load(Save(once), once.TotalHours, game =>
		{
			PragueToGermany(game);
			CWarSides.RemoveLandless(game);
		});
		Assert.Equal(told, Rows(twice));
		Hour(once);
		Hour(twice);
		Assert.Equal(Rows(once), Rows(twice));
	}

	[Fact]
	public void A_war_a_record_holds_as_over_with_no_end_told_is_written_over_before_it_at_the_load()
	{
		// Entered as before the sides were kept: Czechoslovakia taken off with nothing told, the second war over in memory alone.
		CGameState played = Played();
		CGameState old = Load(Save(played), played.TotalHours, PragueToGermany, keepSides: false);
		long load = played.TotalHours;

		Assert.Empty(Rows(old, "war_side"));
		Assert.Equal(new[] { $"war_ended {load}: 2,{(int)ESettlement.BeforeRecord},," }, Rows(old, "war_ended"));
		Hour(old);
		Assert.Single(Rows(old, "war_ended"));
	}
}
