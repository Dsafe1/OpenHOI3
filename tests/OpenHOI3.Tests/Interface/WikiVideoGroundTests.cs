using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Wiki.Video;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A video's figures behind the front (<c>docs/mechanics/video.md</c>, section 4, <i>Behind the front</i>): an army standing
/// on its front is written on its own land beside it, off the land about to change hands, going with a front that moves,
/// and over the sea rather than over another's land where it has no room.
/// </summary>
public sealed class WikiVideoGroundTests
{
	private static readonly CWikiMapView View = new(0, 0, 1920, 1080);

	private const int Wide = 120;

	/// <summary>Provinces in columns 120 wide, from 1 in the west.</summary>
	private static int ProvinceAt(int x, int y) => x / Wide + 1;

	private static CWikiVideoArmy Army(int side, long men, double x, double y) => new(side, 3 - side, men, x, y, new HashSet<int> { side });

	private static (double Left, double Right, double Foot, double Top) Edges(CWikiMapLabel label)
	{
		(double w, double h) = CWikiVideoLabels.SizeOf(label.Text, label.Height);
		return (label.At.X - w / 2, label.At.X + w / 2, label.At.Y - h / 2, label.At.Y + h / 2);
	}

	/// <summary>The ground with the first side's provinces up to one and the second's after it, the front between them.</summary>
	private static void Lay(CWikiVideoGround ground, int last, Func<int, bool>? changing = null) =>
		ground.Lay(id => id <= last ? 1 : 2, id => id <= last ? 1 : 2, (a, b) => a <= last && b > last, changing ?? (_ => false));

	private static List<CWikiMapLabel> Place(CWikiVideoLabels labels, CWikiVideoGround ground, int last, params CWikiVideoArmy[] armies) =>
		labels.Place(armies, (x, y) => ProvinceAt(x, y) <= last ? 1 : 2, (x, y) => ProvinceAt(x, y) <= last ? 1 : 2, ground);

	[Fact]
	public void Two_armies_on_one_front_are_each_written_on_their_own_side_of_it()
	{
		var ground = new CWikiVideoGround(View, ProvinceAt);
		Lay(ground, last: 8);
		// The front at 960; both armies' middles all but on it.
		List<CWikiMapLabel> labels = Place(new CWikiVideoLabels(View), ground, 8, Army(1, 2_000_000, 955, 500), Army(2, 1_500_000, 965, 500));
		Assert.Equal(new[] { "2,000,000", "1,500,000" }, labels.Select(l => l.Text));
		Assert.True(Edges(labels[0]).Right < 960, $"{labels[0].At.X}");
		Assert.True(Edges(labels[1]).Left > 960, $"{labels[1].At.X}");
		// And no further off than it needs: its box beside the front, a capital or so clear.
		Assert.InRange(Edges(labels[0]).Right, 960 - 2 * labels[0].Height, 960);
		Assert.InRange(Edges(labels[1]).Left, 960, 960 + 2 * labels[1].Height);
		Assert.All(labels, l => Assert.InRange(l.At.Y, 500 - l.Height, 500 + l.Height));
		// Without the ground both straddle it, as every film's did.
		labels = new CWikiVideoLabels(View).Place(new[] { Army(1, 2_000_000, 955, 500) }, (_, _) => 1);
		Assert.True(Edges(labels[0]).Right > 960 && Edges(labels[0]).Left < 960);
	}

	[Fact]
	public void A_figure_keeps_off_land_about_to_change_hands()
	{
		var ground = new CWikiVideoGround(View, ProvinceAt);
		// The two provinces east of the front are about to be taken.
		Lay(ground, last: 8, changing: id => id is 9 or 10);
		CWikiMapLabel label = Assert.Single(Place(new CWikiVideoLabels(View), ground, 8, Army(2, 1_500_000, 965, 500)));
		Assert.True(Edges(label).Left >= 10 * Wide - label.Height, $"{Edges(label).Left}");
	}

	[Fact]
	public void A_figure_goes_with_a_front_that_moves_and_is_never_under_it()
	{
		var ground = new CWikiVideoGround(View, ProvinceAt);
		var placer = new CWikiVideoLabels(View);
		double last = 0;
		// Taken from the east a province every six days, each told twelve days ahead.
		for (int day = 0; day < 36; day++)
		{
			int held = 12 - day / 6;
			Lay(ground, held, id => id <= held && id > 12 - (day + 12) / 6);
			CWikiMapLabel label = Assert.Single(Place(placer, ground, held, Army(1, 2_000_000, held * Wide - 10, 500)));
			Assert.True(Edges(label).Right < held * Wide, $"day {day}: {Edges(label).Right} past {held * Wide}");
			// Gliding: never more than two capitals a day.
			Assert.True(day == 0 || Math.Abs(label.At.X - last) <= 2 * label.Height, $"day {day}: from {last} to {label.At.X}");
			last = label.At.X;
		}
	}

	[Fact]
	public void One_with_no_room_on_its_land_is_written_over_the_sea_beside_it()
	{
		// A beachhead 120 wide and 100 deep at the foot of the second side's coast; the sea north of 600.
		int At(int x, int y) => y >= 600 ? 0 : x is >= 900 and < 1020 && y >= 500 ? 1 : 2;
		var ground = new CWikiVideoGround(View, At);
		ground.Lay(id => id, id => id, (_, _) => true, _ => false);
		CWikiMapLabel label = Assert.Single(new CWikiVideoLabels(View).Place(new[] { Army(1, 600_000, 960, 550) }, At, At, ground));
		Assert.True(Edges(label).Foot >= 600, $"{label.At.X}, {label.At.Y}");
		Assert.InRange(label.At.Y, 600, 600 + 5 * label.Height);
	}

	[Fact]
	public void The_cells_marked_in_a_rectangle_are_counted()
	{
		var sums = new CWikiVideoCellSums(5, 4);
		foreach (int cell in new[] { 0, 6, 7, 13, 19 })
		{
			sums.Set(cell, true);
		}
		sums.Sum();
		Assert.Equal(5, sums.In(0, 0, 4, 3));
		Assert.Equal(2, sums.In(1, 1, 2, 1));
		Assert.Equal(1, sums.In(4, 3, 4, 3));
		Assert.Equal(0, sums.In(0, 1, 0, 3));
		sums.Clear();
		sums.Sum();
		Assert.Equal(0, sums.In(0, 0, 4, 3));
	}
}
