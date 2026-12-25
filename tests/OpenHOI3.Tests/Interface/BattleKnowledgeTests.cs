using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using OpenHOI3.Interface.Map;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Diplomacy;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// That the battles on the map tell the player no more than the rest of the interface does (<c>docs/mechanics/mapbattles.md</c>,
/// section 1): beside each figure stands where else he reads it.
/// </summary>
public class BattleKnowledgeTests
{
	private static readonly CCountryTag Ger = new("GER"), Ita = new("ITA"), Slo = new("SLO"), Fin = new("FIN"), Eng = new("ENG"), Swe = new("SWE");
	private const int Rome = 1, Tobruk = 2, Malta = 3, Sea = 4;

	/// <summary>Germany is played: Italy is in its faction, Slovakia its puppet, Finland allied to it; England the enemy, Sweden a stranger.</summary>
	private static CGameState State()
	{
		var countries = new[] { Ger, Ita, Slo, Fin, Eng, Swe }.Select(tag => new CCountry { Tag = tag, Name = tag.Value, DefinitionFile = "", Capital = Rome }).ToArray();
		var state = new CGameState(new CDate(1940, 1, 1),
			new[]
			{
				new CProvince(0, "", isSea: false), new CProvince(Rome, "Rome", isSea: false), new CProvince(Tobruk, "Tobruk", isSea: false),
				new CProvince(Malta, "Malta", isSea: false), new CProvince(Sea, "Sea", isSea: true),
			}, countries, defines: new CDefines());
		state.Country(Ger)!.Faction = state.Country(Ita)!.Faction = "axis";
		state.Country(Eng)!.Faction = "allies";
		state.Country(Slo)!.Overlord = Ger;
		state.Alliances.Add(new CAlliance(Ger, Fin));
		return state;
	}

	private static void Know(CGameState state, int province, int level) => state.Province(province).Intel[state.Country(Ger)!.Index] = (byte)level;

	private static CUnit Unit(CGameState state, CCountryTag owner, int province, EUnitKind kind = EUnitKind.Division, params string[] types)
	{
		var unit = new CUnit(kind, owner) { Id = ++state.LastUnitId, Location = province };
		foreach (string key in types.Length > 0 ? types : new[] { "infantry_brigade" })
		{
			var type = new CSubUnitType(key, kind == EUnitKind.Air ? EUnitBranch.Air : kind == EUnitKind.Navy ? EUnitBranch.Naval : EUnitBranch.Land);
			type.Flags["is_armor"] = key == "tank";
			unit.SubUnits.Add(new CSubUnit(type) { Id = ++state.LastUnitId, Unit = unit, Organisation = CFixedPoint.Parse("30"), Strength = CFixedPoint.Parse("30") });
		}
		return unit;
	}

	private static CCombat Battle(CGameState state, ECombatKind kind, int province, CUnit attacker, params CUnit[] defenders)
	{
		var combat = new CCombat(province, kind) { Duration = CCombats.LeastHours, HasBegun = true };
		state.Combats.Add(combat);
		combat.Attacker.Add(attacker);
		foreach (CUnit unit in defenders)
		{
			combat.Defender.Add(unit);
		}
		return combat;
	}

	private static List<CBattleScene> Read(CGameState state, CCountryTag? player = null)
	{
		var scenes = new List<CBattleScene>();
		CBattleScenes.Read(state, player ?? Ger, unit => new Vector2(unit.Location * 20f, 0f), province => new Vector2(province * 20f, 0f), _ => true, 1000f, scenes);
		return scenes;
	}

	private static readonly ECombatKind[] Kinds = { ECombatKind.Land, ECombatKind.Naval, ECombatKind.Air, ECombatKind.GroundBombing, ECombatKind.LandBombing, ECombatKind.NavalBombing };

