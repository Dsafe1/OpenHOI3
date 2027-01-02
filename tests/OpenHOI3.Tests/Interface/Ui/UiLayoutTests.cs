using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Styles;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>
/// Layout as numbers (<c>docs/mechanics/uilanguage.md</c>, section 10.1): Clay's passes, the flexbox loop's freezes,
/// widest-first shrinking, shares, the words, and edges rounded to the screen's pixels. Every character is half its size
/// wide and a line its size high, so at a size of 20 a character is 10 units and a line 20.
/// </summary>
public class UiLayoutTests
{
	internal static readonly CUiAdvanceMeasure Measure = new((_, _) => 0.5, lineHeight: 1);

	private static CUiLayoutOptions Options(double scale = 1) => new(Measure) { Scale = scale };

	private static CUiBox Text(string text, double size = 20, EUiTextFit fit = EUiTextFit.Wrap, double least = 0, double step = 1) => new()
	{
		Text = text,
		TextStyle = CUiTextStyle.Default with { Size = size, Fit = fit, Least = least, Step = step },
	};

	private static CUiBox Box(EUiBoxKind kind, params CUiBox[] children)
	{
		var box = new CUiBox { Kind = kind };
		box.Children.AddRange(children);
		return box;
	}

	private static CUiBox Fill(double grow = 1, double least = 0, double most = double.PositiveInfinity) =>
		new() { Width = CUiLength.Fill, Grow = grow, LeastWidth = least, MostWidth = most };

	[Fact]
	public void A_text_in_a_column_is_narrowed_to_the_columns_width_and_wraps_and_the_column_grows_to_its_lines()
	{
		CUiBox text = Text("aaaa bbbb cccc");                  // 140 on one line, its widest word 40
		CUiBox column = Box(EUiBoxKind.Column, text);
		column.Width = CUiLength.Units(100);
		CUiLayout.Run(column, Options(), 1000, 1000);
		Assert.Equal(100, text.W);
		Assert.Equal(2, text.Lines);                            // "aaaa bbbb" and "cccc"
		Assert.Equal(40, text.H);
		Assert.Equal(40, column.H);
	}

	[Fact]
	public void A_row_that_shares_its_lists_height_is_as_high_as_its_share_and_higher_where_what_fills_it_needs_it()
	{
		static CUiBox Row(int words)
		{
			CUiBox card = Box(EUiBoxKind.Column, Text(string.Join(' ', Enumerable.Repeat("aaaa", words))));
			(card.Width, card.Height) = (CUiLength.Fill, CUiLength.Fill);
			CUiBox row = Box(EUiBoxKind.Stack, card);
			(row.Width, row.LeastHeight, row.HoldsItsFills) = (CUiLength.Units(100), 60, true);
			CUiLayout.Run(row, Options(), 1000, 1000);
			return row;
		}
		Assert.Equal(60, Row(2).H);                // one line of 20
		Assert.Equal(100, Row(10).H);              // two words a line: five lines
		Assert.Equal(100, Row(10).NeededHeight);
		Assert.Equal(20, Row(2).NeededHeight);     // whatever share it was given: a row that needs less again says so
	}

	[Fact]
	public void A_text_in_a_row_is_shrunk_widest_first_and_wraps_before_anything_overflows()
	{
		CUiBox wide = Text("aaaa bbbb");                       // 90, least 40
		CUiBox narrow = Text("cc");                            // 20
		CUiBox row = Box(EUiBoxKind.Row, wide, narrow);
		row.Width = CUiLength.Units(100);
		CUiLayout.Run(row, Options(), 1000, 1000);
		Assert.Equal(80, wide.W);
		Assert.Equal(20, narrow.W);
		Assert.Equal(2, wide.Lines);
		Assert.Equal(40, row.H);
		Assert.False(row.Overflows);
	}

