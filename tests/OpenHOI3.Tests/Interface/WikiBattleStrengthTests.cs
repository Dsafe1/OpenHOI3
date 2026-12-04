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
/// A land battle's strength in its infobox (<c>docs/mechanics/wiki.md</c>, section 4, the battle page): each side's men as
/// its first engagement began, and, where it was larger, the most at the start of any day of its fighting
/// (<c>battle_day</c>) - not the side as the battle ended, and none where the record holds no day of it.
/// </summary>
public class WikiBattleStrengthTests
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

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	/// <summary>
	/// A German division attacks a Polish one at Mlawa, 3,000 men against 3,000; a second German division joins before the
	/// second day, and a third in the battle's last hour, after the last day began. With <paramref name="days"/> false the
	/// record is told no day of it, as a save from before the days were kept.
	/// </summary>
	private static CWikiPage Page(bool days)
	{
		var state = new CGameState(new CDate(1939, 9, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Mlawa", isSea: false) { Owner = Pol, Controller = Pol } },
			new[] { new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" }, new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "" } });
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var infantry = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		CUnit Division(CCountryTag owner, int id)
		{
			var unit = new CUnit(EUnitKind.Division, owner) { Id = id, Location = 1, Name = owner.Value + id };
			unit.SubUnits.Add(new CSubUnit(infantry) { Id = id * 10, Unit = unit, Strength = CFixedPoint.FromInt(30) });
			state.Country(owner)!.Units.Add(unit);
			return unit;
		}
		CUnit german = Division(Ger, 1), polish = Division(Pol, 2);
		state.Playthrough.Start(state);
		var war = new CWar("Fall Weiss");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		state.Wars.Add(war);
		var battle = new CCombat(1, ECombatKind.Land);
		battle.Attacker.Add(german);
		battle.Defender.Add(polish);
		state.Combats.Add(battle);
		state.Playthrough.RunHour(state, state.Date);
		void Day(int duration)
		{
			battle.Duration = duration;
			if (days)
			{
				CBattleTrace.Hour(state, battle);
			}
		}
		Day(0);
		battle.Attacker.Add(Division(Ger, 3));
		Day(24);
		polish.SubUnits[0].Strength = CFixedPoint.FromInt(20);
		Day(48);
		battle.Attacker.Add(Division(Ger, 4));
		battle.Duration = 50;
		battle.IsConcluded = true;
		battle.AttackerLost = true;
		state.Playthrough.BattleEnded(state, battle);
		state.Combats.Remove(battle);
		return new CWiki(Localise).Page(state, new CWikiAddress(EWikiKind.Battle, "1"))!;
	}

	[Fact]
	public void The_infobox_gives_the_start_and_the_most_at_a_days_start_not_the_end()
	{
		CWikiPage page = Page(days: true);
		int band = page.Infobox.FindIndex(row => row.Band && row.Label == "Strength");
		CWikiInfoRow strength = page.Infobox[band + 1];
		// 9,000 Germans stood as it ended, after the last day began: not a day's start, and not counted.
		Assert.Equal("3,000 men at the start\n6,000 men at most", Says(strength.Left!));
		// The Poles were never more than at the start: no second line.
		Assert.Equal("3,000 men at the start", Says(strength.Right!));
		string background = string.Concat(page.Sections.Single(s => s.Heading == "Background").Blocks.SelectMany(b => b.Paragraph ?? new()).Select(r => r.Text));
		Assert.Contains("The German attack opened with 3,000 troops; 3,000 Polish troops held the ground. "
			+ "At the start of a day of fighting, the German troops numbered at most 6,000, the Polish 3,000.", background);
	}

	[Fact]
	public void A_battle_the_record_kept_no_days_of_gives_the_start_alone()
	{
		CWikiPage page = Page(days: false);
		int band = page.Infobox.FindIndex(row => row.Band && row.Label == "Strength");
		Assert.Equal("3,000 men at the start", Says(page.Infobox[band + 1].Left!));
		Assert.Equal("3,000 men at the start", Says(page.Infobox[band + 1].Right!));
		string background = string.Concat(page.Sections.Single(s => s.Heading == "Background").Blocks.SelectMany(b => b.Paragraph ?? new()).Select(r => r.Text));
		Assert.DoesNotContain("at most", background);
	}
}
