using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Decks;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Motion;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>
/// The cards of a deck behind its top one, a window kept on the screen, and the motions a card goes and comes back by
/// (<c>docs/mechanics/uilanguage.md</c>, sections 11.3, 11.8 and 14).
/// </summary>
public class UiDeckTests
{
	private static readonly CUiRect Top = new(650, 200, 600, 500);

	private static CUiDeckSpec Spec(string deck, out UiFiles files)
	{
		files = new UiFiles($"theme = {{ name = \"t\" tokens = {{ size = {{ strip = 26 }} }} }}\nwindow = {{ name = \"w\" deck = {{ {deck} }} label = {{ text = \"x\" }} }}");
		files.NoProblems();
		return CUiDeckSpec.Of(files.Set.Windows["w"].Props, files.Look())!;
	}

	[Fact]
	public void Each_card_under_the_top_one_stands_a_strip_higher_and_further_in_and_is_darker()
	{
		CUiDeckSpec deck = Spec("name = \"events\" step = @size.strip narrow = 9 shade = 0.2 shown = 2", out _);
		Assert.Equal(Top, deck.At(Top, 0));
		Assert.Equal(new CUiRect(659, 174, 582, 500), deck.At(Top, 1));
		Assert.Equal(new CUiRect(668, 148, 564, 500), deck.At(Top, 2));
		// Deeper than the strips shown it stands behind the last of them, and is not drawn.
		Assert.Equal(deck.At(Top, 2), deck.At(Top, 5));
		Assert.False(deck.Hides(2));
		Assert.True(deck.Hides(3));
		Assert.Equal(0.8, deck.Light(1), 9);
		// Half way from one place to the next as it moves.
		Assert.Equal(187, deck.At(Top, 0.5).Y, 9);
	}

	[Fact]
	public void The_strips_take_their_room_over_the_top_card_for_as_many_as_show()
	{
		CUiDeckSpec deck = Spec("name = \"events\" step = 28 shown = 3", out _);
		Assert.Equal(0, deck.Reserve(1));
		Assert.Equal(56, deck.Reserve(3));
		Assert.Equal(84, deck.Reserve(9));
	}

	[Fact]
	public void A_card_taken_out_stands_beside_the_deck_on_either_side_in_turn_where_there_is_room()
	{
		CUiDeckSpec deck = Spec("name = \"events\" step = 28 aside = 24", out _);
		var screen = new CUiRect(0, 0, 1920, 1080);
		Assert.Equal((1274.0, 200.0), deck.Beside(Top, 600, screen, 0));
		Assert.Equal((26.0, 200.0), deck.Beside(Top, 600, screen, 1));
		Assert.Equal((1302.0, 228.0), deck.Beside(Top, 600, screen, 2));
		// Dragged to the right there is room on the left alone, both times.
		Assert.Equal((576.0, 200.0), deck.Beside(Top with { X = 1200 }, 600, screen, 0));
		Assert.Equal((576.0, 200.0), deck.Beside(Top with { X = 1200 }, 600, screen, 1));
		// No room on either side: over the deck's corner, each further than the last.
		Assert.Equal((324.0, 224.0), deck.Beside(Top with { X = 300 }, 600, new CUiRect(0, 0, 1200, 900), 0));
	}

	[Fact]
	public void A_window_with_no_deck_or_a_deck_with_no_name_is_a_card_of_none()
	{
		var files = new UiFiles("window = { name = \"w\" label = { text = \"x\" } }\nwindow = { name = \"v\" deck = { step = 4 } label = { text = \"x\" } }");
		Assert.Null(CUiDeckSpec.Of(files.Set.Windows["w"].Props, files.Look()));
		Assert.Null(CUiDeckSpec.Of(files.Set.Windows["v"].Props, files.Look()));
	}

	[Theory]
	[InlineData(650, 900, 600, 400, 650, 668, 400)]        // over the foot: moved up
	[InlineData(650, 20, 600, 400, 650, 160, 400)]         // over the top and what stands over it: moved down
	[InlineData(650, 300, 600, 2000, 650, 160, 908)]       // higher than the room: as high as that
	public void A_kept_window_is_moved_in_and_no_larger_than_the_room(double x, double y, double w, double h, double toX, double toY, double toH)
	{
		CUiRect held = CUiKeep.Held(new CUiRect(x, y, w, h), new CUiRect(0, 0, 1920, 1080), new CUiEdges(104, 12, 12, 12), above: 56);
		Assert.Equal(new CUiRect(toX, toY, w, toH), held);
	}

	[Fact]
	public void A_window_of_one_width_is_as_high_as_its_words_wrap_to_in_it()
	{
		var files = new UiFiles("""
			window = { name = "w" place = { left = 0 top = 0 width = 100 } column = { width = fill label = { text = "aaaa aaaa aaaa aaaa" size = 10 fit = wrap width = fill } } }
			""");
		(_, CUiLayoutBuilder builder, CUiBox root) = UiLayoutBuilderTests.Lay(files, "w");
		CUiLook look = files.Look();
		var screen = new CUiRect(0, 0, 1920, 1080);
		root.Width = CUiLength.Fit;
		root.Height = CUiLength.Fit;
		var options = new CUiLayoutOptions(new CUiAdvanceMeasure((_, _) => 1, 1)) { LeastText = 1 };
		CUiRect placed = CUiWindowPlace.Lay(root, options, screen, false,
			() => CUiWindowPlace.Rect(files.Set.Windows["w"].Props.Get("place")!.Block, look, new Screens(), screen, (root.W, root.H)));
		// Ten units a letter: nine letters a line of 100.
		Assert.Equal((100.0, 20.0), (placed.W, placed.H));
	}

