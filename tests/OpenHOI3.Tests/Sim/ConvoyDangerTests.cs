using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Intelligence;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Tests.Sim.ConvoySeaWorld;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// What a country knows of the danger to its convoys, against <c>docs/mechanics/ownconvoys.md</c>, section 4: seven seas in
/// a row, Britain's harbour on the first and Germany's on the last, the two at war.
/// </summary>
public class ConvoyDangerTests
{
	private static (CGameState State, int[] Seas) World(bool atWar = true, int level = 5, bool chosen = true)
	{
		var world = new ConvoySeaWorld();
		int[] seas = Enumerable.Range(0, 7).Select(at => world.Sea(100 * (at + 1))).ToArray();
		for (int at = 0; at + 1 < seas.Length; at++)
		{
			world.Join(seas[at], seas[at + 1]);
		}
		world.Port(Eng, seas[0]);
		world.Port(Ger, seas[6], level);
		if (atWar)
		{
			world.War(Ger, Eng);
		}
		return (chosen ? world.State(EChoice.ConvoySeaMarks) : world.State(), seas);
	}

	private static SortedDictionary<int, int> Kept(CGameState state, CCountryTag country) => state.Country(country)!.ConvoyDanger;

	private static int[] At(IReadOnlyDictionary<int, int> danger, int[] seas) => seas.Select(sea => danger.GetValueOrDefault(sea)).ToArray();

	private static void Day(CGameState state)
	{
		CProvinceIntel.Rebuild(state);
		CConvoyDanger.RunDaily(state);
	}

	private static CConvoy Convoy(CGameState state, int transports = 10)
	{
		var convoy = new CConvoy { Id = 1, Owner = Eng, Start = 8, End = 9, Transports = transports, Escorts = 2 };
		state.Country(Eng)!.Convoys.Add(convoy);
		return convoy;
	}

	// --- a loss ---

	[Fact]
	public void Ships_sunk_are_known_to_their_owner_there_and_half_in_each_sea_beside()
	{
		(CGameState state, int[] seas) = World();

		CConvoyLosses.Lose(state, Convoy(state), 2, 1, state.Country(Ger), seas[3]);

		Assert.Equal(new[] { 0, 0, 150, 300, 150, 0, 0 }, At(Kept(state, Eng), seas));
		Assert.Empty(Kept(state, Ger));
		Assert.Empty(Kept(state, Usa));
	}

	[Fact]
	public void What_the_owner_is_not_told_counts_nothing()
	{
		(CGameState state, int[] seas) = World();
		CConvoy convoy = Convoy(state, transports: 0);

		CConvoyLosses.Lose(state, convoy, 0, 0, state.Country(Ger), seas[3]);      // nothing sunk
		CConvoyLosses.Lose(state, convoy, 0, 1, state.Country(Ger));               // no place named
		CConvoyLosses.Lose(state, convoy, 0, 1, null, seas[3]);                    // no message raised
		Assert.Empty(Kept(state, Eng));

		(CGameState without, seas) = World(chosen: false);
		CConvoyLosses.Lose(without, Convoy(without), 2, 1, without.Country(Ger), seas[3]);
		Assert.Empty(Kept(without, Eng));
	}

	// --- a sighting ---

	[Fact]
	public void An_enemy_fleet_is_counted_each_day_where_the_country_knows_the_water_at_two()
	{
		(CGameState state, int[] seas) = World();
		Fleet(state, Ger, seas[2]);
		Fleet(state, Eng, seas[2]);                            // which makes the water known at 2

		Day(state);

		Assert.Equal(CProvinceIntel.AtSea, CProvinceIntel.Level(state, state.Province(seas[2]), Eng));
		Assert.Equal(new[] { 0, 10, 20, 10, 0, 0, 0 }, At(Kept(state, Eng), seas));
		Assert.Equal(new[] { 0, 10, 20, 10, 0, 0, 0 }, At(Kept(state, Ger), seas));      // and the same the other way about
		Assert.Empty(Kept(state, Usa));
	}

	[Fact]
	public void At_one_it_is_not_seen()
	{
		(CGameState state, int[] seas) = World();
		Fleet(state, Ger, seas[2]);
		CProvinceIntel.Rebuild(state);
		CProvinceIntel.Raise(state.Province(seas[2]), state.Country(Eng)!.Index, 1);

		CConvoyDanger.RunDaily(state);
		Assert.Empty(Kept(state, Eng));

		CProvinceIntel.Raise(state.Province(seas[2]), state.Country(Eng)!.Index, 2);
		CConvoyDanger.RunDaily(state);
		Assert.Equal(20, Kept(state, Eng)[seas[2]]);
	}

	[Fact]
	public void A_fleet_in_port_a_neutrals_and_ones_own_are_no_danger()
	{
		(CGameState state, int[] seas) = World();
		int german = state.Provinces.Single(province => province.Controller == Ger).Id;
		Fleet(state, Ger, german);
		Fleet(state, Usa, seas[2]);
		Fleet(state, Eng, seas[2]);
		foreach (CProvince province in state.Provinces)
		{
			CProvinceIntel.Raise(province, state.Country(Eng)!.Index, CProvinceIntel.Most);
		}

		CConvoyDanger.RunDaily(state);

		Assert.Empty(Kept(state, Eng));
	}

