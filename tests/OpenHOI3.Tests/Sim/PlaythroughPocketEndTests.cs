using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// How an encirclement's end is judged (<c>docs/mechanics/playthrough.md</c>, section 2): relieved through an ally's
/// capital as through its own, joined when two pockets meet, and destroyed, broken out or overrun otherwise.
/// </summary>
public class PlaythroughPocketEndTests
{
	private static readonly CCountryTag Jap = new("JAP");
	private static readonly CCountryTag Man = new("MAN");
	private static readonly CCountryTag Chi = new("CHI");

	/// <summary>Japan's pocket of provinces 1 to 4, its divisions 10 and 11 standing in 1 and 2.</summary>
	private static CPlaythroughPockets.CPocket Pocket() => new()
	{
		Country = Jap, Provinces = new HashSet<int> { 1, 2, 3, 4 }, Units = new HashSet<int> { 10, 11 },
	};

	private static Func<int, (int Location, CCountryTag Owner)?> Units(params (int Id, int Location)[] alive)
	{
		var at = new Dictionary<int, int>();
		foreach (var (id, location) in alive)
		{
			at[id] = location;
		}
		return id => at.TryGetValue(id, out int location) ? (location, Jap) : null;
	}

	/// <summary>Land in one piece with a capital: these provinces, held by these countries together.</summary>
	private static Func<int, CCountryTag, bool> Capital(IEnumerable<int> land, params CCountryTag[] holders)
	{
		var set = new HashSet<int>(land);
		var side = new HashSet<CCountryTag>(holders);
		return (province, holder) => set.Contains(province) && side.Contains(holder);
	}

	[Fact]
	public void A_pocket_joined_again_to_an_allys_capital_with_its_holder_there_was_relieved_not_overrun()
	{
		// Japan's armies in China, cut off and joined again to Manchukuo's land, its capital there and not Tokyo.
		var rejoined = Capital(new[] { 1, 2, 3, 4, 50, 51 }, Man, Jap);
		Assert.Equal(EPocketEnd.Relieved, CPlaythroughPockets.Judge(Pocket(), Units((10, 1), (11, 2)), rejoined, new HashSet<int>()));
	}

	[Fact]
	public void Land_taken_into_the_enemys_home_relieves_nothing()
	{
		// Its provinces now in one piece with China's capital, held by China alone: lost, not relieved.
		var enemy = Capital(new[] { 1, 2, 3, 4, 90 }, Chi);
		Assert.Equal(EPocketEnd.Overrun, CPlaythroughPockets.Judge(Pocket(), Units((10, 7)), enemy, new HashSet<int>()));
		Assert.Equal(EPocketEnd.Destroyed, CPlaythroughPockets.Judge(Pocket(), Units(), enemy, new HashSet<int>()));
	}

	[Fact]
	public void A_pocket_that_met_another_went_on_as_part_of_it_and_one_whose_divisions_reached_home_broke_out()
	{
		var none = Capital(Array.Empty<int>());
		Assert.Equal(EPocketEnd.Joined, CPlaythroughPockets.Judge(Pocket(), Units((10, 1)), none, new HashSet<int> { 1, 2, 3, 99 }));
		var home = Capital(new[] { 60, 61 }, Jap);
		Assert.Equal(EPocketEnd.BrokeOut, CPlaythroughPockets.Judge(Pocket(), Units((10, 60)), home, new HashSet<int>()));
	}
}
