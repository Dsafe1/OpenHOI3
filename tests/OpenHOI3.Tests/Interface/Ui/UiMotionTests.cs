using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Motion;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>
/// Every ease by its values at given times, a transition from where it stands, an approach that does not depend on the
/// frame rate, and the animations of windows and nodes (<c>docs/mechanics/uilanguage.md</c>, sections 9.3 and 14).
/// </summary>
public class UiMotionTests
{
	[Theory]
	[InlineData("linear", 0.5, 0.5)]
	[InlineData("in_sine", 0.5, 0.2928932188)]
	[InlineData("out_sine", 0.5, 0.7071067812)]
	[InlineData("in_out_sine", 0.25, 0.1464466094)]
	[InlineData("in_quad", 0.5, 0.25)]
	[InlineData("out_quad", 0.5, 0.75)]
	[InlineData("in_out_quad", 0.25, 0.125)]
	[InlineData("in_out_quad", 0.75, 0.875)]
	[InlineData("in_cubic", 0.5, 0.125)]
	[InlineData("out_cubic", 0.5, 0.875)]
	[InlineData("in_out_cubic", 0.25, 0.0625)]
	[InlineData("in_quart", 0.5, 0.0625)]
	[InlineData("out_quart", 0.5, 0.9375)]
	[InlineData("in_out_quart", 0.25, 0.03125)]
	[InlineData("in_quint", 0.5, 0.03125)]
	[InlineData("out_quint", 0.5, 0.96875)]
	[InlineData("in_out_quint", 0.75, 0.984375)]
	[InlineData("in_expo", 0.5, 0.03125)]
	[InlineData("out_expo", 0.5, 0.96875)]
	[InlineData("in_out_expo", 0.25, 0.015625)]
	[InlineData("in_circ", 0.5, 0.1339745962)]
	[InlineData("out_circ", 0.5, 0.8660254038)]
	[InlineData("in_out_circ", 0.25, 0.0669872981)]
	[InlineData("in_back", 0.5, -0.0876975)]
	[InlineData("out_back", 0.5, 1.0876975)]
	[InlineData("in_out_back", 0.25, -0.0996818)]
	[InlineData("in_elastic", 0.5, -0.015625)]
	[InlineData("out_elastic", 0.5, 1.015625)]
	[InlineData("in_out_elastic", 0.75, 0.9880306)]
	[InlineData("in_bounce", 0.5, 0.234375)]
	[InlineData("out_bounce", 0.5, 0.765625)]
	[InlineData("in_out_bounce", 0.25, 0.1171875)]
	public void Each_ease_has_its_value_at_a_given_time(string name, double t, double expected)
	{
		Assert.Equal(expected, CUiEase.Apply(new CUiEaseSpec(name), t), 6);
	}

	[Fact]
	public void Every_ease_starts_at_nought_and_ends_at_one()
	{
		foreach (string name in OpenHOI3.Content.Ui.Registry.CUiEases.Names)
		{
			Assert.Equal(0, CUiEase.Apply(new CUiEaseSpec(name), 0), 9);
			Assert.Equal(1, CUiEase.Apply(new CUiEaseSpec(name), 1), 9);
		}
	}

	[Fact]
	public void Cubic_bezier_is_css_s_and_steps_jump_at_the_end_of_each_interval()
	{
		// CSS's `ease` is cubic-bezier(0.25, 0.1, 0.25, 1): half way through the time it is 80.24% of the way.
		var ease = new CUiEaseSpec("cubic_bezier") { Bezier = (0.25, 0.1, 0.25, 1) };
		Assert.Equal(0.8024033877, CUiEase.Apply(ease, 0.5), 6);
		Assert.Equal(0.3, CUiEase.Apply(new CUiEaseSpec("cubic_bezier") { Bezier = (0, 0, 1, 1) }, 0.3), 6);
		var steps = new CUiEaseSpec("steps") { Steps = 4 };
		Assert.Equal(0.25, CUiEase.Apply(steps, 0.3));
		Assert.Equal(0.75, CUiEase.Apply(steps, 0.99));
		Assert.Equal(1, CUiEase.Apply(steps, 1));
		Assert.Equal(0, CUiEase.Apply(steps, 0.2));
	}