	[Fact]
	public void An_enemy_fleet_unseen_changes_nothing_a_country_knows()
	{
		(CGameState state, int[] seas) = World();
		(CGameState other, _) = World();
		Fleet(other, Ger, seas[3]);
		other.Province(seas[3]).LastConvoyAttackHour = other.TotalHours;      // nor a raid on somebody else there
		foreach (CGameState game in new[] { state, other })
		{
			CConvoyLosses.Lose(game, Convoy(game), 1, 0, game.Country(Ger), seas[1]);
			for (int day = 0; day < 5; day++)
			{
				Day(game);
			}
		}

		Assert.NotEmpty(Kept(state, Eng));
		Assert.Equal(Kept(state, Eng), Kept(other, Eng));
		Assert.Equal(CConvoyDanger.Known(state, state.Country(Eng)!), CConvoyDanger.Known(other, other.Country(Eng)!));
	}

	// --- fading ---

	[Fact]
	public void It_fades_by_thirty_thousandths_a_day_and_is_gone_in_the_end()
	{
		(CGameState state, int[] seas) = World();
		Kept(state, Eng)[seas[3]] = 1000;
		Kept(state, Eng)[seas[4]] = 1;

		Day(state);
		Assert.Equal(new[] { 0, 0, 0, 970, 0, 0, 0 }, At(Kept(state, Eng), seas));
		Day(state);
		Assert.Equal(940, Kept(state, Eng)[seas[3]]);                         // 940.9, cut towards nought

		for (int day = 0; day < 200; day++)
		{
			Day(state);
		}
		Assert.Empty(Kept(state, Eng));
	}

	[Fact]
	public void The_figures_are_the_mods_where_it_gives_them()
	{
		(CGameState state, int[] seas) = World();
		state.Defines.Set(CConvoyRules.MilitarySection, CConvoyDanger.SunkDefine, CFixedPoint.FromInt(40));
		state.Defines.Set(CConvoyRules.MilitarySection, CConvoyDanger.FadeDefine, CFixedPoint.FromInt(500));
		state.Defines.Set(CConvoyRules.MilitarySection, CConvoyDanger.SeenDefine, CFixedPoint.Zero);
		state.Defines.Set(CConvoyRules.MilitarySection, CConvoyDanger.PortDefine, CFixedPoint.Zero);
		Fleet(state, Ger, seas[0]);
		Fleet(state, Eng, seas[0]);

		CConvoyLosses.Lose(state, Convoy(state), 2, 0, state.Country(Ger), seas[3]);
		Assert.Equal(80, Kept(state, Eng)[seas[3]]);
		Day(state);

		Assert.Equal(new[] { 0, 0, 20, 40, 20, 0, 0 }, At(CConvoyDanger.Known(state, state.Country(Eng)!), seas));
	}

	[Fact]
	public void Peace_clears_it()
	{
		(CGameState state, int[] seas) = World(atWar: false);
		Kept(state, Eng)[seas[3]] = 1000;

		Day(state);

		Assert.Empty(Kept(state, Eng));
		Assert.Empty(CConvoyDanger.Known(state, state.Country(Eng)!));
	}

	// --- the enemy's harbours ---

	[Theory]
	[InlineData(1)]
	[InlineData(10)]
	public void An_enemys_harbour_is_a_danger_on_a_wars_first_day_whatever_its_level(int level)
	{
		(CGameState state, int[] seas) = World(level: level);

		Assert.Equal(new[] { 0, 0, 0, 0, 0, 150, 300 }, At(CConvoyDanger.Known(state, state.Country(Eng)!), seas));
		Assert.Equal(new[] { 300, 150, 0, 0, 0, 0, 0 }, At(CConvoyDanger.Known(state, state.Country(Ger)!), seas));
		Assert.Empty(CConvoyDanger.Known(state, state.Country(Usa)!));
		state.Defines.Set(CConvoyRules.MilitarySection, CConvoyDanger.ReachDefine, CFixedPoint.FromInt(4));
		Assert.Equal(new[] { 0, 0, 0, 75, 150, 225, 300 }, At(CConvoyDanger.Known(state, state.Country(Eng)!), seas));
		Assert.Empty(Kept(state, Eng));                         // worked out as it is asked for, and not kept
	}

	[Fact]
	public void Several_harbours_near_one_sea_are_no_more_than_the_nearest_and_what_is_kept_comes_on_top()
	{
		var world = new ConvoySeaWorld();
		int near = world.Sea(100);
		int far = world.Sea(200);
		world.Join(near, far);
		world.Port(Ger, far);
		world.Port(Ger, far);
		world.Port(Ger, near);
		world.War(Eng, Ger);
		CGameState state = world.State(EChoice.ConvoySeaMarks);
		Kept(state, Eng)[far] = 7;

		Dictionary<int, int> known = CConvoyDanger.Known(state, state.Country(Eng)!);

		Assert.Equal((300, 307), (known[near], known[far]));
		Assert.Equal(607, CConvoyDanger.Exposure(known, new[] { near, far, 99 }));
	}

	// --- the day, and the game without it ---

	[Fact]
	public void The_games_day_looks_right_after_what_countries_know_is_made_again()
	{
		(CGameState state, int[] seas) = World();
		Fleet(state, Ger, seas[2]);
		Fleet(state, Eng, seas[2]);

		CTick.RunDailyPass(state);

		Assert.Equal(20, Kept(state, Eng)[seas[2]]);
	}

	[Fact]
	public void Without_the_choice_nothing_is_kept_or_known()
	{
		(CGameState state, int[] seas) = World(chosen: false);
		Fleet(state, Ger, seas[2]);
		Fleet(state, Eng, seas[2]);
		Kept(state, Eng)[seas[5]] = 50;                         // of a game whose choice was switched off: left as it is

		Day(state);

		Assert.Equal(new[] { 0, 0, 0, 0, 0, 50, 0 }, At(Kept(state, Eng), seas));
		Assert.Empty(CConvoyDanger.Known(state, state.Country(Eng)!));
	}
}