	private static CCombat Of(CGameState state, ECombatKind kind, CCountryTag attacks, CCountryTag defends)
	{
		int where = kind == ECombatKind.Naval ? Sea : Tobruk;
		EUnitKind attacker = kind == ECombatKind.Land ? EUnitKind.Division : kind == ECombatKind.Naval ? EUnitKind.Navy : EUnitKind.Air;
		EUnitKind defender = kind is ECombatKind.Naval or ECombatKind.NavalBombing ? EUnitKind.Navy : kind == ECombatKind.Air ? EUnitKind.Air : EUnitKind.Division;
		if (kind != ECombatKind.GroundBombing)
		{
			return Battle(state, kind, where, Unit(state, attacks, kind == ECombatKind.Land ? Rome : where, attacker), Unit(state, defends, where, defender));
		}
		state.Province(where).Controller = defends;
		CCombat bombing = Battle(state, kind, where, Unit(state, attacks, where, attacker));
		bombing.Defender.AddCountry(defends);
		return bombing;
	}

	[Fact]
	public void A_raid_on_a_convoy_is_shown_to_nobody()
	{
		CGameState state = State();
		Know(state, Sea, 9);
		foreach (ECombatKind kind in new[] { ECombatKind.Naval, ECombatKind.NavalBombing })
		{
			var raid = new CCombat(Sea, kind) { IsConvoyBattle = true, HasBegun = true, Duration = 5 };
			state.Combats.Add(raid);
			raid.Attacker.Add(Unit(state, Eng, Sea, EUnitKind.Navy));
			raid.Defender.Add(Unit(state, Ger, Sea, EUnitKind.Navy));
		}
		Assert.Empty(Read(state));
		Assert.Empty(Read(state, Eng));
	}

	[Fact]
	public void A_fight_is_not_shown_before_the_player_is_told_of_it()
	{
		foreach (ECombatKind kind in Kinds)
		{
			CGameState state = State();
			CCombat combat = Of(state, kind, Eng, Ger);
			Assert.Single(Read(state));
			(combat.HasBegun, combat.Duration) = (false, 0);
			Assert.Empty(Read(state));
			// On land the marker's fourth hour, and not the message's first.
			(combat.HasBegun, combat.Duration) = (true, 3);
			Assert.Equal(kind == ECombatKind.Land ? 0 : 1, Read(state).Count);
			combat.Duration = 4;
			combat.IsConcluded = true;
			Assert.Empty(Read(state));
		}
	}

	[Fact]
	public void A_fight_without_a_marker_goes_with_the_players_last_unit_in_it()
	{
		foreach (ECombatKind kind in new[] { ECombatKind.Land, ECombatKind.Naval, ECombatKind.Air })
		{
			CGameState state = State();
			int where = kind == ECombatKind.Naval ? Sea : Tobruk;
			EUnitKind arm = kind == ECombatKind.Land ? EUnitKind.Division : kind == ECombatKind.Naval ? EUnitKind.Navy : EUnitKind.Air;
			CUnit ours = Unit(state, Ger, where, arm);
			CCombat combat = Battle(state, kind, where, Unit(state, Eng, where, arm), ours, Unit(state, Swe, where, arm));
			Assert.Single(Read(state));
			combat.Defender.Remove(state, ours);
			// A land battle keeps its marker, and so its window.
			Assert.Equal(CCombatViewText.HasMarker(combat) && CCombatViewText.TakesPart(combat, Ger) ? 1 : 0, Read(state).Count);
			Assert.Equal(kind == ECombatKind.Land ? 1 : 0, Read(state).Count);
		}
	}

