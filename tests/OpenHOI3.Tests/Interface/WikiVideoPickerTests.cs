using System;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Wiki.Video;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A film's area drawn by hand (<c>docs/mechanics/video.md</c>, section 8, <i>The picker</i>): the rectangle's shape and
/// bounds, the text it is held as, and what the mouse does on the dialog's map.
/// </summary>
public sealed class WikiVideoPickerTests
{
	private const int Width = 5616, Height = 2160;
	private const double Aspect = 1920.0 / 1080;

	private static CWikiMapView Dragged(double x, double y, double toX, double toY) =>
		CWikiVideoBox.Dragged(x, y, toX, toY, Aspect, Width, Height);

	private static void AssertInside(CWikiMapView box)
	{
		Assert.InRange(box.X, 0, Width - box.Width);
		Assert.InRange(box.Y, 0, Height - box.Height);
		Assert.InRange(box.Width - box.Height * Aspect, -0.5, 0.5);
	}

	[Fact]
	public void A_rectangle_drawn_has_the_films_shape_whichever_way_it_is_dragged()
	{
		Assert.Equal(new CWikiMapView(1000, 1000, 640, 360), Dragged(1000, 1000, 1640, 1100));
		Assert.Equal(new CWikiMapView(1000, 1000, 640, 360), Dragged(1000, 1000, 1010, 1360));
		Assert.Equal(new CWikiMapView(360, 640, 640, 360), Dragged(1000, 1000, 360, 900));
		Assert.Equal(new CWikiMapView(360, 1000, 640, 360), Dragged(1000, 1000, 360, 1100));
		// Straight sideways: downwards.
		Assert.Equal(new CWikiMapView(1000, 640, 640, 360), Dragged(1000, 1000, 1640, 1000));
	}

	[Fact]
	public void A_rectangle_stays_on_the_map_and_is_never_smaller_than_a_fitted_area()
	{
		// Out past the eastern edge: as large as fits between the corner and the edge, to the pixel its shape allows.
		CWikiMapView east = Dragged(5000, 500, 9000, 600);
		Assert.Equal(5000, east.X);
		Assert.InRange(east.X + east.Width, Width - 1, Width);
		AssertInside(east);
		// A nudge is the least size, and beside an edge it is moved in from it.
		CWikiMapView small = Dragged(1000, 1000, 1005, 1002);
		Assert.Equal((int)Math.Round(Height * CWikiVideoFit.LeastShare), small.Height);
		Assert.Equal((1000, 1000), (small.X, small.Y));
		CWikiMapView corner = Dragged(Width - 3, Height - 3, Width, Height);
		Assert.Equal(small.Height, corner.Height);
		AssertInside(corner);
		// Pulled anywhere at all it is a rectangle of the map.
		var random = new Random(1);
		for (int i = 0; i < 2000; i++)
		{
			AssertInside(Dragged(random.Next(Width + 1), random.Next(Height + 1), random.Next(-3000, 9000), random.Next(-3000, 6000)));
		}
	}

	[Fact]
	public void The_film_shows_exactly_the_rectangle_drawn()
	{
		var random = new Random(2);
		for (int i = 0; i < 2000; i++)
		{
			CWikiMapView box = Dragged(random.Next(Width + 1), random.Next(Height + 1), random.Next(Width + 1), random.Next(Height + 1));
			Assert.Equal(box, CWikiVideoBox.Parse(CWikiVideoBox.Text(box)));
			// A typed area is shaped to the picture again, which leaves this one as it is.
			Assert.Equal(box, CWikiVideoArea.Shape(box.X, box.Y, box.X + box.Width, box.Y + box.Height, Aspect, Height));
		}
		Assert.Null(CWikiVideoBox.Parse("europe"));
		Assert.Null(CWikiVideoBox.Parse("1,2,3"));
		Assert.Null(CWikiVideoBox.Parse("1,2,3,x"));
	}

	[Fact]
	public void A_region_made_a_rectangle_keeps_its_view_where_the_map_holds_it()
	{
		Assert.Equal(new CWikiMapView(2000, 1000, 640, 360), CWikiVideoBox.Inside(new CWikiMapView(2000, 1000, 640, 360), Aspect, Width, Height));
		// The world's, letterboxed and taller than the map: as large as the map's rows, about its middle.
		CWikiMapView world = CWikiVideoBox.Inside(new CWikiMapView(0, -467, 5616, 3159), Aspect, Width, Height);
		Assert.Equal(new CWikiMapView(888, 0, 3840, 2160), world);
		// One across the seam, moved to the edge.
		Assert.Equal(Width, CWikiVideoBox.Inside(new CWikiMapView(5400, 500, 640, 360), Aspect, Width, Height) is var b ? b.X + b.Width : 0);
	}

	[Fact]
	public void A_view_past_the_maps_edge_is_shown_at_both_its_ends()
	{
		Assert.Equal(new[] { (100, 740) }, CWikiVideoBox.Columns(new CWikiMapView(100, 0, 640, 360), Width));
		Assert.Equal(new[] { (0, 424), (5400, 5616) }, CWikiVideoBox.Columns(new CWikiMapView(5400, 0, 640, 360), Width));
		Assert.Equal(new[] { (0, 540), (5516, 5616) }, CWikiVideoBox.Columns(new CWikiMapView(-100, 0, 640, 360), Width));
		Assert.Equal(new[] { (0, 5616) }, CWikiVideoBox.Columns(new CWikiMapView(0, -467, 5616, 3159), Width));
	}

