using System.Linq;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Interface.Ui.Motion;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>
/// A value that changes (<c>docs/mechanics/uilanguage.md</c>, section 14.1): the top bar's forms of figure read with their
/// escapes, separators, signs and short forms; the direction; each kind's output at given times; a change arriving
/// mid-way; <c>calm</c>; a count ending on the screen's text to the character.
/// </summary>
public class UiValueChangeTests
{
	private const string Theme = """
		theme = { name = "t" tokens = {
			colour = { figure_up = "#85C775CC" figure_down = "#F55C47CC" }
			motion = { figure = { time = 0.28 ease = linear } quick = { time = 0.2 } }
			number = { figure_calm = 0.5 }
		} }
		""";

	private static (CUiValueChange Change, CUiLook Look) Make(string change)
	{
		var files = new UiFiles(Theme + "\nstyle = { name = \"f\" change = " + change + " }");
		files.NoProblems();
		CUiLook look = files.Look();
		return (new CUiValueChange(files.Set.Styles["f"].Props.Get("change")!.Block, look), look);
	}

	[Fact]
	public void Words_are_typed_in_a_letter_at_a_time_with_a_cursor_and_then_what_waits_ticks_after_them()
	{
		(CUiValueChange change, _) = Make("""{ kind = type rate = 10 cursor = "#FF0000" wait = "..." wait_rate = 2 calm = 0 }""");
		change.Write("", 0);
		change.Write("ready", 1);
		Assert.Equal("re", change.Frame(1.25).Shown);
		Assert.True(change.Frame(1.25).Cursor.A > 0);
		Assert.Equal("ready", change.Frame(1.6).Shown);
		Assert.Equal(0, change.Frame(1.6).Cursor.A);
		Assert.Equal("ready..", change.Frame(2.6).Shown);
		Assert.Equal("ready", change.Frame(3.6).Shown);
		Assert.True(change.Playing(100));
		Assert.Equal(change.Standing(2.6), change.Standing(2.61));
		change.Write("done", 4);
		Assert.Equal("d", change.Frame(4.15).Shown);
	}

	[Fact]
	public void A_slide_goes_as_far_as_it_says_fading_where_asked()
	{
		(CUiValueChange change, _) = Make("{ kind = slide from = bottom by = 0.4 fading = yes time = 1 ease = linear calm = 0 }");
		change.Write("01", 0);
		change.Write("02", 1);
		CUiChangeFrame half = change.Frame(1.5);
		Assert.Null(change.Standing(1.5));
		Assert.Equal("01", half.Leaving);
		Assert.Equal(0.5, half.LeavingAlpha, 9);
		Assert.Equal(0.5, half.ShownAlpha, 9);
		Assert.Equal(-0.2, half.LeavingOffset.Y, 9);
		Assert.Equal(0.2, half.ShownOffset.Y, 9);
	}

	[Fact]
	public void A_block_comes_hot_as_it_is_lit_and_cools_and_those_lit_before_it_was_seen_are_cold()
	{
		var heat = new CUiBlockHeat();
		heat.Take(2, 10, 0.5);
		Assert.False(heat.Any(10));
		heat.Take(4, 20, 0.5);
		Assert.Equal(0, heat.Of(1, 20));
		Assert.Equal(1, heat.Of(3, 20), 9);
		Assert.Equal(0.5, heat.Of(2, 20.25), 9);
		Assert.False(heat.Any(20.5));
	}

	[Theory]
	[InlineData("46968", 46968)]
	[InlineData("2.5M", 2_500_000)]
	[InlineData("-1.2k", -1200)]
	[InlineData("+12", 12)]
	[InlineData("1,234.5", 1234.5)]
	[InlineData("IC: §G120§!/135", 120)]
	[InlineData("§R-3.25%", -3.25)]
	[InlineData("12 Men", 12)]
	public void The_number_is_the_first_in_the_text_its_escapes_passed_over(string text, double expected)
	{
		Assert.Equal(expected, CUiValueText.Figure(text)!.Value, 9);
	}