	[Fact]
	public void The_size_of_the_players_own_battle_is_what_its_window_and_message_count()
	{
		CGameState state = State();
		// He knows nothing of the sea they come from: the counter is not on his map.
		CUnit enemy = Unit(state, Eng, Sea, EUnitKind.Division, "tank", "tank", "heavy_artillery");
		CCombat landing = Battle(state, ECombatKind.Land, Tobruk, enemy, Unit(state, Ger, Tobruk));
		Assert.Equal(0, CUnitIntel.Level(state, enemy, Ger));
		string Told(string key) => key == "UNIT_ATTACK_INFO_ARMY" ? "$BRIG$" : key;
		Assert.Equal(("3", "1"), (CBattleRowTooltip.Summary(Told, landing.Attacker), CBattleRowTooltip.Summary(Told, landing.Defender)));
		CBattleScene scene = Assert.Single(Read(state));
		Assert.Equal(CBattleScenes.SizeOf(4f, 16f), scene.Size, 4);
		Assert.Equal("Sea", CCombatViewText.Location(state, enemy));
		Assert.Equal((Sea, true, false), (scene.Key.From, scene.FromTheSea, scene.OfFriends));
		// What they are his window's "?" does not say, nor does the fire.
		Assert.Equal(CUnitIntel.UnknownType, CCombatViewText.CounterKey(state, enemy, Ger));
		Assert.Equal((0f, 0f), (scene.Guns, scene.Armour));
		Assert.Equal(CCombatViewText.Share(landing) / 1000f, scene.Share, 4);

		CCombat fleets = Battle(state, ECombatKind.Naval, Sea, Unit(state, Eng, Sea, EUnitKind.Navy, "cruiser", "cruiser"), Unit(state, Ger, Sea, EUnitKind.Navy));
		Assert.Equal((2, 1), (CCombatViewText.Ships(fleets.Attacker), CCombatViewText.Ships(fleets.Defender)));
		Assert.Equal(CBattleScenes.SizeOf(3f, 10f), Read(state)[1].Size, 4);
	}

	[Theory]
	[InlineData(2, false, false)]
	[InlineData(3, false, true)]    // the counter shows its first brigade's type; that a gun is with it the tooltip does not say
	[InlineData(5, false, true)]
	[InlineData(6, true, true)]     // the tooltip counts the brigades by type
	public void Guns_and_tanks_are_told_as_far_as_the_counter_tells_them(int level, bool guns, bool armour)
	{
		CGameState state = State();
		Know(state, Rome, level);
		Battle(state, ECombatKind.Land, Tobruk, Unit(state, Eng, Rome, EUnitKind.Division, "tank", "heavy_artillery"), Unit(state, Ger, Tobruk));
		CBattleScene scene = Assert.Single(Read(state));
		Assert.Equal((guns, armour), (scene.Guns > 0f, scene.Armour > 0f));
	}

	[Fact]
	public void A_friends_fight_of_every_kind_is_shown_where_the_player_sees_the_province()
	{
		foreach (ECombatKind kind in Kinds)
		{
			foreach (CCountryTag friend in new[] { Ita, Slo, Fin })
			{
				foreach (bool attacks in new[] { false, true })
				{
					CGameState state = State();
					Of(state, kind, attacks ? friend : Eng, attacks ? Eng : friend);
					Assert.Empty(Read(state));
					foreach (int level in new[] { 1, 2 })
					{
						foreach (int province in new[] { Rome, Tobruk, Sea })
						{
							Know(state, province, level);
						}
						List<CBattleScene> scenes = Read(state);
						Assert.Equal(level - 1, scenes.Count);
						Assert.All(scenes, scene => Assert.Equal((true, !attacks), (scene.OfFriends, scene.Defends)));
					}
				}
			}
		}
	}

	[Fact]
	public void The_fights_of_strangers_and_of_the_enemy_with_them_are_shown_to_nobody_else()
	{
		foreach (ECombatKind kind in Kinds)
		{
			CGameState state = State();
			foreach (int province in new[] { Rome, Tobruk, Sea })
			{
				Know(state, province, 9);
			}
			Of(state, kind, Eng, Swe);
			Assert.Empty(Read(state));
			Assert.Single(Read(state, Swe));
			var none = new List<CBattleScene> { default };
			CBattleScenes.Read(state, null, _ => default, _ => default, _ => true, 1000f, none);
			Assert.Empty(none);
		}
	}

	[Fact]
	public void A_friends_land_battle_waits_for_its_fourth_hour()
	{
		CGameState state = State();
		Know(state, Rome, 9);
		Know(state, Tobruk, 9);
		CCombat combat = Of(state, ECombatKind.Land, Ita, Eng);
		combat.Duration = 3;
		Assert.Empty(Read(state));
		combat.Duration = 4;
		Assert.Single(Read(state));
	}