	[Theory]
	[InlineData(100, 50, 50, false)]       // the widest brought to the next widest
	[InlineData(60, 30, 30, false)]        // then both together, the first held at its least
	[InlineData(40, 30, 20, true)]         // every child at its least, and still too wide: overflows
	public void Too_little_room_is_taken_from_the_widest_first_never_under_a_least(double room, double a, double b, bool overflows)
	{
		CUiBox first = Text("aaa aaa aaa");                    // 110, least 30
		CUiBox second = Text("bb bb");                         // 50, least 20
		CUiBox row = Box(EUiBoxKind.Row, first, second);
		row.Width = CUiLength.Units(room);
		CUiLayout.Run(row, Options(), 1000, 1000);
		Assert.Equal(a, first.W, 6);
		Assert.Equal(b, second.W, 6);
		Assert.Equal(overflows, row.Overflows);
	}

	[Fact]
	public void What_yields_gives_way_before_its_neighbours_and_they_after_it_once_it_is_at_its_least()
	{
		CUiBox photo = Box(EUiBoxKind.Column, new CUiBox { Width = CUiLength.Units(100), Height = CUiLength.Units(100) });
		CUiBox text = Box(EUiBoxKind.Column, new CUiBox { Width = CUiLength.Units(100), Height = CUiLength.Units(160) });
		(photo.ClipY, photo.Yields, photo.LeastHeight) = (true, true, 30);
		(text.ClipY, text.LeastHeight) = (true, 50);
		foreach ((double room, double ofPhoto, double ofText) in new[] { (260.0, 100.0, 160.0), (220.0, 60.0, 160.0), (150.0, 30.0, 120.0) })
		{
			CUiBox column = Box(EUiBoxKind.Column, photo, text);
			column.Width = CUiLength.Units(100);
			column.Height = CUiLength.Units(room);
			CUiLayout.Run(column, Options(), 1000, 1000);
			Assert.Equal((ofPhoto, ofText), (photo.H, text.H));
		}
	}

	[Fact]
	public void Inside_a_container_that_clips_nothing_shrinks()
	{
		CUiBox first = Text("aaa aaa aaa");
		CUiBox row = Box(EUiBoxKind.Row, first);
		row.Width = CUiLength.Units(50);
		row.ClipX = true;
		CUiLayout.Run(row, Options(), 1000, 1000);
		Assert.Equal(110, first.W);
		Assert.False(row.Overflows);
	}

	[Fact]
	public void Room_to_spare_is_shared_by_grow_and_a_child_cut_to_its_most_is_frozen_and_the_rest_shared_again()
	{
		CUiBox a = Fill(1, most: 50), b = Fill(1), c = Fill(2);
		CUiBox row = Box(EUiBoxKind.Row, a, b, c);
		row.Width = CUiLength.Units(300);
		CUiLayout.Run(row, Options(), 1000, 1000);
		Assert.Equal(50, a.W, 6);
		Assert.Equal(250.0 / 3, b.W, 6);
		Assert.Equal(500.0 / 3, c.W, 6);
	}

	[Fact]
	public void One_at_its_least_and_one_at_its_most_come_out_as_the_specification_has_them()
	{
		// Round one: 100 each; A raised to 120 (+20), B cut to 40 (-60); the sum is negative, so only B is frozen.
		// Round two: A takes the 160 left. "Freeze whoever broke a limit" would leave A at 120 and 40 unused.
		CUiBox a = Fill(1, least: 120), b = Fill(1, most: 40);
		CUiBox row = Box(EUiBoxKind.Row, a, b);
		row.Width = CUiLength.Units(200);
		CUiLayout.Run(row, Options(), 1000, 1000);
		Assert.Equal(160, a.W, 6);
		Assert.Equal(40, b.W, 6);
	}

	[Fact]
	public void Where_the_grows_add_up_to_less_than_one_only_that_share_of_the_room_is_taken()
	{
		CUiBox a = Fill(0.25), b = Fill(0.25);
		CUiBox row = Box(EUiBoxKind.Row, a, b);
		row.Width = CUiLength.Units(200);
		CUiLayout.Run(row, Options(), 1000, 1000);
		Assert.Equal(50, a.W, 6);
		Assert.Equal(50, b.W, 6);
	}

