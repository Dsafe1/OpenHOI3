using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A land battle's Analysis (<c>docs/mechanics/wiki.md</c>, section 4): what took the most of each side's attack and what
/// added to it, as shares of what its units brought; the shots landed against the dice's average; the factors by the
/// game's names, a key with no text shown as it is; and no section for a battle the record has no account of.
/// </summary>
public class WikiBattleAnalysisTests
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
		"BM_NIGHT_MODIFIER" => "Night Modifier",
		_ => key,
	};

	/// <summary>A German attack on Mlawa, two hours of it told to the record as a battle's hour tells it, or none.</summary>
	private static CWikiPage Page(bool told)
	{
		var state = new CGameState(new CDate(1939, 9, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Mlawa", isSea: false) { Owner = Pol, Controller = Pol } },
			new[] { new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" }, new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "" } },
			defines: Defines());
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var infantry = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		infantry.Stats.Values.Set(CSubUnitStats.Toughness, CFixedPoint.FromInt(3));
		infantry.Stats.Values.Set(CUnitTotals.Defensiveness, CFixedPoint.FromInt(4));
		CUnit Division(CCountryTag owner, int id)
		{
			var unit = new CUnit(EUnitKind.Division, owner) { Id = id, Location = 1, Name = owner.Value + id };
			var brigade = new CSubUnit(infantry) { Id = id * 10, Unit = unit, Strength = CFixedPoint.FromInt(300) };
			brigade.Stats.CopyFrom(infantry.Stats);
			unit.SubUnits.Add(brigade);
			state.Country(owner)!.Units.Add(unit);
			return unit;
		}
		CUnit german = Division(Ger, 1), polish = Division(Pol, 2);
		state.Playthrough.Start(state);
		var war = new CWar("Fall Weiss");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		state.Wars.Add(war);
		state.Playthrough.RunHour(state, state.Date);
		var battle = new CCombat(1, ECombatKind.Land);
		battle.Attacker.Add(german);
		battle.Defender.Add(polish);
		state.Combats.Add(battle);
		german.CombatModifiers.Add(new CCombatModifier(ECombatModifier.River, new CFixedPoint(-500), new CFixedPoint(-500)));
		german.CombatModifiers.Add(new CCombatModifier(ECombatModifier.Night, new CFixedPoint(-500), CFixedPoint.Zero));
		german.CombatAttack = new CFixedPoint(250);
		german.CombatDefence = new CFixedPoint(500);
		polish.CombatModifiers.Add(new CCombatModifier(ECombatModifier.DugIn, new CFixedPoint(200), new CFixedPoint(200)));
		polish.CombatAttack = new CFixedPoint(1200);
		polish.CombatDefence = new CFixedPoint(1200);
		for (int hour = 0; told && hour < 2; hour++)
		{
			CBattleTrace.Fired(state, battle, battle.Attacker, german, 8000, 250);
			CBattleTrace.Fired(state, battle, battle.Defender, polish, 5000, 1200);
			// Twenty shots a side, each met with a defence of 30 at the better chance: 30 in a hundred land on average.
			for (int shot = 0; shot < 20; shot++)
			{
				CBattleTrace.Shot(state, battle, battle.Attacker, polish, 30_000, 0, landed: shot < 8);
				CBattleTrace.Shot(state, battle, battle.Defender, german, 30_000, 0, landed: shot < 5);
			}
		}
		battle.IsConcluded = true;
		battle.AttackerLost = true;
		state.Playthrough.BattleEnded(state, battle);
		state.Combats.Remove(battle);
		return new CWiki(Localise).Page(state, new CWikiAddress(EWikiKind.Battle, "1"))!;
	}

	/// <summary>The base game's chances to avoid a hit: 70 in a hundred while the defence lasts, 48 after.</summary>
	private static CDefines Defines()
	{
		var defines = new CDefines();
		defines.Set(CManpower.MilitarySection, CLandFire.ChanceToAvoid, CFixedPoint.FromInt(70));
		defines.Set(CManpower.MilitarySection, CLandFire.ChanceToAvoidUndefended, CFixedPoint.FromInt(48));
		return defines;
	}

	private static string Text(CWikiBlock block) => string.Concat((block.Paragraph ?? new()).Select(r => r.Text));

	[Fact]
	public void The_analysis_says_what_took_and_added_to_each_sides_attack_and_how_the_dice_fell()
	{
		CWikiSection analysis = Page(told: true).Sections.Single(s => s.Heading == "Analysis");
		List<string> paragraphs = analysis.Blocks.Where(b => b.Paragraph is not null).Select(Text).ToList();
		Assert.Equal("The German units fired 25% of the attack they brought. The largest cuts came from the river crossing (−50%) and the night (−50%). "
			+ "The Polish units fired 120% of the attack they brought. The largest addition came from digging in (+20%). "
			+ "Each figure is the factor's average over the hours it applied in.", paragraphs[0]);
		// 40 shots a side at 30 in a hundred: 12 hits on average; the Germans landed 16, the Poles 10.
		Assert.Equal("The German units landed 16 of their 40 shots where the dice average 12, 33% more. "
			+ "The Polish units landed 10 of their 40 shots where the dice average 12, 17% fewer.", paragraphs[1]);
		CWikiTable german = analysis.Blocks.Single(b => b.Subheading == "German" && b.Table is not null).Table!;
		List<string> Row(int i) => german.Rows[i].Cells.Select(c => string.Concat(c.Select(r => r.Text))).ToList();
		// Toughness is counted twice in a unit's figure, the original's: 6 shots met an hour.
		Assert.Equal(new[] { "Brought by its units", "2", "–", "16", "12" }, Row(0));
		// The game's order: the river first, then the night; a key with no text shown as it is.
		Assert.Equal(new[] { "BM_RIVER_PENALTY", "2", "−50%", "−8", "−6" }, Row(1));
		Assert.Equal(new[] { "Night Modifier", "2", "−50%", "−4", "–" }, Row(2));
		Assert.Equal(new[] { "Fired, and could meet", "", "", "4", "6" }, Row(3));
		Assert.True(german.Rows[3].Total);
	}

	[Fact]
	public void A_battle_the_record_has_no_account_of_has_no_analysis()
	{
		Assert.DoesNotContain(Page(told: false).Sections, s => s.Heading == "Analysis");
	}
}
