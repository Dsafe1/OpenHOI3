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

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// What an encirclement keeps for its map (<c>docs/mechanics/playthrough.md</c>, section 2): its land as it formed and on
/// the day it held the most divisions, the rows <c>pocket_province</c> is written with as it ends, and both kept in the
/// save's open part - an older save's pocket, without them, standing on its land as it is.
/// </summary>
public class PlaythroughPocketMapTests
{
	private static readonly CCountryTag Ger = new("GER");

	private static HashSet<int> Set(params int[] ids) => new(ids);

	/// <summary>Land as a line of its provinces in order, to be set beside one written out.</summary>
	private static string L(IEnumerable<int> land) => string.Join(" ", land.OrderBy(p => p));

	/// <summary>A pocket as the day's look makes it: formed at hour 100 on provinces 1 and 2, with divisions 10 and 11.</summary>
	private static CPlaythroughPockets.CPocket Formed() => new()
	{
		Number = 5, Country = Ger, Started = 100, Provinces = Set(1, 2), Units = Set(10, 11), FirstDivisions = 2,
		FormedLand = Set(1, 2), LargestLand = Set(1, 2), LargestDivisions = 2, LargestHour = 100,
	};

	[Fact]
	public void Its_largest_land_is_the_first_day_it_held_the_most_divisions()
	{
		CPlaythroughPockets.CPocket pocket = Formed();
		pocket.Saw(Set(1, 2, 3), Set(10, 11, 12), 30_000, 124);
		Assert.Equal(("1 2 3", 3, 124L), (L(pocket.LargestLand), pocket.LargestDivisions, pocket.LargestHour));

		// More land and fewer divisions: not its largest; as many again on other land: still the first such day.
		pocket.Saw(Set(1, 2, 3, 4), Set(10, 11), 20_000, 148);
		pocket.Saw(Set(4, 5), Set(10, 11, 13), 25_000, 172);
		Assert.Equal(("1 2 3", 3, 124L), (L(pocket.LargestLand), pocket.LargestDivisions, pocket.LargestHour));
		Assert.Equal(new[] { 4, 5 }, pocket.Provinces.OrderBy(p => p));
		// What it formed on is kept apart from the land it now holds.
		Assert.Equal(new[] { 1, 2 }, pocket.FormedLand.OrderBy(p => p));
	}

	[Fact]
	public void As_it_ends_each_stage_is_a_row_a_province_with_its_hour_and_divisions()
	{
		CPlaythroughPockets.CPocket pocket = Formed();
		pocket.Saw(Set(1, 2, 3), Set(10, 11, 12), 30_000, 124);
		pocket.Saw(Set(3), Set(12), 9_000, 148);

		var rows = CPlaythroughPockets.StageRows(pocket, 200).ToList();
		Assert.Equal(new (int, int, long, int)[]
		{
			(CPlaythroughPockets.StageFormed, 1, 100, 2), (CPlaythroughPockets.StageFormed, 2, 100, 2),
			(CPlaythroughPockets.StageLargest, 1, 124, 3), (CPlaythroughPockets.StageLargest, 2, 124, 3), (CPlaythroughPockets.StageLargest, 3, 124, 3),
			(CPlaythroughPockets.StageLast, 3, 200, 1),
		}, rows);
	}

	[Fact]
	public void A_pocket_from_an_older_save_stands_on_its_land_as_it_is_till_a_look_gives_it_a_largest()
	{
		var old = new CPlaythroughPockets.CPocket { Number = 2, Country = Ger, Started = 50, Provinces = Set(7, 8), Units = Set(20), FirstDivisions = 1 };
		Assert.Equal(("7 8", 50L), (L(old.Stage(CPlaythroughPockets.StageFormed, 300).Land), old.Stage(CPlaythroughPockets.StageFormed, 300).Hour));
		Assert.Equal(("7 8", 300L), (L(old.Stage(CPlaythroughPockets.StageLargest, 300).Land), old.Stage(CPlaythroughPockets.StageLargest, 300).Hour));

		// Its first look after the load is its largest, whatever it holds.
		old.Saw(Set(8), Set(20), 5_000, 324);
		Assert.Equal(("8", 1, 324L), (L(old.LargestLand), old.LargestDivisions, old.LargestHour));
	}

	private static CGameState State()
	{
		var state = new CGameState(new CDate(1936, 1, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger } },
			new[] { new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 } });
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		return state;
	}

	[Fact]
	public void Its_land_as_it_formed_and_at_its_largest_is_saved_and_read_back_and_an_older_saves_pocket_reads_without_it()
	{
		CGameState state = State();
		CPlaythroughPockets.CPocket pocket = Formed();
		pocket.Saw(Set(1, 2, 3), Set(10, 11, 12), 30_000, 124);
		var old = new CPlaythroughPockets.CPocket { Number = 2, Country = Ger, Started = 50, Provinces = Set(7, 8), Units = Set(20) };
		state.Playthrough.Pockets.Reopen(6, new[] { pocket, old }, new[] { 1 });

		var writer = new CSaveTextWriter();
		CSavePlaythrough.Write(writer, state);
		Assert.Contains("formed_land=", writer.Text);
		Assert.Contains("largest_land=", writer.Text);
		CGameState loaded = State();
		var report = new CSaveReport();
		CSavePlaythrough.Read(loaded, ClausewitzParser.Parse(writer.Text).Children.Single(node => node.Key == CSavePlaythrough.Key), report);

		CPlaythroughPockets.CPocket back = loaded.Playthrough.Pockets.Open[0];
		Assert.Equal(new[] { 1, 2 }, back.FormedLand.OrderBy(p => p));
		Assert.Equal(("1 2 3", 3, 124L), (L(back.LargestLand), back.LargestDivisions, back.LargestHour));
		CPlaythroughPockets.CPocket oldBack = loaded.Playthrough.Pockets.Open[1];
		Assert.Empty(oldBack.FormedLand);
		Assert.Empty(oldBack.LargestLand);

		// Written again, the same word for word.
		var again = new CSaveTextWriter();
		CSavePlaythrough.Write(again, loaded);
		Assert.Equal(writer.Text, again.Text);
	}
}