	[Fact]
	public void A_share_is_of_the_inner_size_less_the_gaps()
	{
		CUiBox share = new() { Width = CUiLength.Percent(50) };
		CUiBox rest = Fill();
		CUiBox row = Box(EUiBoxKind.Row, share, rest);
		row.Width = CUiLength.Units(210);
		row.Pad = new CUiEdges(0, 5, 0, 5);
		row.Gap = 10;
		CUiLayout.Run(row, Options(), 1000, 1000);
		Assert.Equal(95, share.W, 6);
		Assert.Equal(95, rest.W, 6);
		Assert.Equal(110, rest.Exact.X, 6);
	}

	[Fact]
	public void Three_children_of_a_third_fill_a_hundred_as_33_34_33_with_no_gap_and_no_overlap()
	{
		CUiBox a = Fill(), b = Fill(), c = Fill();
		CUiBox row = Box(EUiBoxKind.Row, a, b, c);
		row.Width = CUiLength.Units(100);
		CUiLayout.Run(row, Options(), 1000, 1000);
		Assert.Equal(new[] { 33.0, 34.0, 33.0 }, new[] { a, b, c }.Select(box => box.Rect.W));
		Assert.Equal(a.Rect.Right, b.Rect.Left);
		Assert.Equal(b.Rect.Right, c.Rect.Left);
	}

	[Fact]
	public void At_a_scale_of_one_and_a_half_edges_lie_on_whole_pixels_of_the_screen()
	{
		CUiBox child = new() { Width = CUiLength.Units(20.3), Height = CUiLength.Units(10), Margin = new CUiEdges(0, 0, 0, 10.2) };
		CUiBox row = Box(EUiBoxKind.Row, child);
		CUiLayout.Run(row, Options(1.5), 1000, 1000);
		// 10.2 units are 15.3 pixels, rounded to 15; 30.5 units are 45.75 pixels, rounded to 46.
		Assert.Equal(10, child.Rect.Left, 9);
		Assert.Equal(46 / 1.5, child.Rect.Right, 9);
		Assert.Equal(10.2, child.Exact.Left, 9);
	}

	[Fact]
	public void Snap_unit_rounds_to_whole_units_snap_none_not_at_all_and_neither_opens_a_gap_beside_its_neighbours()
	{
		CUiBox before = new() { Width = CUiLength.Units(10.4) };
		CUiBox loose = new() { Width = CUiLength.Units(10.4), Snap = EUiSnap.None };
		CUiBox after = new() { Width = CUiLength.Units(10.4), Snap = EUiSnap.Unit };
		CUiBox row = Box(EUiBoxKind.Row, before, loose, after);
		CUiLayout.Run(row, Options(2), 1000, 1000);
		Assert.Equal(10.5, before.Rect.Right, 9);           // 20.8 pixels: 21, at a scale of 2
		Assert.Equal(before.Rect.Right, loose.Rect.Left);   // the loose one keeps its neighbours' rounded edges
		Assert.Equal(after.Rect.Left, loose.Rect.Right);
		Assert.Equal(21, after.Rect.Left, 9);               // 20.8 units: 21
		Assert.Equal(31, after.Rect.Right, 9);              // 31.2 units: 31
	}

	[Fact]
	public void A_texts_box_is_never_rounded_smaller()
	{
		CUiBox text = Text("ab");
		text.Margin = new CUiEdges(0.4, 0, 0, 10.4);
		CUiBox row = Box(EUiBoxKind.Row, text);
		CUiLayout.Run(row, Options(), 1000, 1000);
		Assert.Equal(10, text.Rect.Left);                   // 10.4 down
		Assert.Equal(31, text.Rect.Right);                  // 30.4 up
		Assert.Equal(0, text.Rect.Top);
		Assert.Equal(21, text.Rect.Bottom);
	}

