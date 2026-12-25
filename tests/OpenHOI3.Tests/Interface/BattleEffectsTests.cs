using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.Settings;
using OpenHOI3.Interface.Map;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Replay;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Interface;

/// <summary>The battles shown on the map (<c>docs/mechanics/mapbattles.md</c>): which there are, how they stand there, and the mod's block.</summary>
public class BattleEffectsTests
{
	private static readonly CCountryTag Ita = new("ITA"), Eth = new("ETH"), Swe = new("SWE");
	private const int Dolo = 1, Imi = 2, Goba = 3, Sea = 4;
	private const float Width = 1000f;

	private static CGameState State()
	{
		var countries = new[] { Ita, Eth, Swe }.Select(tag => new CCountry { Tag = tag, Name = tag.Value, DefinitionFile = "", Capital = Dolo }).ToArray();
		return new CGameState(new CDate(1936, 1, 1),
			new[]
			{
				new CProvince(0, "", isSea: false), new CProvince(Dolo, "Dolo", isSea: false), new CProvince(Imi, "Imi", isSea: false),
				new CProvince(Goba, "Goba", isSea: false), new CProvince(Sea, "Sea", isSea: true),
			}, countries, defines: new CDefines());
	}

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

	private static CCombat Battle(CGameState state, ECombatKind kind, int province, CUnit[] attackers, params CUnit[] defenders)
	{
		var combat = new CCombat(province, kind) { Duration = CCombats.LeastHours, HasBegun = true };
		state.Combats.Add(combat);
		foreach (CUnit unit in attackers)
		{
			combat.Attacker.Add(unit);
		}
		foreach (CUnit unit in defenders)
		{
			combat.Defender.Add(unit);
		}
		return combat;
	}

	private static Vector2 Point(int province) => new(province == Goba ? 990f : province * 20f, province * 10f);

	private static List<CBattleScene> Read(CGameState state, CCountryTag? player)
	{
		var scenes = new List<CBattleScene>();
		CBattleScenes.Read(state, player, unit => Point(unit.Location), Point, _ => true, Width, scenes);
		return scenes;
	}

	[Fact]
	public void A_land_battle_shows_from_each_province_it_is_attacked_from_once_it_has_its_marker()
	{
		CGameState state = State();
		CCombat combat = Battle(state, ECombatKind.Land, Imi,
			new[] { Unit(state, Ita, Dolo, EUnitKind.Division, "tank", "infantry"), Unit(state, Ita, Dolo), Unit(state, Ita, Goba, EUnitKind.Division, "heavy_artillery") },
			Unit(state, Eth, Imi));
		combat.Duration = CCombats.LeastHours - 1;
		Assert.Empty(Read(state, Ita));
		combat.Duration++;
		List<CBattleScene> scenes = Read(state, Ita);

		Assert.Equal(new[] { Dolo, Goba }, scenes.Select(scene => scene.Key.From));
		Assert.All(scenes, scene => Assert.Equal((EBattleScene.Land, false), (scene.Kind, scene.Defends)));
		Assert.Equal((Point(Dolo), Point(Imi)), (scenes[0].From, scenes[0].To));
		// The short way round the map's edge.
		Assert.Equal(1040f, scenes[1].To.X, 3);
		// One brigade in four of those the player knows is armour and one artillery; what the enemy has he is not told.
		Assert.Equal(1f / (4f * 0.34f), scenes[0].Armour, 3);
		Assert.Equal(1f / (4f * 0.34f), scenes[0].Guns, 3);
		Assert.Equal((0f, 0f), (Read(state, Eth)[0].Guns, Read(state, Eth)[0].Armour));
		Assert.InRange(scenes[0].Size, 0.15f, 0.35f);
		Assert.Equal(CCombatViewText.Share(combat) / 1000f, scenes[0].Share, 3);
		Assert.NotEqual(scenes[0].Seed, scenes[1].Seed);
		Assert.True(Read(state, Eth)[0].Defends);
	}

	[Fact]
	public void A_landing_is_told_from_an_attack_over_land()
	{
		CGameState state = State();
		Battle(state, ECombatKind.Land, Imi, new[] { Unit(state, Ita, Dolo), Unit(state, Ita, Sea) }, Unit(state, Eth, Imi));
		List<CBattleScene> scenes = Read(state, Eth);
		Assert.Equal(new[] { false, true }, scenes.Select(scene => scene.FromTheSea));
		var stage = new CBattleStage();
		stage.Take(scenes, paused: false);
		var into = new Vector4[CBattleStage.VectorsEach];
		Assert.Equal(new[] { 1f, 3f }, stage.Lanes.Select(lane => { CBattleStage.Write(lane, into); return into[2].Z; }));
	}

