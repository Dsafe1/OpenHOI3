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

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A battle's days told as the maintainer asked (<c>docs/mechanics/wiki.md</c>, section 4, the battle page): three days
/// or more one after another as a span, and a long scatter of them counted between its first and last.
/// </summary>
public class WikiBattleDaysTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"POL" => "Poland",
		"GER_ADJ" => "German",
		"POL_ADJ" => "Polish",
		"BATTLE_OF" => "Battle of",
		_ => key,
	};

	/// <summary>A German division's attacks on a Polish one at Mlawa, each beaten off, on the days given from 1 September 1939.</summary>
	private static string Course(IEnumerable<int> days)
	{
		var state = new CGameState(new CDate(1939, 9, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Mlawa", isSea: false) { Owner = Pol, Controller = Pol } },
			new[] { new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" }, new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "" } });
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var infantry = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		CUnit Division(CCountryTag owner, int id)
		{
			var unit = new CUnit(EUnitKind.Division, owner) { Id = id, Location = 1, Name = owner.Value + id };
			unit.SubUnits.Add(new CSubUnit(infantry) { Id = id * 10, Unit = unit, Strength = CFixedPoint.FromInt(300) });
			state.Country(owner)!.Units.Add(unit);
			return unit;
		}
		CUnit german = Division(Ger, 1), polish = Division(Pol, 2);
		state.Playthrough.Start(state);
		long start = state.TotalHours;
		var war = new CWar("Fall Weiss");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		state.Wars.Add(war);
		state.Playthrough.RunHour(state, state.Date);
		foreach (int day in days)
		{
			state.SetClock(start + day * 24 + 1);
			var battle = new CCombat(1, ECombatKind.Land);
			battle.Attacker.Add(german);
			battle.Defender.Add(polish);
			state.Combats.Add(battle);
			CStrengthTrace.Lost(state, german.SubUnits[0], 100, ELossCause.Combat, battle);
			state.SetClock(start + day * 24 + 12);
			battle.IsConcluded = true;
			battle.AttackerLost = true;
			state.Playthrough.BattleEnded(state, battle);
			state.Combats.Remove(battle);
		}
		CWikiPage page = new CWiki(Localise).Page(state, new CWikiAddress(EWikiKind.Battle, "1"))!;
		return string.Concat(page.Sections.Single(s => s.Heading == "Battle").Blocks.SelectMany(b => b.Paragraph ?? new()).Select(r => r.Text));
	}

	[Fact]
	public void Three_days_or_more_running_are_a_span_across_a_month_too()
	{
		// 21 September, then 22-24 September, 26 September, 28 September - 3 October.
		int[] days = { 20, 21, 22, 23, 25, 27, 28, 29, 30, 31, 32 };
		Assert.StartsWith("On 21 September 1939 German forces attacked the Polish positions and were thrown back. "
			+ "On 22–24, 26 and 28 September – 3 October they attacked again but were beaten off each time.", Course(days));
		// A span across months names its end month though more days of it follow.
		Assert.StartsWith("On 21 September 1939 German forces attacked the Polish positions and were thrown back. "
			+ "On 28 September – 3 October, 5 and 7 October they attacked again", Course(new[] { 20, 27, 28, 29, 30, 31, 32, 34, 36 }));
		// Two days running are named, not a span.
		Assert.StartsWith("On 1 September 1939 German forces attacked the Polish positions and were thrown back. "
			+ "On 3, 4 and 6 September they attacked again", Course(new[] { 0, 2, 3, 5 }));
	}

	[Fact]
	public void A_long_scatter_of_days_is_counted_between_its_first_and_last()
	{
		// Every third day for twelve attacks after the first.
		int[] days = Enumerable.Range(0, 13).Select(i => i * 3).ToArray();
		Assert.StartsWith("On 1 September 1939 German forces attacked the Polish positions and were thrown back. "
			+ "On 12 days from 4 September 1939 to 7 October 1939 they attacked again but were beaten off each time.", Course(days));
	}
}