	private sealed class Screens : IUiAnchors
	{
		public bool TryGet(string rectangle, out CUiRect rect)
		{
			rect = new CUiRect(0, 0, 1920, 1080);
			return rectangle == "screen";
		}
	}

	[Fact]
	public void A_card_is_shut_into_a_line_after_it_is_thrown_and_then_fades()
	{
		var files = new UiFiles("""
			window = { name = "w" leave = { kind = together
				flash = { colour = "#FF0000" time = 0.4 }
				sequence = { scale = { from = 1 to = 1.1 time = 0.1 } shut = { about = chosen time = 0.2 width = 3 colour = "#FF8000" glow = 16 } fade = { time = 0.1 } } }
				label = { text = "x" } }
			""");
		files.NoProblems();
		CUiLook look = files.Look();
		CUiAnimationPlay.Spec leave = CUiAnimationPlay.Read(files.Set.Windows["w"].Props.Get("leave"), look)!;
		Assert.Equal(0.4, CUiAnimationPlay.Length(leave), 9);
		CUiAnimFrame at = CUiAnimationPlay.Sample(leave, 0.05, Top, look, leaving: true);
		Assert.Equal((1.05, 0.0, 1.0), (System.Math.Round(at.Scale, 9), at.Shut, at.Opacity));
		at = CUiAnimationPlay.Sample(leave, 0.2, Top, look, leaving: true);
		Assert.Equal(0.5, at.Shut, 9);
		Assert.Equal("chosen", at.About);
		Assert.Equal((3.0, 16.0), (at.ShutLine.Width, at.ShutLine.Glow));
		Assert.Equal(0.2, at.ShutLine.Light.A, 9);          // the line's own colour, faint, where no light is given
		at = CUiAnimationPlay.Sample(leave, 0.35, Top, look, leaving: true);
		Assert.Equal(1, at.Shut, 9);
		Assert.Equal(0.5, at.Opacity, 9);
	}

	[Fact]
	public void An_animation_may_wake_the_materials_as_it_begins()
	{
		var files = new UiFiles("""
			animation = { name = light kind = fade time = 0 wakes = yes }
			window = { name = "w" enter = light leave = { kind = fade time = 0.4 } label = { text = "x" } }
			""");
		files.NoProblems();
		CUiLook look = files.Look();
		Assert.True(CUiAnimationPlay.Wakes(CUiAnimationPlay.Read(files.Set.Windows["w"].Props.Get("enter"), look)!));
		Assert.False(CUiAnimationPlay.Wakes(CUiAnimationPlay.Read(files.Set.Windows["w"].Props.Get("leave"), look)!));
	}

	[Fact]
	public void The_line_a_card_is_shut_into_may_draw_together_to_a_point()
	{
		var files = new UiFiles("""
			window = { name = "w" leave = { kind = shut time = 0.4 to_point = 0.25 } label = { text = "x" } }
			window = { name = "v" leave = { kind = shut time = 0.4 } label = { text = "x" } }
			""");
		files.NoProblems();
		CUiLook look = files.Look();
		CUiAnimationPlay.Spec leave = CUiAnimationPlay.Read(files.Set.Windows["w"].Props.Get("leave"), look)!;
		Assert.Equal(0.4, CUiAnimationPlay.Length(leave), 9);
		CUiAnimFrame at = CUiAnimationPlay.Sample(leave, 0.15, Top, look, leaving: true);
		Assert.Equal((0.5, 0.0), (System.Math.Round(at.Shut, 9), at.ShutPoint));
		at = CUiAnimationPlay.Sample(leave, 0.35, Top, look, leaving: true);
		Assert.Equal((1.0, 0.5), (at.Shut, System.Math.Round(at.ShutPoint, 9)));
		at = CUiAnimationPlay.Sample(leave, 0.4, Top, look, leaving: true);
		Assert.Equal((1.0, 1.0), (at.Shut, at.ShutPoint));
		// Without it, as it was: shut over the whole of its time, the line as wide as the window to its end.
		leave = CUiAnimationPlay.Read(files.Set.Windows["v"].Props.Get("leave"), look)!;
		at = CUiAnimationPlay.Sample(leave, 0.2, Top, look, leaving: true);
		Assert.Equal((0.5, 0.0), (at.Shut, at.ShutPoint));
	}

	[Fact]
	public void A_card_darkens_as_it_sinks_and_opens_out_of_its_strip()
	{
		var files = new UiFiles("""
			animation = { name = back kind = together slide = { from = { 0 0 } to = { 0 34 } time = 1 } shade = { to = 0.4 time = 1 } }
			animation = { name = raised kind = reveal from = strip time = 1 colour = "#101010" }
			window = { name = "w" deck = { name = "events" back = back raise = raised } label = { text = "x" } }
			""");
		files.NoProblems();
		CUiLook look = files.Look();
		var deck = files.Set.Windows["w"].Props.Get("deck")!.Block!;
		CUiAnimFrame at = CUiAnimationPlay.Sample(CUiAnimationPlay.Read(deck.Get("back"), look)!, 0.5, Top, look);
		Assert.Equal((0.0, 17.0, 0.2), (at.Dx, at.Dy, System.Math.Round(at.Shade, 9)));
		at = CUiAnimationPlay.Sample(CUiAnimationPlay.Read(deck.Get("raise"), look)!, 0.25, Top, look);
		Assert.Equal((0.25, "strip"), (at.Reveal, at.RevealFrom));
		Assert.Equal(1, at.RevealColour.A);
	}
}