	[Fact]
	public void Nobody_is_shown_a_battle_he_has_no_part_in()
	{
		CGameState state = State();
		Battle(state, ECombatKind.Land, Imi, new[] { Unit(state, Ita, Dolo) }, Unit(state, Eth, Imi));
		Battle(state, ECombatKind.Air, Imi, new[] { Unit(state, Ita, Imi, EUnitKind.Air) }, Unit(state, Eth, Imi, EUnitKind.Air));
		Assert.Empty(Read(state, Swe));
		Assert.Empty(Read(state, null));
		Assert.Equal(2, Read(state, Ita).Count);
	}

	[Fact]
	public void Ships_aircraft_and_bombs_each_look_like_what_they_are()
	{
		CGameState state = State();
		Battle(state, ECombatKind.Naval, Sea, new[] { Unit(state, Ita, Sea, EUnitKind.Navy) }, Unit(state, Eth, Sea, EUnitKind.Navy));
		Battle(state, ECombatKind.Air, Imi, new[] { Unit(state, Ita, Imi, EUnitKind.Air) }, Unit(state, Eth, Imi, EUnitKind.Air));
		Battle(state, ECombatKind.NavalBombing, Sea, new[] { Unit(state, Ita, Sea, EUnitKind.Air) }, Unit(state, Eth, Sea, EUnitKind.Navy));
		// The ground of a province is bombed with nobody on the other side but its holder.
		Battle(state, ECombatKind.GroundBombing, Imi, new[] { Unit(state, Ita, Imi, EUnitKind.Air) }).Defender.AddCountry(Eth);
		// Ships in their port, and a fight in the air over the sea.
		Battle(state, ECombatKind.NavalBombing, Dolo, new[] { Unit(state, Ita, Dolo, EUnitKind.Air) }, Unit(state, Eth, Dolo, EUnitKind.Navy));
		Battle(state, ECombatKind.Air, Sea, new[] { Unit(state, Ita, Sea, EUnitKind.Air) }, Unit(state, Eth, Sea, EUnitKind.Air));
		List<CBattleScene> scenes = Read(state, Eth);

		Assert.Equal(new[] { EBattleScene.Sea, EBattleScene.Air, EBattleScene.BombsAtSea, EBattleScene.Bombs, EBattleScene.Bombs, EBattleScene.Air }, scenes.Select(scene => scene.Kind));
		Assert.Equal(Point(Imi), scenes[3].To);
		Assert.Equal((CBattleScenes.MostRoom, 0f), (scenes[0].Room, scenes[2].Room));
		Assert.Equal((false, true, true), (scenes[0].OverWater, scenes[1].OverWater, scenes[5].OverWater));
		Assert.All(scenes, scene => Assert.True(scene.Defends));
	}

	[Fact]
	public void Reading_the_battles_changes_nothing_of_the_game()
	{
		CGameState state = State();
		Battle(state, ECombatKind.Land, Imi, new[] { Unit(state, Ita, Dolo), Unit(state, Ita, Goba) }, Unit(state, Eth, Imi));
		Battle(state, ECombatKind.Air, Imi, new[] { Unit(state, Ita, Imi, EUnitKind.Air) }, Unit(state, Eth, Imi, EUnitKind.Air));
		ulong[] before = CStateHash.Of(state);
		Assert.Equal(3, Read(state, Ita).Count);
		Assert.Equal(before, CStateHash.Of(state));
	}

	[Fact]
	public void Ships_keep_to_the_water()
	{
		Assert.Equal(CBattleScenes.MostRoom, CBattleScenes.RoomAt(Vector2.Zero, _ => true));
		Assert.InRange(CBattleScenes.RoomAt(Vector2.Zero, at => at.Y < 10f), 5f, 6.5f);
		Assert.True(CBattleScenes.RoomAt(Vector2.Zero, _ => false) < 6f);
		// An island is over water to an aeroplane, an inland town with a lake to one side is not.
		Assert.True(CBattleScenes.MuchWater(Vector2.Zero, at => at.Length() > 12f));
		Assert.False(CBattleScenes.MuchWater(Vector2.Zero, at => at.X > 15f));
	}

	private static CBattleScene Scene(int province = Imi, EBattleScene kind = EBattleScene.Land, float share = 0.5f, float x = 100f, float size = 0.5f) =>
		new((province, kind, Dolo, 0), new Vector2(x, 100f), new Vector2(x + 20f, 100f), share, size, 0.5f, 0f, Defends: false);

	private static void Run(CBattleStage stage, float seconds, bool paused = false)
	{
		for (float gone = 0f; gone < seconds; gone += 0.02f)
		{
			stage.Step(0.02f, paused);
		}
	}

	private static int Seen(CBattleStage stage, float x, int most = 24)
	{
		return stage.Write(new Vector2(x - 50f, 0f), new Vector2(x + 50f, 200f), Width, most, new Vector4[24 * CBattleStage.VectorsEach]);
	}

