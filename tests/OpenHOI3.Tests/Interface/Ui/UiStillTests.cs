using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Map;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Motion;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>
/// A look under which nothing moves, the player's <c>interface_animation_speed = 0</c> (<c>docs/mechanics/uilanguage.md</c>, section
/// 14.2): every declared motion is at its end as it begins, whatever it was written as, and what it had to say is still to be seen.
/// </summary>
public class UiStillTests
{
	private static readonly CUiRect Place = new(0, 0, 200, 100);

	private const string Theme = """
		theme = { name = "t" tokens = { motion = { come = { time = 0.4 ease = out_cubic delay = 0.1 } follow = { approach = 9 } leap = { spring = { stiffness = 100 } } } number = { motion_pace = 2 } } }
		""";

	private static (CUiAnimationPlay.Spec? Spec, CUiLook Look) Read(string animation)
	{
		var files = new UiFiles(Theme + "\nanimation = { name = \"a\" " + animation + " }\nwindow = { name = \"w\" enter = a }");
		files.NoProblems();
		CUiLook look = files.Look(still: true);
		return (CUiAnimationPlay.Read(files.Set.Windows["w"].Props.Get("enter"), look), look);
	}

	[Theory]
	[InlineData("kind = drop from = top as = @motion.come")]
	[InlineData("kind = fade time = 2 delay = 5")]
	[InlineData("kind = reveal from = left time = 1")]
	[InlineData("kind = sweep time = 1 delay = 3")]
	[InlineData("kind = flash time = 1")]
	[InlineData("kind = sequence fade = { time = 1 } slide = { from = -60 time = 1 delay = 2 } scale = { from = 0.5 time = 3 }")]
	[InlineData("kind = together fade = { time = 1 } turn = { from = 90 to = 0 time = 1 } then = { drop = { from = top time = 1 } }")]
	[InlineData("kind = stagger step = 0.5 each = { kind = slide from = -60 time = 1 }")]
	[InlineData("kind = fade time = 1 loop = 3")]
	public void An_animation_is_at_its_end_as_it_begins(string animation)
	{
		(CUiAnimationPlay.Spec? spec, CUiLook look) = Read(animation);
		Assert.Equal(0, CUiAnimationPlay.Length(spec!, 8));
		CUiAnimFrame frame = CUiAnimationPlay.Sample(spec!, 0, Place, look, child: 7, children: 8);
		Assert.True(frame.Ended);
		Assert.Equal((0.0, 0.0, 1.0, 1.0, 0.0), (frame.Dx, frame.Dy, frame.Opacity, frame.Scale, frame.Turn));
		Assert.Equal((1.0, 1.0, 0.0), (frame.Reveal, frame.Sweep, frame.FlashStrength));
	}

	[Fact]
	public void One_begun_after_the_frames_clock_was_read_is_over_in_that_frame_too()
	{
		// A card raised in the middle of a frame: its beginning is a moment later than the time the frame goes by.
		(CUiAnimationPlay.Spec? spec, CUiLook look) = Read("kind = reveal from = strip as = @motion.come");
		CUiAnimFrame frame = CUiAnimationPlay.Sample(spec!, -0.004, Place, look);
		Assert.Equal((1.0, true), (frame.Reveal, frame.Ended));
		Assert.Equal(1, CUiMotion.Share(look.Motion("follow"), -0.004));
	}

	[Fact]
	public void What_ends_elsewhere_than_it_rests_ends_there()
	{
		(CUiAnimationPlay.Spec? spec, CUiLook look) = Read("stay = yes together = { fade = { from = 1 to = 0 time = 1 } rise = { from = 0 to = 300 time = 1 } }");
		CUiAnimFrame frame = CUiAnimationPlay.Sample(spec!, 0, Place, look);
		Assert.True(CUiAnimationPlay.Stays(spec!));
		Assert.Equal((0.0, 300.0), (frame.Opacity, frame.Dy));
	}

	[Fact]
	public void A_loop_without_end_is_not_played_and_a_light_that_swells_stands_as_bright_as_it_gets()
	{
		Assert.Null(Read("kind = turn from = 0 to = 360 time = 2 loop = yes").Spec);
		(CUiAnimationPlay.Spec? spec, CUiLook look) = Read("kind = pulse layer = alarm from = 0.05 to = 0.8 time = 0.9");
		CUiPulse pulse = Assert.Single(CUiPulse.Of(spec!, 10, look));
		Assert.False(pulse.Moves());
		Assert.Equal(new[] { 0.8, 0.8, 0.8 }, new[] { 10, 10.45, 99 }.Select(pulse.At));
		(spec, look) = Read("kind = pulse from = 1 to = 0.44 time = 2.4");
		Assert.Equal(1.0, Assert.Single(CUiPulse.Of(spec!, 0, look)).At(1.2));
	}