	[Fact]
	public void An_approach_comes_to_the_same_place_at_sixty_frames_a_second_and_at_a_hundred_and_eighty()
	{
		var approach = new CUiMotionSpec(0, CUiEaseSpec.Linear) { Approach = 12 };
		double Run(int fps)
		{
			double value = 0, dt = 1.0 / fps;
			for (int frame = 0; frame < fps / 10; frame++)
			{
				value += (1 - Math.Exp(-12 * dt)) * (1 - value);
			}
			return value;
		}
		Assert.Equal(1 - Math.Exp(-1.2), CUiMotion.Share(approach, 0.1), 9);
		Assert.Equal(Run(60), Run(180), 9);
		Assert.Equal(Run(60), CUiMotion.Share(approach, 0.1), 9);
		Assert.False(CUiMotion.Done(approach, 0.5));
		Assert.True(CUiMotion.Done(approach, 0.6));            // 1 - exp(-7.2) is past 0.999
	}

	[Fact]
	public void A_change_of_aim_eases_from_where_the_value_stands()
	{
		var linear = new CUiMotionSpec(1, CUiEaseSpec.Linear);
		CUiTween tween = CUiTween.Still(0).Retarget(1, 10, linear);
		Assert.Equal(0.5, tween.At(10.5), 9);
		CUiTween back = tween.Retarget(0, 10.5, linear);
		Assert.Equal(0.5, back.At(10.5), 9);
		Assert.Equal(0.25, back.At(11), 9);
		Assert.True(back.Done(11.5));
		CUiTween colour = CUiTween.StillColour(CUiRgba.Black).RetargetColour(CUiRgba.White, 0, linear);
		Assert.True(colour.ColourAt(0.5).Near(new CUiRgba(0.5, 0.5, 0.5, 1)));
	}

	[Fact]
	public void A_face_eases_between_states_from_where_it_stands_and_each_states_share_beside_it()
	{
		var files = new UiFiles("""
			style = { name = "row" layers = { warm = { kind = fill colour = "#00000000" } }
					  hover = { lift = 2 warm = { colour = "#FF000080" } } transition = { time = 1 } }
			""");
		var sheet = new CUiStyleSheet(files.Look());
		var hover = new HashSet<string> { "hover" };
		var tween = new CUiStyleTween(sheet.Compute("row"));
		tween.Aim(sheet.Compute("row", hover), hover, 0);
		CUiComputedStyle half = tween.At(0.5);
		Assert.Equal(1, half.Lift, 9);
		// Towards a colour from a clear one it does not darken: red at half its alpha's way.
		Assert.True(half.Layers[0].Colour.Near(new CUiRgba(1, 0, 0, 128 / 255.0 / 2), 1e-6));
		Assert.Equal(0.5, tween.State("hover", 0.5), 9);
		Assert.True(tween.Moving(0.5));
		tween.Aim(sheet.Compute("row"), new HashSet<string>(), 0.5);
		Assert.Equal(1, tween.At(0.5).Lift, 9);
		Assert.Equal(0.5, tween.At(1).Lift, 9);
		Assert.True(tween.Done(1.5));
	}

	[Fact]
	public void A_groups_lean_and_a_layers_flicker_are_read_and_what_stays_says_so()
	{
		var files = new UiFiles("""
			window = { name = "w"
				group = { effect = lean
					animate = { on = leaving stay = yes together = { lean = { from = 0 to = 66 time = 1 } fade = { from = 1 to = 0 time = 1 } } }
					animate = { on = strike sequence = { fade = { layer = glare from = 0 to = 0.8 time = 1 } fade = { layer = glare from = 0.8 to = 0.2 time = 1 } } }
				} }
			""");
		files.NoProblems();
		CUiLook look = files.Look();
		var place = new CUiRect(0, 0, 100, 100);
		List<CUiAnimationPlay.Spec> own = files.Set.Windows["w"].Content[0].Props.Every("animate")
			.Select(animation => CUiAnimationPlay.Read(animation, look)!).ToList();
		CUiAnimFrame at = CUiAnimationPlay.Sample(own[0], 0.5, place, look);
		Assert.Equal((33.0, 0.5), (at.Lean, at.Opacity));
		Assert.Equal(66, CUiAnimationPlay.Sample(own[0], 9, place, look).Lean);
		Assert.True(CUiAnimationPlay.Stays(own[0]));
		Assert.False(CUiAnimationPlay.Stays(own[1]));
		Assert.Equal(0.4, CUiAnimationPlay.Sample(own[1], 0.5, place, look).LayerAlpha, 9);
		Assert.Equal(0.5, CUiAnimationPlay.Sample(own[1], 1.5, place, look).LayerAlpha, 9);
	}