	[Fact]
	public void Who_wins_a_friends_battle_is_told_where_the_strength_of_all_of_it_is()
	{
		CGameState state = State();
		Know(state, Rome, 9);
		Know(state, Tobruk, 7);
		CUnit enemy = Unit(state, Eng, Tobruk, EUnitKind.Division, "infantry_brigade", "infantry_brigade", "infantry_brigade");
		CCombat combat = Battle(state, ECombatKind.Land, Tobruk, Unit(state, Ita, Rome), enemy);
		float share = CCombatViewText.Share(combat) / 1000f;
		Assert.True(share < 0.4f);
		Assert.Equal(0.5f, Assert.Single(Read(state)).Share);
		Assert.Equal(share, Assert.Single(Read(state, Ita)).Share, 4);
		Know(state, Tobruk, 8);
		Assert.Equal(share, Assert.Single(Read(state)).Share, 4);
	}

	[Theory]
	[InlineData(2, 1f)]    // Italy's one brigade; the enemy's counter says "unknown"
	[InlineData(3, 2f)]    // and one for the counter that shows a type
	[InlineData(6, 4f)]    // and its three brigades
	public void A_friends_battle_is_as_large_as_what_is_seen_of_it(int level, float brigades)
	{
		CGameState state = State();
		Know(state, Tobruk, level);
		Battle(state, ECombatKind.Land, Tobruk, Unit(state, Ita, Rome), Unit(state, Eng, Tobruk, EUnitKind.Division, "tank", "tank", "tank"));
		Assert.Equal(CBattleScenes.SizeOf(brigades, 16f), Assert.Single(Read(state)).Size, 4);
	}

	[Fact]
	public void A_friends_battle_of_which_nobodys_number_is_known_is_middling()
	{
		CGameState state = State();
		Know(state, Tobruk, 2);
		// England bombs the ground Italy holds: of the bombers he sees one counter with a "?".
		CCombat bombing = Of(state, ECombatKind.GroundBombing, Eng, Ita);
		bombing.Attacker.Add(Unit(state, Eng, Tobruk, EUnitKind.Air, "bomber", "bomber", "bomber", "bomber"));
		CBattleScene scene = Assert.Single(Read(state));
		Assert.Equal((0.5f, 0.5f), (scene.Size, scene.Share));
	}

	[Fact]
	public void A_friends_battle_does_not_show_where_an_unseen_enemy_comes_from()
	{
		CGameState state = State();
		Know(state, Tobruk, 9);
		Know(state, Rome, 3);
		CCombat combat = Battle(state, ECombatKind.Land, Tobruk, Unit(state, Eng, Sea), Unit(state, Ita, Tobruk));
		Assert.Empty(Read(state));
		combat.Attacker.Add(Unit(state, Eng, Rome));
		Assert.Equal(Rome, Assert.Single(Read(state)).Key.From);
		// Italy's own window says where both stand.
		Assert.Equal(new[] { Sea, Rome }, Read(state, Ita).Select(scene => scene.Key.From));
	}

	[Fact]
	public void The_players_own_fights_are_drawn_before_his_friends_larger_ones()
	{
		static CBattleScene Scene(int province, float size, bool friends) =>
			new((province, EBattleScene.Land, Rome, 0), new Vector2(100f, 0f), new Vector2(110f, 0f), 0.5f, size, 0f, 0f, Defends: false) { OfFriends = friends };
		var stage = new CBattleStage();
		stage.Take(new[] { Scene(Tobruk, 0.9f, true), Scene(Malta, 0.1f, false), Scene(Sea, 0.3f, false) }, paused: false);
		var into = new Vector4[2 * CBattleStage.VectorsEach];
		Assert.Equal(2, stage.Write(Vector2.Zero, new Vector2(200f, 50f), 1000f, 2, into));
		Assert.Equal((0.3f, 0.1f), (into[1].Y, into[CBattleStage.VectorsEach + 1].Y));
	}
}