	[Fact]
	public void Justify_places_what_is_left_and_content_larger_than_its_room_is_laid_from_the_start()
	{
		CUiBox a = new() { Width = CUiLength.Units(20) }, b = new() { Width = CUiLength.Units(20) };
		CUiBox row = Box(EUiBoxKind.Row, a, b);
		row.Width = CUiLength.Units(100);
		row.Justify = EUiJustify.Between;
		CUiLayout.Run(row, Options(), 1000, 1000);
		Assert.Equal(80, b.Exact.X);
		row.Justify = EUiJustify.Centre;
		CUiLayout.Run(row, Options(), 1000, 1000);
		Assert.Equal(30, a.Exact.X);
		row.Width = CUiLength.Units(30);
		CUiLayout.Run(row, Options(), 1000, 1000);
		Assert.Equal(0, a.Exact.X);
		Assert.True(row.Overflows);
	}

	[Fact]
	public void Across_a_column_a_child_stands_where_align_says_and_stretch_widens_a_fit()
	{
		CUiBox fit = new() { Width = CUiLength.Fit, IntrinsicWidth = 20 };
		CUiBox column = Box(EUiBoxKind.Column, fit);
		column.Width = CUiLength.Units(100);
		column.Align = EUiAlign.Centre;
		CUiLayout.Run(column, Options(), 1000, 1000);
		Assert.Equal(40, fit.Exact.X);
		column.Align = EUiAlign.Stretch;
		CUiLayout.Run(column, Options(), 1000, 1000);
		Assert.Equal(100, fit.W);
	}

	[Fact]
	public void A_shrink_goes_down_by_whole_steps_to_its_least_and_past_its_least_is_cut()
	{
		CUiBox text = Text("abcdefghij", size: 20, fit: EUiTextFit.Shrink, least: 16, step: 3);   // 5 a unit of size
		CUiBox row = Box(EUiBoxKind.Row, text);
		text.Width = CUiLength.Units(80);
		CUiLayout.Run(row, Options(), 1000, 1000);
		Assert.Equal(16, text.TextSize);                    // 20, 17 (85), then held to 16 (80)
		Assert.False(text.TextCut);
		text.TextStyle = text.TextStyle with { Least = 17 };
		CUiLayout.Run(row, Options(), 1000, 1000);
		Assert.Equal(17, text.TextSize);
		Assert.True(text.TextCut);
		Assert.Equal(1, text.Lines);
	}

	[Fact]
	public void A_text_under_eleven_pixels_is_drawn_at_eleven_and_where_it_then_does_not_fit_it_wraps_and_its_row_grows()
	{
		// At a scale of a half, eleven pixels are 22 units: a text of size 12 is drawn at 22.
		CUiBox text = Text("abcd efgh", size: 12, fit: EUiTextFit.Ellipsis);
		text.Width = CUiLength.Units(60);
		CUiBox row = Box(EUiBoxKind.Row, text);
		CUiLayout.Run(row, Options(0.5), 1000, 1000);
		Assert.Equal(22, text.TextSize);
		Assert.True(text.Wrapped);
		Assert.False(text.TextCut);
		Assert.Equal(2, text.Lines);
		Assert.Equal(44, row.H);
	}

	[Fact]
	public void A_free_child_stands_at_its_place_from_one_of_the_seven_points_or_between_pinned_edges()
	{
		CUiBox corner = new() { Width = CUiLength.Units(10), Height = CUiLength.Units(10), At = (-15, -5), From = "lower_right" };
		CUiBox middle = new() { Width = CUiLength.Units(10), Height = CUiLength.Units(10), At = (0, 0), From = "centre" };
		CUiBox pinned = new() { Left = CUiLength.Units(10), Right = CUiLength.Units(10), Top = CUiLength.Units(0), Height = CUiLength.Units(5) };
		CUiBox free = Box(EUiBoxKind.Free, corner, middle, pinned);
		free.Width = CUiLength.Units(200);
		free.Height = CUiLength.Units(100);
		CUiLayout.Run(free, Options(), 1000, 1000);
		Assert.Equal(new CUiRect(185, 95, 10, 10), corner.Exact);
		Assert.Equal(new CUiRect(100, 50, 10, 10), middle.Exact);
		Assert.Equal(new CUiRect(10, 0, 180, 5), pinned.Exact);
	}