	[Fact]
	public void A_text_is_split_into_characters_each_with_its_escapes_colour_a_flag_one_character()
	{
		var units = CUiValueText.Split("§G+12§! @GER");
		Assert.Equal(new[] { "+", "1", "2", " ", "@GER" }, units.Select(unit => unit.Text));
		Assert.Equal(new[] { 'G', 'G', 'G', '!', '!' }, units.Select(unit => unit.Colour));
		Assert.Equal(135, CUiValueText.Figure("120/135", 2)!.Value);
		Assert.Null(CUiValueText.Figure("none"));
	}

	[Theory]
	[InlineData("2.4M", "2.5M", EUiDirection.Up)]
	[InlineData("-1.2k", "-1.3k", EUiDirection.Down)]
	[InlineData("999", "1.0k", EUiDirection.Up)]
	[InlineData("12", "12", EUiDirection.Same)]
	[InlineData("idle", "busy", EUiDirection.Same)]
	[InlineData("§G46968", "§R46000", EUiDirection.Down)]
	public void The_direction_is_the_numbers(string old, string @new, EUiDirection expected)
	{
		Assert.Equal(expected, CUiValueText.Direction(old, @new));
	}

	[Fact]
	public void A_figure_between_is_written_in_the_new_texts_own_form()
	{
		var units = CUiValueText.Split("§G+1,250.0k");
		CUiFigure form = CUiValueText.Figure(units)!;
		Assert.Equal("§G+1,100.5k", CUiValueText.WriteLike(1_100_500, units, form));
		Assert.Equal("§G-2.0k", CUiValueText.WriteLike(-2000, units, form));
	}

	[Fact]
	public void The_first_value_is_shown_at_once_and_one_written_while_hidden_too()
	{
		(CUiValueChange change, _) = Make("{ kind = roll as = @motion.figure }");
		change.Write("100", 0);
		Assert.True(change.Frame(0).Ended);
		change.Write("200", 1, atOnce: true);
		Assert.True(change.Frame(1).Ended);
		Assert.Equal("200", change.Frame(1).Shown);
	}

	[Fact]
	public void A_roll_turns_each_changed_character_from_the_right_stagger_apart_and_up_for_a_rise()
	{
		(CUiValueChange change, _) = Make("{ kind = roll as = @motion.figure stagger = 0.1 from = right }");
		change.Write("1290", 0);
		change.Write("1305", 10);
		Assert.Equal(EUiDirection.Up, change.Direction);
		CUiChangeFrame frame = change.Frame(10.14);
		var roll = frame.Roll!;
		Assert.Equal(new[] { false, true, true, true }, roll.Select(cell => cell.Changed));
		Assert.Equal(0.5, roll[3].Turned, 9);              // the rightmost first: 0.14 of 0.28
		Assert.Equal(0.04 / 0.28, roll[2].Turned, 9);      // the next 0.1 later
		Assert.Equal(0, roll[1].Turned, 9);
		Assert.Equal(-0.3, roll[3].OldOffset(EUiDirection.Up), 9);
		Assert.Equal(0.3, roll[3].NewOffset(EUiDirection.Up), 9);
		Assert.Equal("1305", frame.Shown);
		Assert.True(change.Frame(10.48).Ended);             // 0.28 and two staggers
	}

	[Fact]
	public void A_change_during_a_roll_keeps_the_landed_characters_and_rolls_the_rest_to_the_newest()
	{
		(CUiValueChange change, _) = Make("{ kind = roll as = @motion.figure stagger = 0.2 calm = 0 }");
		change.Write("11", 0);
		change.Write("22", 10);
		// At 10.2 the right digit has turned past half; the left has not begun.
		change.Write("33", 10.2);
		CUiChangeFrame frame = change.Frame(10.2);
		Assert.Equal("1", frame.Roll![0].Old.Text);
		Assert.Equal("2", frame.Roll![1].Old.Text);
		Assert.Equal("33", change.Text);
	}