	[Fact]
	public void The_wheel_keeps_the_place_under_the_pointer_and_the_map_never_leaves_the_picture()
	{
		var picker = new CWikiVideoPicker(Width, Height, Aspect);
		Assert.Equal((0, 2160), picker.MapAt(0, 0));
		Assert.Equal((5616, 0), picker.MapAt(1, 1));
		(double x, double y) = picker.MapAt(0.4, 0.3);
		picker.Turn(0.4, 0.3, 4);
		(double X, double Y) now = picker.MapAt(0.4, 0.3);
		Assert.Equal(x, now.X, 6);
		Assert.Equal(y, now.Y, 6);
		(double u, double v) = picker.PictureAt(x, y);
		Assert.Equal((0.4, 0.3), (Math.Round(u, 6), Math.Round(v, 6)));
		picker.Pull(50, 50);
		Assert.Equal((0, 0), (picker.Part.Left, picker.Part.Top));
		picker.Pull(-50, -50);
		Assert.Equal((1.0, 1.0), (Math.Round(picker.Part.Right, 9), Math.Round(picker.Part.Bottom, 9)));
		picker.Turn(0.5, 0.5, 99);
		Assert.Equal(CWikiVideoPicker.MostZoom, picker.Zoom);
		picker.Turn(0.5, 0.5, -99);
		Assert.Equal((0, 0, 1, 1), picker.Part);
	}

	[Fact]
	public void A_small_region_is_shown_close_and_a_wide_one_on_the_whole_map()
	{
		var picker = new CWikiVideoPicker(Width, Height, Aspect);
		var poland = new CWikiMapView(3000, 1500, 640, 360);
		picker.Show(poland);
		Assert.Equal(1920, picker.Across, 6);
		Assert.True(picker.PictureAt(poland.X, poland.Y) is { U: > 0 and < 1, V: > 0 and < 1 });
		Assert.True(picker.PictureAt(poland.X + poland.Width, poland.Y + poland.Height) is { U: > 0 and < 1, V: > 0 and < 1 });
		picker.Show(new CWikiMapView(2000, 500, 2000, 1125));
		Assert.Equal(1, picker.Zoom);
	}

	[Fact]
	public void Over_a_preset_any_drag_draws_and_a_click_changes_nothing()
	{
		var picker = new CWikiVideoPicker(Width, Height, Aspect);
		picker.Press(1000, 1000, null, reach: 20, anew: false, slack: 10);
		Assert.Equal(EWikiVideoGrip.Draw, picker.Held);
		Assert.Null(picker.Drag(1008, 1005));
		Assert.Equal(new CWikiMapView(1000, 1000, 640, 360), picker.Drag(1640, 1100));
		// Once meant, it follows the pointer back too.
		Assert.NotNull(picker.Drag(1001, 1001));
		picker.Release();
		Assert.Null(picker.Drag(3000, 1500));
	}

	[Fact]
	public void The_players_rectangle_is_moved_by_its_inside_and_sized_by_its_corners()
	{
		var box = new CWikiMapView(1000, 1000, 640, 360);
		var picker = new CWikiVideoPicker(Width, Height, Aspect);
		picker.Press(1300, 1200, box, reach: 20, anew: false, slack: 10);
		Assert.Equal(EWikiVideoGrip.Move, picker.Held);
		Assert.Equal(box with { X = 1100, Y = 950 }, picker.Drag(1400, 1150));
		Assert.Equal(box with { X = 0, Y = 0 }, picker.Drag(-9000, -9000));
		picker.Release();

		// Each corner: the one across from it stays.
		(double X, double Y, EWikiVideoGrip Grip, int KeptX, int KeptY)[] corners =
		{
			(1000, 1360, EWikiVideoGrip.CornerFalling, 1640, 1000), (1640, 1000, EWikiVideoGrip.CornerFalling, 1000, 1360),
			(1000, 1000, EWikiVideoGrip.CornerRising, 1640, 1360), (1640, 1360, EWikiVideoGrip.CornerRising, 1000, 1000),
		};
		foreach (var corner in corners)
		{
			picker.Press(corner.X, corner.Y, box, reach: 20, anew: false, slack: 10);
			Assert.Equal(corner.Grip, picker.Held);
			double outX = corner.X + (corner.X > corner.KeptX ? 160 : -160), outY = corner.Y + (corner.Y > corner.KeptY ? 90 : -90);
			CWikiMapView sized = picker.Drag(outX, outY)!.Value;
			Assert.Equal((800, 450), (sized.Width, sized.Height));
			Assert.Contains(corner.KeptX, new[] { sized.X, sized.X + sized.Width });
			Assert.Contains(corner.KeptY, new[] { sized.Y, sized.Y + sized.Height });
			picker.Release();
		}

		// Beside it, or with Shift inside it, another is drawn.
		Assert.Equal(EWikiVideoGrip.Draw, CWikiVideoPicker.GripAt(500, 500, box, 20, anew: false));
		Assert.Equal(EWikiVideoGrip.Draw, CWikiVideoPicker.GripAt(1300, 1200, box, 20, anew: true));
	}
}