	[Fact]
	public void A_columns_set_shares_its_width_among_fixed_and_star_tracks_and_a_child_finds_its_column_by_name()
	{
		var grid = new CUiBox
		{
			Kind = EUiBoxKind.Grid, Width = CUiLength.Units(300),
			Columns = new List<CUiTrack>
			{
				new(CUiLength.Units(34)) { Name = "flag" },
				new(CUiLength.Fill) { Name = "name", Least = 110 },
				new(CUiLength.Units(48)) { Name = "threat", Align = EUiAlign.End },
			},
		};
		CUiBox threat = new() { Col = "threat", IntrinsicWidth = 20, IntrinsicHeight = 10 };
		CUiBox flag = new() { Col = "flag", IntrinsicWidth = 30, IntrinsicHeight = 18 };
		grid.Children.Add(flag);
		grid.Children.Add(threat);
		CUiLayout.Run(grid, Options(), 1000, 1000);
		Assert.Equal(218, grid.Columns[1].Size);
		Assert.Equal(new CUiRect(280, 0, 20, 10), threat.Exact);    // its own row's column, set at the column's end
		Assert.Equal(18, grid.H);
		grid.Width = CUiLength.Units(150);
		CUiLayout.Run(grid, Options(), 1000, 1000);
		Assert.Equal(110, grid.Columns[1].Size);                    // a star track holds its least
		Assert.True(grid.Overflows);
	}

	[Fact]
	public void A_flow_breaks_its_lines_where_they_fill_or_at_its_count()
	{
		var chips = Enumerable.Range(0, 5).Select(_ => new CUiBox { IntrinsicWidth = 30, IntrinsicHeight = 10 }).ToArray();
		CUiBox flow = Box(EUiBoxKind.Flow, chips);
		flow.Width = CUiLength.Units(100);
		flow.Gap = 5;
		flow.LineGap = 2;
		CUiLayout.Run(flow, Options(), 1000, 1000);
		Assert.Equal(new CUiRect(70, 0, 30, 10), chips[2].Exact);
		Assert.Equal(new CUiRect(0, 12, 30, 10), chips[3].Exact);
		Assert.Equal(22, flow.H);
		flow.PerLine = 2;
		CUiLayout.Run(flow, Options(), 1000, 1000);
		Assert.Equal(new CUiRect(0, 12, 30, 10), chips[2].Exact);
		Assert.Equal(34, flow.H);
	}

	[Fact]
	public void A_picture_that_fills_its_frame_is_no_larger_than_the_frame()
	{
		var picture = new CUiBox { IntrinsicWidth = 442, IntrinsicHeight = 236, Width = CUiLength.Fill, Height = CUiLength.Fill };
		CUiBox frame = Box(EUiBoxKind.Stack, picture);
		(frame.Width, frame.Height) = (CUiLength.Units(330), CUiLength.Units(176));
		CUiLayout.Run(frame, Options(), 1000, 1000);
		Assert.Equal(new CUiRect(0, 0, 330, 176), picture.Exact);
	}

	[Fact]
	public void A_flow_that_goes_down_fills_columns_the_first_at_the_right_where_it_is_reversed()
	{
		var keys = Enumerable.Range(0, 5).Select(_ => new CUiBox { IntrinsicWidth = 30, IntrinsicHeight = 10 }).ToArray();
		CUiBox flow = Box(EUiBoxKind.Flow, keys);
		(flow.Down, flow.PerLine, flow.Gap, flow.LineGap) = (true, 2, 5, 3);
		CUiLayout.Run(flow, Options(), 1000, 1000);
		Assert.Equal((96, 25), (flow.W, flow.H));                   // as large as its three columns
		Assert.Equal(new CUiRect(0, 15, 30, 10), keys[1].Exact);
		Assert.Equal(new CUiRect(33, 0, 30, 10), keys[2].Exact);
		flow.Reverse = true;
		CUiLayout.Run(flow, Options(), 1000, 1000);
		Assert.Equal(new CUiRect(66, 15, 30, 10), keys[1].Exact);
		Assert.Equal(new CUiRect(0, 0, 30, 10), keys[4].Exact);
	}

