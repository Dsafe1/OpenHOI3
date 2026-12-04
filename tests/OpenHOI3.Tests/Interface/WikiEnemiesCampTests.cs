using System;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A country's enemies (<see cref="CWikiRecord.Enemies"/>) counted as the rivalries count them (<c>CWikiRivals.In</c>): one
/// that stood in both camps of a battle is no enemy of it.
/// </summary>
public class WikiEnemiesCampTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");
	private static readonly CCountryTag Ita = new("ITA");

	private static long At(int month, int day) => (long)new CDate(1939, month, day).DayNumber * CGameState.HoursPerDay;

	[Fact]
	public void One_in_both_camps_of_a_battle_is_no_enemy_of_it()
	{
		var state = new CGameState(new CDate(1939, 8, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(2, "Warszawa", isSea: false) { Owner = Pol, Controller = Pol },
			},
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 },
				new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "", Capital = 2 },
				new CCountry { Tag = Ita, Name = "Italy", DefinitionFile = "" },
			});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var war = new CWar("Fall Weiss", new CDate(1939, 9, 1));
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		state.Wars.Add(war);
		state.Playthrough.Start(state);
		CPlaythrough record = state.Playthrough;
		int Of(string text) => record.Texts.Of(text);
		void Row(string table, long hour, params int[] figures) => record.TableNamed(table)!.Add(hour, figures);
		int ger = Of("GER"), pol = Of("POL"), ita = Of("ITA");
		Row("war_started", At(9, 1), 1, ger, pol);
		Row("war_side", At(9, 1), 1, ger, 1, 1);
		Row("war_side", At(9, 1), 1, pol, 0, 1);
		Row("battle_started", At(9, 10), 101, (int)ECombatKind.Land, 2, 30_000, 20_000, 0, 0, 0, 0, 0, 0, 0, 0);
		Row("battle_country", At(9, 12), 101, ger, 1);
		Row("battle_country", At(9, 12), 101, pol, 2);
		// Italy on both sides of the one battle.
		Row("battle_country", At(9, 12), 101, ita, 1);
		Row("battle_country", At(9, 12), 101, ita, 2);
		Row("battle_ended", At(9, 12), 101, (int)ECombatKind.Land, 2, 0, 0, 1, 0, 0, 1);
		state.SetClock(At(11, 1));
		var r = new CWikiRecord(state, new CWikiWords(key => key));

		Assert.Contains("ITA", r.CampCountries(101, 1));
		Assert.Contains("ITA", r.CampCountries(101, 2));
		var enemies = r.Enemies("GER");
		Assert.Equal(new[] { "POL" }, enemies.Select(e => e.Country));
		Assert.Equal(1, enemies[0].Battles);
		Assert.DoesNotContain(r.Enemies("POL"), e => e.Country == "ITA");
	}
}