	[Fact]
	public void One_begun_while_things_moved_is_ended_by_the_same_rule()
	{
		var files = new UiFiles("animation = { name = \"a\" kind = sequence fade = { time = 1 } pulse = { time = 1 } turn = { to = 9 time = 1 loop = yes } }\nwindow = { name = \"w\" enter = a }");
		CUiAnimationPlay.Spec moving = CUiAnimationPlay.Read(files.Set.Windows["w"].Props.Get("enter"), files.Look())!;
		Assert.True(double.IsInfinity(CUiAnimationPlay.Length(moving)));
		CUiAnimationPlay.Spec still = CUiAnimationPlay.Stilled(moving)!;
		Assert.Equal(0, CUiAnimationPlay.Length(still));
		Assert.Equal(new[] { "fade", "pulse" }, still.Parts.Select(part => part.Kind));
	}

	[Fact]
	public void What_goes_out_and_back_is_out_or_back_at_once()
	{
		(CUiAnimationPlay.Spec? spec, CUiLook look) = Read("back = yes on = away fade = { from = 1 to = 0 time = 0.4 }");
		var held = new CUiHeldPlay("away", spec!, holds: false);
		Assert.Null(held.Over(null, 0, Place, look));
		held.Clock.Turn(true, 1);
		Assert.True(held.IsPosed(1));
		Assert.False(held.Clock.Moving(1));
		Assert.Equal(0, held.Over(null, 1, Place, look)!.Opacity);
		held.Clock.Turn(false, 2);
		Assert.Null(held.Over(null, 2, Place, look));
	}

	[Fact]
	public void Every_motion_of_a_theme_takes_no_time_on_a_ground_too()
	{
		var files = new UiFiles("""
			theme = { name = "t" tokens = { motion = { come = { time = 0.4 delay = 0.1 } follow = { approach = 9 } leap = { spring = { stiffness = 100 } } } }
				ground = { name = "paper" tokens = { colour = { rest = "#000000" } } } }
			""");
		CUiLook look = files.Look(still: true);
		foreach (CUiLook on in new[] { look, look.On("paper") })
		{
			Assert.True(on.Still);
			Assert.Equal(0, on.Pace);
			foreach (string name in new[] { "come", "follow", "leap" })
			{
				Assert.False(on.Motion(name).Moves);
				Assert.Equal(1, CUiMotion.Share(on.Motion(name), 0));
			}
		}
		Assert.True(files.Look().Motion("follow").Moves);
	}

	[Theory]
	[InlineData("{ kind = roll time = 0.3 stagger = 0.05 }")]
	[InlineData("{ kind = count time = 1 calm = 0 }")]
	[InlineData("{ kind = type rate = 10 wait = \"...\" first = yes }")]
	[InlineData("{ kind = fade time = 1 up = { flash = { time = 1 } } }")]
	public void A_value_stands_as_it_is_written(string change)
	{
		var files = new UiFiles("style = { name = \"f\" change = " + change + " }");
		var value = new CUiValueChange(files.Set.Styles["f"].Props.Get("change")!.Block, files.Look(still: true));
		value.Write("100", 0);
		foreach ((string text, double at) in new[] { ("250", 1.0), ("251", 1.01), ("90", 5.0) })
		{
			value.Write(text, at);
			CUiChangeFrame frame = value.Frame(at);
			Assert.True(frame.Ended);
			Assert.False(value.Playing(at));
			Assert.Equal(text, frame.Shown);
			Assert.Null(frame.Roll);
			Assert.Equal(0, frame.FlashStrength);
		}
	}

	[Fact]
	public void The_pointer_lights_a_key_and_does_not_move_it()
	{
		var files = new UiFiles("""
			style = { name = "key" lift = 1 layers = { body = { kind = fill colour = "#101010" } } transition = { time = 0.2 }
				hover = { lift = 3 shift = { 2 0 } scale = 1.1 body = { colour = "#808080" } } held = { lift = -1 } chosen = { shift = { 5 0 } } }
			""");
		files.NoProblems();
		var hover = new HashSet<string> { "hover", "chosen" };
		CUiComputedStyle moves = new CUiStyleSheet(files.Look()).Compute("key", hover), still = new CUiStyleSheet(files.Look(still: true)).Compute("key", hover);
		Assert.Equal((3.0, 1.1), (moves.Lift, moves.Scale));
		Assert.Equal((1.0, 1.0, (5.0, 0.0)), (still.Lift, still.Scale, still.Shift));
		Assert.Equal(moves.Layers[0].Colour, still.Layers[0].Colour);
		Assert.False(still.Transition.Moves);
	}

	[Fact]
	public void A_markers_view_opens_at_once()
	{
		var files = new UiFiles("marker = { name = \"openhoi_battle_marker\" views = { opens = 300 size = { 14 14 } } free = { width = 10 height = 10 } }");
		OpenHOI3.Content.Ui.Values.CUiProps marker = files.Set.FindMarker("openhoi_battle_marker")!.Props;
		CMarkerViews? moving = CMarkerViews.Of(marker, files.Look()), still = CMarkerViews.Of(marker, files.Look(still: true));
		Assert.InRange(moving!.OpenAt(0.1), 0.01, 0.99);
		Assert.Equal(1, still!.OpenAt(0.001));
	}
}