	[Fact]
	public void A_node_of_fixed_width_and_height_is_a_boundary_laid_out_again_where_it_stands()
	{
		CUiBox text = Text("aaaa");
		CUiBox inner = Box(EUiBoxKind.Column, text);
		inner.Width = CUiLength.Units(100);
		inner.Height = CUiLength.Units(50);
		inner.Margin = new CUiEdges(0, 0, 0, 30);
		CUiBox row = Box(EUiBoxKind.Row, inner);
		CUiLayout.Run(row, Options(), 1000, 1000);
		Assert.True(CUiLayout.IsBoundary(inner));
		text.Text = "aaaa bbbb cccc";
		CUiLayout.Relayout(inner, Options());
		Assert.Equal(new CUiRect(30, 0, 100, 40), text.Exact);
		Assert.Equal(2, text.Lines);
	}

	/// <summary>
	/// A place as high as a name needs, and the window that stands in it with the same name: at a scale that is no whole number the
	/// place's width is rounded to the screen's pixels, and the window given it broke a name that just fitted there onto a second line
	/// the place was not high enough for.
	/// </summary>
	[Fact]
	public void A_window_that_stands_in_a_place_breaks_its_words_as_the_place_measured_them_at_every_scale()
	{
		for (int width = 300; width < 330; width++)
		{
			for (double scale = 0.6; scale < 2.1; scale += 0.0137)
			{
				foreach (string name in new[] { "aaaaa aaaaa aaaaaaaa aaaaaaaaaa", "aaaa aaaaa aaaaaaaa aaaaaaaaaa", "aaaaa aaaaa aaaaaaaa aaaaaaaaaaa" })
				{
					CUiBox measured = Text(name);
					CUiBox place = Box(EUiBoxKind.Stack, measured);
					(place.Width, measured.Width, place.Margin) = (CUiLength.Fill, CUiLength.Fill, new CUiEdges(0, 0, 0, 7.3));
					CUiBox column = Box(EUiBoxKind.Column, place);
					column.Width = CUiLength.Units(width + 7.3);
					CUiLayout.Run(column, Options(scale), 1000, 1000);
					CUiBox drawn = Text(name);
					drawn.Width = CUiLength.Fill;
					CUiBox window = Box(EUiBoxKind.Stack, drawn);
					window.Width = CUiLength.Units(place.Rect.W);
					CUiWindowPlace.Lay(window, Options(scale), new CUiRect(0, 0, 1000, 1000), false, () => new CUiRect(0, 0, window.W, window.H), place.WholeW - place.Rect.W);
					Assert.Equal((measured.Lines, place.H), (drawn.Lines, window.H));
					Assert.Equal(place.Rect.W, window.W, 9);        // and it is drawn as wide as the place is
				}
			}
		}
	}

	[Fact]
	public void An_element_of_its_own_size_that_yields_gives_way_down_to_the_least_it_says()
	{
		foreach ((double room, double ofSigns, double ofWords) in new[] { (200.0, 52.0, 90.0), (120.0, 30.0, 90.0), (90.0, 16.0, 74.0) })
		{
			CUiBox signs = new() { IntrinsicWidth = 52, LeastWidth = 16, Yields = true };
			CUiBox words = Text("aaaa aaaa", fit: EUiTextFit.Ellipsis);
			CUiBox row = Box(EUiBoxKind.Row, signs, words);
			row.Width = CUiLength.Units(room);
			CUiLayout.Run(row, Options(), 1000, 1000);
			Assert.Equal((ofSigns, ofWords), (signs.W, words.W));
			Assert.False(row.Overflows);
		}
	}
}