	[Fact]
	public void A_battle_found_going_has_its_smoke_and_a_new_one_gathers_it()
	{
		var stage = new CBattleStage();
		stage.Take(new[] { Scene() }, paused: false);
		Assert.Equal((1f, 1f), (stage.Lanes[0].Smoke, stage.Lanes[0].Clear));
		Assert.True(stage.Lanes[0].Begun < stage.Clock - 100f);

		stage.Take(new[] { Scene(), Scene(Goba) }, paused: false);
		CBattleLane later = stage.Lanes[1];
		Assert.Equal((0f, 0f, stage.Clock), (later.Smoke, later.Clear, later.Begun));
		Run(stage, 1f);
		Assert.Equal(1f, later.Clear);
		Assert.InRange(later.Smoke, 0.1f, 0.3f);
		Run(stage, 6f);
		Assert.Equal(1f, later.Smoke);
	}

	[Fact]
	public void A_battle_that_is_over_fires_no_more_and_its_smoke_drifts_off()
	{
		var stage = new CBattleStage();
		stage.Take(new[] { Scene() }, paused: false);
		Run(stage, 1f);
		stage.Take(Array.Empty<CBattleScene>(), paused: false);
		CBattleLane lane = Assert.Single(stage.Lanes);
		Assert.Equal(stage.Clock, lane.Ended);
		Run(stage, 1.5f);
		Assert.Equal(1f, lane.Smoke);
		Run(stage, 4f);
		Assert.InRange(lane.Smoke, 0.3f, 0.7f);
		Run(stage, 4f);
		Assert.False(stage.Any);
	}

	[Fact]
	public void A_raid_that_is_over_in_the_game_flies_over_all_the_same()
	{
		var stage = new CBattleStage();
		stage.Take(Array.Empty<CBattleScene>(), paused: false);
		stage.Take(new[] { Scene(kind: EBattleScene.Bombs), Scene(kind: EBattleScene.Air) }, paused: false);
		float begun = stage.Clock;
		Run(stage, 0.2f);
		stage.Take(Array.Empty<CBattleScene>(), paused: false);
		Assert.Equal(begun + CBattleStage.RaidSeconds - 3f, stage.Lanes[0].Ended, 2);
		Assert.Equal(begun + CBattleStage.DogfightSeconds, stage.Lanes[1].Ended, 2);
		Run(stage, 6f);
		Assert.Equal((1f, 1f), (stage.Lanes[0].Smoke, stage.Lanes[0].Clear));
		// Bombed again meanwhile, the aircraft in the air fly on.
		stage.Take(new[] { Scene(kind: EBattleScene.Bombs) }, paused: false);
		Assert.Equal((begun, CBattleStage.Never), (stage.Lanes[0].Begun, stage.Lanes[0].Ended));
	}

	[Fact]
	public void The_games_figures_are_come_to_and_not_jumped_to()
	{
		var stage = new CBattleStage();
		stage.Take(new[] { Scene(share: 0.5f) }, paused: false);
		stage.Take(new[] { Scene(share: 0.9f, x: 110f) }, paused: false);
		CBattleLane lane = stage.Lanes[0];
		stage.Step(0.02f, false);
		Assert.InRange(lane.Share, 0.5001f, 0.53f);
		Assert.InRange(lane.From.X, 100.1f, 104f);
		Run(stage, 5f);
		Assert.Equal((0.9f, 110f), (lane.Share, lane.From.X));
		Seen(stage, 100f);
		Run(stage, 1f);
		Assert.False(stage.Moved);                               // nothing to tell the shader again
		// Too far to go: it is there.
		stage.Take(new[] { Scene(share: 0.9f, x: 400f) }, paused: false);
		stage.Step(0.02f, false);
		Assert.Equal(400f, lane.From.X);
	}

	[Fact]
	public void Paused_the_battle_holds_its_breath()
	{
		var stage = new CBattleStage();
		stage.Take(new[] { Scene() }, paused: true);
		Assert.Equal(0f, stage.Breath);                          // found paused, it is so at once
		float clock = stage.Clock, drift = stage.Drift;
		Run(stage, 10f, paused: true);
		Assert.InRange(stage.Clock - clock, 0.3f, 0.5f);
		Assert.InRange(stage.Drift - drift, 4f, 5f);
		Run(stage, 1f);
		Assert.Equal(1f, stage.Breath);
		clock = stage.Clock;
		Run(stage, 1f);
		Assert.InRange(stage.Clock - clock, 0.95f, 1.05f);
	}

