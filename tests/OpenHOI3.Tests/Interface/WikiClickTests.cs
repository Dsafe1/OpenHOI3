using System;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Messages;
using OpenHOI3.Interface.Messages;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The page an Alt and a click opens in the Wiki (<c>docs/mechanics/wiki.md</c>, section 1): the address made from what
/// the element clicked holds, a battle's by the number the record gave it - and, before it has one, its province's - and a
/// message's by what it tells, a battle's messages carrying it.
/// </summary>
public class WikiClickTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");

	private const int Poznan = 1;

	private static CMessageTypes Types()
	{
		return CMessageTypes.Read(ClausewitzParser.Parse(string.Concat(
			new[] { "ATTACKTHEM", "LANDBATTLEOVER", "EVENTHAPPENED" }
				.Select(name => name + " = { log = yes categories = \"cat_combat\" }\n"))), _ => { });
	}

	/// <summary>Germany and Poland, an enhanced game's record running, and a battle at Poznan begun after the record began.</summary>
	private static (CGameState State, CCombat Battle) Game(bool enhanced = true)
	{
		var state = new CGameState(new CDate(1939, 9, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				new CProvince(Poznan, "Poznan", isSea: false) { Owner = Pol, Controller = Pol },
			},
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" },
				new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "" },
			});
		if (enhanced)
		{
			state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		}
		state.Playthrough.Start(state);
		var battle = new CCombat(Poznan, ECombatKind.Land);
		battle.Attacker.Add(Division(state, Ger, 11));
		battle.Defender.Add(Division(state, Pol, 12));
		state.Combats.Add(battle);
		return (state, battle);
	}

	private static CUnit Division(CGameState state, CCountryTag owner, int id)
	{
		var unit = new CUnit(EUnitKind.Division, owner) { Id = id, Location = Poznan, Name = $"{id}. Division" };
		unit.SubUnits.Add(new CSubUnit(new CSubUnitType("infantry_brigade", EUnitBranch.Land))
		{
			Id = id * 10, Unit = unit, Name = "Infantry", Strength = CFixedPoint.Parse("3"),
		});
		state.Country(owner)!.Units.Add(unit);
		return unit;
	}

	/// <summary>An hour passed and read, as the tick's last step reads it.</summary>
	private static void Hour(CGameState state)
	{
		CDate before = state.Date;
		state.AdvanceOneHour();
		state.Playthrough.RunHour(state, before);
	}

	private static string? Address(CWikiAddress? address) => address?.ToString();

	[Fact]
	public void What_an_element_holds_makes_its_page_and_nothing_makes_none()
	{
		Assert.Equal("wiki://unit/22009", Address(CWikiTargets.Unit(22009)));
		Assert.Equal("wiki://province/2205", Address(CWikiTargets.Province(2205)));
		Assert.Equal("wiki://leader/993", Address(CWikiTargets.Leader(993)));
		Assert.Equal("wiki://country/GER", Address(CWikiTargets.Country(Ger)));
		Assert.Equal("wiki://battle/7", Address(CWikiTargets.Battle(7)));
		Assert.Null(CWikiTargets.Unit(0));
		Assert.Null(CWikiTargets.Province(0));
		Assert.Null(CWikiTargets.Leader(0));
		Assert.Null(CWikiTargets.Country(null));
		Assert.Null(CWikiTargets.Battle(0));
		// Each made address is read back as the same: the window's own parse takes it.
		Assert.Equal(CWikiTargets.Unit(22009), CWikiAddress.Parse("wiki://unit/22009"));
	}

	[Fact]
	public void A_ship_has_a_page_by_its_brigade_id_and_a_land_or_air_brigade_none()
	{
		var fleet = new CUnit(EUnitKind.Navy, Ger) { Id = 3 };
		var cruiser = new CSubUnit(new CSubUnitType("light_cruiser", EUnitBranch.Naval)) { Id = 31, Unit = fleet };
		var infantry = new CSubUnit(new CSubUnitType("infantry_brigade", EUnitBranch.Land)) { Id = 41 };
		var fighters = new CSubUnit(new CSubUnitType("interceptor", EUnitBranch.Air)) { Id = 51 };

		Assert.Equal("wiki://ship/31", Address(CWikiTargets.Ship(cruiser)));
		Assert.Null(CWikiTargets.Ship(infantry));
		Assert.Null(CWikiTargets.Ship(fighters));
	}

	[Fact]
	public void A_battle_fought_has_its_page_once_the_record_has_numbered_it_and_its_provinces_before()
	{
		(CGameState state, CCombat battle) = Game();

		// Begun in this hour: the record numbers it at the hour's end, and until then the province is the page.
		Assert.Equal(0, state.Playthrough.EngagementOf(battle));
		Assert.Equal("wiki://province/1", Address(CWikiTargets.Battle(state, battle)));

		Hour(state);
		int number = state.Playthrough.EngagementOf(battle);
		Assert.True(number > 0);
		Assert.Equal($"wiki://battle/{number}", Address(CWikiTargets.Battle(state, battle)));

		// Over, the record lets it go: the running battle's lookup has nothing more.
		state.Playthrough.BattleEnded(state, battle);
		Assert.Equal(0, state.Playthrough.EngagementOf(battle));
	}

	[Fact]
	public void A_faithful_game_numbers_no_battle_and_its_province_stands_for_it()
	{
		(CGameState state, CCombat battle) = Game(enhanced: false);

		Hour(state);

		Assert.Equal(0, state.Playthrough.EngagementOf(battle));
		Assert.Equal("wiki://province/1", Address(CWikiTargets.Battle(state, battle)));
	}

	[Fact]
	public void A_battles_messages_carry_it_the_begun_one_finding_its_number_later_the_decided_one_with_it()
	{
		(CGameState state, CCombat battle) = Game();
		CMessage begun = CMessages.CombatBegan(s => s, Types(), state, Ger, battle)!;

		Assert.Same(battle, begun.Combat);
		Assert.Equal(0, begun.Battle);
		// Clicked in the hour it began: the province.
		Assert.Equal("wiki://province/1", Address(CWikiTargets.Message(state, begun)));

		Hour(state);
		int number = state.Playthrough.EngagementOf(battle);
		// Clicked later, while it is fought: the battle, by the number the record has given it since.
		Assert.Equal($"wiki://battle/{number}", Address(CWikiTargets.Message(state, begun)));

		CMessage decided = CBattleOverMessages.BattleOver(s => s, Types(), state, Ger, battle, attackerLost: false)!;
		Assert.Equal(number, decided.Battle);
		state.Playthrough.BattleEnded(state, battle);
		// Over, the decided message keeps its battle; the begun one's is lost with the running battle, and its province is left.
		Assert.Equal($"wiki://battle/{number}", Address(CWikiTargets.Message(state, decided)));
		Assert.Equal("wiki://province/1", Address(CWikiTargets.Message(state, begun)));
	}

	[Fact]
	public void A_message_of_no_battle_opens_its_unit_else_its_province_else_its_first_country()
	{
		(CGameState state, _) = Game();
		CMessageType type = Types().Find("EVENTHAPPENED");

		var all = new CMessage(type, " 13:00, 1 September, 1939") { Unit = 11, Province = Poznan, FirstCountry = Ger };
		var placed = new CMessage(type, " 13:00, 1 September, 1939") { Province = Poznan, FirstCountry = Ger };
		var country = new CMessage(type, " 13:00, 1 September, 1939") { FirstCountry = Pol, SecondCountry = Ger };
		var nothing = new CMessage(type, " 13:00, 1 September, 1939");

		Assert.Equal("wiki://unit/11", Address(CWikiTargets.Message(state, all)));
		Assert.Equal("wiki://province/1", Address(CWikiTargets.Message(state, placed)));
		Assert.Equal("wiki://country/POL", Address(CWikiTargets.Message(state, country)));
		Assert.Null(CWikiTargets.Message(state, nothing));
	}
}