	[Fact]
	public void A_motion_turned_in_the_middle_goes_back_from_where_it_stands()
	{
		var clock = new CUiToAndFro(2);
		Assert.Equal((0.0, false), (clock.At(5), clock.Moving(5)));
		clock.Turn(true, 10);
		Assert.Equal(1.5, clock.At(11.5), 9);
		clock.Turn(true, 11.5);                             // the way it goes already
		clock.Turn(false, 11.5);
		Assert.Equal(1.5, clock.At(11.5), 9);
		Assert.Equal(0.5, clock.At(12.5), 9);
		Assert.True(clock.Moving(12.5));
		Assert.Equal((0.0, false), (clock.At(13.5), clock.Moving(13.5)));
		clock.Turn(true, 20);
		Assert.Equal((2.0, false), (clock.At(30), clock.Moving(30)));
		clock.Turn(false, 30, rate: 2);
		Assert.Equal(1, clock.At(30.5), 9);
		clock.Rest(true);
		Assert.Equal(2, clock.At(0), 9);
	}

	[Fact]
	public void What_is_played_out_and_back_is_added_to_what_else_the_node_plays()
	{
		var files = new UiFiles(UiFiles.Later, """
			animation = { name = down on = away back = yes together = { rise = { from = 0 to = "@size.gap * 10" time = 1 } fade = { from = 1 to = 0.5 time = 1 } } }
			window = { name = "w" stack = { animate = { on = shown kind = rise from = 40 time = 1 } animate = { use = down } } }
			""");
		CUiLook look = files.Look();
		var place = new CUiRect(0, 0, 100, 100);
		List<CUiAnimationPlay.Spec> own = files.Set.Windows["w"].Content[0].Props.Every("animate")
			.Select(animation => CUiAnimationPlay.Read(animation, look)!).ToList();
		Assert.False(CUiAnimationPlay.GoesBack(own[0]));
		Assert.True(CUiAnimationPlay.GoesBack(own[1]));
		double far = CUiAnimationPlay.Sample(own[1], 1, place, look).Dy;
		Assert.True(far > 0);                               // a sum of a token's
		var held = new CUiHeldPlay("away", own[1], holds: false);
		CUiAnimFrame coming = CUiAnimationPlay.Sample(own[0], 0.5, place, look);
		Assert.Same(coming, held.Over(coming, 0.5, place, look));
		Assert.Null(held.Over(null, 0.5, place, look));
		held.Clock.Turn(true, 0.5);
		CUiAnimFrame both = held.Over(coming, 1, place, look)!;
		Assert.Equal(20 + far / 2, both.Dy, 6);
		Assert.Equal(0.75, both.Opacity, 6);
		// Under another look it goes on from where it was.
		var again = new CUiHeldPlay("away", own[1], holds: true);
		again.GoOnFrom(held);
		Assert.Equal(0.5, again.Clock.At(1), 9);
	}

	[Fact]
	public void A_drop_comes_from_wholly_past_the_upper_edge_of_its_place_and_goes_back_there()
	{
		var files = new UiFiles(UiFiles.Later, """
			window = { name = "w" enter = { kind = drop time = 1 } leave = { kind = drop to = top time = 1 } label = { text = "x" } }
			""");
		CUiLook look = files.Look();
		var place = new CUiRect(0, 100, 300, 200);
		CUiAnimationPlay.Spec enter = CUiAnimationPlay.Read(files.Set.Windows["w"].Props.Get("enter"), look)!;
		CUiAnimationPlay.Spec leave = CUiAnimationPlay.Read(files.Set.Windows["w"].Props.Get("leave"), look)!;
		Assert.Equal(-200, CUiAnimationPlay.Sample(enter, 0, place, look).Dy);
		Assert.Equal(-100, CUiAnimationPlay.Sample(enter, 0.5, place, look).Dy);
		CUiAnimFrame done = CUiAnimationPlay.Sample(enter, 1, place, look);
		Assert.Equal(0, done.Dy);
		Assert.True(done.Ended);
		Assert.Equal(-50, CUiAnimationPlay.Sample(leave, 0.25, place, look, leaving: true).Dy);
	}