	[Fact]
	public void A_count_runs_through_the_figures_between_and_ends_on_the_screens_text_to_the_character()
	{
		(CUiValueChange change, _) = Make("{ kind = count time = 1 }");
		change.Write("§Y1.0M", 0);
		change.Write("§Y2.0M", 5);
		Assert.Equal("§Y1.5M", change.Frame(5.5).Shown);
		Assert.Equal("§Y2.0M", change.Frame(6).Shown);
		Assert.True(change.Frame(6).Ended);
		// A count goes on from the figure showing.
		change.Write("§Y3.0M", 5.5);
		Assert.Equal("§Y1.8M", change.Frame(5.7).Shown);         // from the 1.5M showing, a fifth of the way to 3.0M
	}

	[Fact]
	public void By_direction_a_rise_flashes_and_lifts_together_and_a_fall_flashes_red()
	{
		(CUiValueChange change, CUiLook look) = Make("""
			{ kind = roll as = @motion.figure calm = 0
			  up   = { together = { flash = { colour = @colour.figure_up time = 0.4 } lift = { of = node by = 1.5 time = 0.2 } } }
			  down = { flash = { colour = @colour.figure_down time = 0.4 } } }
			""");
		change.Write("10", 0);
		change.Write("12", 1);
		CUiChangeFrame up = change.Frame(1.1);
		Assert.Equal(look.Colour("figure_up"), up.Flash);
		Assert.Equal(0.75, up.FlashStrength, 9);
		Assert.Equal(1.5, up.Lift, 9);                      // half way through its time: the top of its rise
		Assert.Equal("node", up.ScaleOf);
		Assert.NotNull(up.Roll);
		change.Write("9", 3);
		CUiChangeFrame down = change.Frame(3.2);
		Assert.Equal(look.Colour("figure_down"), down.Flash);
		Assert.Equal(0, down.Lift);
		Assert.True(change.Frame(3.4).Ended);
	}

	[Fact]
	public void Changes_closer_than_calm_show_at_once_with_their_flash_held_until_the_figure_stands()
	{
		(CUiValueChange change, _) = Make("""
			{ kind = roll as = @motion.figure calm = @number.figure_calm up = { flash = { colour = @colour.figure_up time = 0.4 } } }
			""");
		change.Write("10", 0);
		change.Write("11", 5);
		Assert.NotNull(change.Frame(5.1).Roll);             // far enough from the last: it rolls
		change.Write("12", 5.2);                            // 0.2 after: calm
		CUiChangeFrame calm = change.Frame(5.3);
		Assert.Null(calm.Roll);
		Assert.Equal("12", calm.Shown);
		Assert.Equal(1, calm.FlashStrength);
		change.Write("13", 5.6);
		Assert.Equal(1, change.Frame(6.0).FlashStrength);   // still held: 0.4 since the last
		Assert.Equal(0.5, change.Frame(6.3).FlashStrength, 9);    // let go at 6.1, over 0.4
		Assert.True(change.Frame(6.5).Ended);
		change.Write("14", 7);
		Assert.NotNull(change.Frame(7.1).Roll);             // stood long enough: the next rolls again
	}

	[Fact]
	public void Fade_and_slide_draw_the_old_words_leaving_and_pulse_grows_and_settles()
	{
		(CUiValueChange fade, _) = Make("{ kind = fade time = 1 calm = 0 }");
		fade.Write("a", 0);
		fade.Write("b", 1);
		CUiChangeFrame half = fade.Frame(1.5);
		Assert.Equal("a", half.Leaving);
		Assert.Equal(0.5, half.LeavingAlpha, 9);
		Assert.Equal(0.5, half.ShownAlpha, 9);
		(CUiValueChange slide, _) = Make("{ kind = slide from = left time = 1 calm = 0 }");
		slide.Write("a", 0);
		slide.Write("b", 1);
		Assert.Equal((-0.75, 0.0), slide.Frame(1.25).ShownOffset);
		Assert.Equal((0.25, 0.0), slide.Frame(1.25).LeavingOffset);
		(CUiValueChange pulse, _) = Make("{ kind = pulse scale = 1.2 time = 1 calm = 0 }");
		pulse.Write("1", 0);
		pulse.Write("2", 1);
		Assert.Equal(1.2, pulse.Frame(1.5).Scale, 9);
		Assert.Equal(1, pulse.Frame(2).Scale, 9);
	}
}