	[Fact]
	public void Only_what_is_in_view_is_given_to_the_shader_the_largest_first_and_over_the_maps_edge()
	{
		var stage = new CBattleStage();
		stage.Take(new[] { Scene(1, x: 100f, size: 0.2f), Scene(2, x: 110f, size: 0.9f), Scene(3, x: 600f), Scene(5, x: 995f) }, paused: false);
		Assert.Equal(2, Seen(stage, 105f));
		Assert.Equal(1, Seen(stage, 600f));
		Assert.Equal(0, Seen(stage, 350f));
		Assert.Equal(1, Seen(stage, 1010f));                     // the view past the east edge
		Assert.Equal(1, Seen(stage, 12f - 1000f));               // and a lap west

		var into = new Vector4[CBattleStage.VectorsEach];
		Assert.Equal(1, stage.Write(new Vector2(50f, 0f), new Vector2(150f, 200f), Width, 24, into));
		Assert.Equal(new Vector4(110f, 100f, 130f, 100f), into[0]);
		Assert.Equal((0.5f, 0.9f, Scene(2, x: 110f).Seed, 0f), (into[1].X, into[1].Y, (int)into[1].Z, into[1].W));
	}

	[Fact]
	public void A_frame_with_battles_makes_nothing_on_the_heap()
	{
		var stage = new CBattleStage();
		var into = new Vector4[24 * CBattleStage.VectorsEach];
		stage.Take(Enumerable.Range(1, 40).Select(n => Scene(n, x: n * 2f, size: n / 40f)).ToArray(), paused: false);
		Frame();
		long before = GC.GetAllocatedBytesForCurrentThread();
		for (int frame = 0; frame < 100; frame++)
		{
			Frame();
		}
		Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());

		void Frame()
		{
			stage.Step(0.01f, false);
			stage.Write(Vector2.Zero, new Vector2(200f, 200f), Width, 24, into);
		}
	}

	[Fact]
	public void The_smokes_picture_runs_on_over_its_edges_and_is_always_the_same()
	{
		byte[] made = CSmokeNoise.Make();
		Assert.Equal(CSmokeNoise.Side * CSmokeNoise.Side * 2, made.Length);
		Assert.Equal(made, CSmokeNoise.Make());
		int At(int x, int y, int channel) => made[(y * CSmokeNoise.Side + x) * 2 + channel];
		int last = CSmokeNoise.Side - 1;
		// From the last column to the first it changes no more than between two in its middle.
		double edge = Enumerable.Range(0, last).Average(y => Math.Abs(At(last, y, 0) - At(0, y, 0)));
		double middle = Enumerable.Range(0, last).Average(y => Math.Abs(At(100, y, 0) - At(101, y, 0)));
		Assert.InRange(edge, 0d, middle * 2.5 + 1d);
		Assert.Equal((0, 255), (Enumerable.Range(0, last * last).Min(n => (int)made[n * 2]), Enumerable.Range(0, last * last).Max(n => (int)made[n * 2])));
	}

	[Fact]
	public void The_mods_block_is_read_and_a_themes_laid_over_it()
	{
		var problems = new List<string>();
		CMapLooks looks = CMapLookReader.ParseAll("""
			map_look = { openhoi_battle_effects = { most = 12 light_day = 0.4 fire = { 1 0.5 0.1 } wobble = 1 } }
			map_look = { theme = military openhoi_battle_effects = { smoke = 1.3 dust = { 0.6 0.5 0.4 } } }
			""", problems.Add);
		CBattleEffectsLook plain = looks.Plain.Battles!, theme = looks.For(new[] { "military" }).Battles!;
		Assert.Equal((12, 0.4f, 1f, new Vector3(1f, 0.5f, 0.1f)), (plain.Most, plain.LightDay, plain.Smoke, plain.Fire));
		Assert.Equal(new Vector3(0.9f, 0.8f, 0.7f), CMapLookReader.Parse("map_look = { openhoi_battle_effects = { water = { 0.9 0.8 0.7 } } }", problems.Add).Battles!.Water);
		Assert.Equal((12, 0.4f, 1.3f, new Vector3(1f, 0.5f, 0.1f), new Vector3(0.6f, 0.5f, 0.4f)),
			(theme.Most, theme.LightDay, theme.Smoke, theme.Fire, theme.Dust));
		Assert.Single(problems);
		Assert.Null(CMapLookReader.Parse("map_look = { }", problems.Add).Battles);
	}

	[Fact]
	public void The_players_box_is_kept_in_his_settings_and_on_until_he_says_otherwise()
	{
		var problems = new List<string>();
		Assert.True(CEnhancedSettings.Default.BattleEffects);
		string text = CEnhancedSettingsFile.Write(CEnhancedSettings.Default with { BattleEffects = false });
		Assert.False(CEnhancedSettingsFile.Parse(text, "test", problems.Add).BattleEffects);
		Assert.Empty(problems);
	}
}