	[Fact]
	public void An_offset_below_nought_is_the_other_way_and_not_the_whole_window()
	{
		var files = new UiFiles(UiFiles.Later, """
			window = {
				name = "w"
				enter = { together = { slide = { from = -60 time = 1 } rise = { from = 26 time = 1 } } }
				leave = { rise = { to = -26 time = 1 } }
				label = { text = "x" }
			}
			""");
		CUiLook look = files.Look();
		var place = new CUiRect(0, 0, 400, 700);
		CUiAnimFrame at = CUiAnimationPlay.Sample(CUiAnimationPlay.Read(files.Set.Windows["w"].Props.Get("enter"), look)!, 0, place, look);
		Assert.Equal((-60, 26), (at.Dx, at.Dy));
		at = CUiAnimationPlay.Sample(CUiAnimationPlay.Read(files.Set.Windows["w"].Props.Get("leave"), look)!, 1, place, look, leaving: true);
		Assert.Equal((0, -26), (at.Dx, at.Dy));
	}

	[Fact]
	public void Sequence_together_then_stagger_flash_and_pulse_play_as_written()
	{
		var files = new UiFiles(UiFiles.Later, """
			theme = { name = "t" tokens = { motion = { quick = { time = 0.5 } } } }
			animation = { name = "seal" kind = flash colour = "#FF0000" time = 1 }
			window = {
				name = "w"
				enter = { kind = sequence fade = { time = 1 } slide = { from = { 10 0 } time = 1 } then = { use = seal } }
				change = { kind = stagger step = 0.1 each = { kind = fade as = @motion.quick } }
				leave = { kind = pulse layer = glow time = 2 }
				label = { text = "x" }
			}
			""");
		CUiLook look = files.Look();
		var place = new CUiRect(0, 0, 100, 100);
		CUiAnimationPlay.Spec enter = CUiAnimationPlay.Read(files.Set.Windows["w"].Props.Get("enter"), look)!;
		Assert.Equal(3, CUiAnimationPlay.Length(enter));
		CUiAnimFrame at = CUiAnimationPlay.Sample(enter, 0.5, place, look);
		Assert.Equal(0.5, at.Opacity, 9);
		Assert.Equal(10, at.Dx, 9);                         // the slide holds where it starts until its turn
		at = CUiAnimationPlay.Sample(enter, 1.5, place, look);
		Assert.Equal(1, at.Opacity, 9);
		Assert.Equal(5, at.Dx, 9);
		at = CUiAnimationPlay.Sample(enter, 2.25, place, look);
		Assert.Equal(0.75, at.FlashStrength, 9);
		Assert.False(at.Ended);
		CUiAnimationPlay.Spec stagger = CUiAnimationPlay.Read(files.Set.Windows["w"].Props.Get("change"), look)!;
		Assert.Equal(0.8, CUiAnimationPlay.Length(stagger, children: 4), 9);
		Assert.Equal(0.6, CUiAnimationPlay.Sample(stagger, 0.5, place, look, child: 2, children: 4).Opacity, 9);
		CUiAnimationPlay.Spec pulse = CUiAnimationPlay.Read(files.Set.Windows["w"].Props.Get("leave"), look)!;
		Assert.Equal(1, CUiAnimationPlay.Sample(pulse, 1, place, look).Pulse, 9);
		Assert.Equal(0, CUiAnimationPlay.Sample(pulse, 4, place, look).Pulse, 9);
		Assert.Equal("glow", CUiAnimationPlay.Sample(pulse, 4, place, look).PulseKey);
		Assert.False(CUiAnimationPlay.Sample(pulse, 400, place, look).Ended);
	}
}
