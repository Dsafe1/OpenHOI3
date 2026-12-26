using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Check;
using OpenHOI3.Interface.Ui.Hits;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>Each of the check's rules on a window made to break it (<c>docs/mechanics/uilanguage.md</c>, section 20.2).</summary>
public class UiCheckTests
{
	private static (CUiLaidWindow Window, CUiHits Hits, UiFiles Files) Check(string text, double width = 1920, double scale = 1,
		OpenHOI3.Content.Ui.CUiRegistry? registry = null)
	{
		var files = new UiFiles(registry ?? OpenHOI3.Content.Ui.CUiRegistry.Standard, text);
		(CUiTree tree, CUiLayoutBuilder builder, CUiBox root) = UiLayoutBuilderTests.Lay(files, "w", width, scale: scale);
		var window = new CUiLaidWindow(tree, root, builder.Styles, scale);
		return (window, CUiHits.Build(tree, root, builder.Styles, files.Look()), files);
	}

	private static List<string> Of(IEnumerable<CUiFinding> findings, EUiFinding kind) =>
		findings.Where(finding => finding.Kind == kind).Select(finding => finding.Name).ToList();

	[Fact]
	public void A_name_the_type_lacks_is_missing_and_one_of_the_types_neither_placed_nor_omitted_is_left_out()
	{
		(CUiLaidWindow window, _, _) = Check("""
			window = { name = "w" omit = { b } column = { text = { name = "a" } button = { name = "x" } } }
			""");
		List<CUiFinding> findings = CUiCheck.Elements(window, new[] { "a", "b", "c" });
		Assert.Equal(new[] { "x" }, Of(findings, EUiFinding.Missing));
		Assert.Contains("leaves out c", Assert.Single(findings, finding => finding.Kind == EUiFinding.LeftOut).Message);
		Assert.Contains("layer0.ui:1: missing: window w: places x", findings[0].ToString());
	}

	[Fact]
	public void Words_wider_than_their_room_close_to_it_cut_or_wrapped_and_a_starved_fill_are_each_reported()
	{
		(CUiLaidWindow window, _, _) = Check("""
			window = { name = "w" column = {
				label = { name = "over" text = "abcdefgh" size = 20 fit = overflow width = 50 }
				label = { name = "close" text = "abcdefgh" size = 20 width = 81 }
				label = { name = "cut" text = "abcdefgh" size = 20 fit = ellipsis width = 50 }
				label = { name = "tall" text = "aaaa bbbb" size = 20 width = 50 height = 20 }
				row = { name = "full" width = 50 spacer = { width = 40 } spacer = { width = 40 } spacer = { name = "starved" width = fill } }
			} }
			""");
		List<CUiFinding> findings = CUiCheck.Fits(window);
		Assert.Equal(new[] { "over", "tall", "full", "starved" }, Of(findings, EUiFinding.DoesNotFit));
		Assert.Equal(new[] { "close" }, Of(findings, EUiFinding.Close));
		Assert.Equal(new[] { "cut" }, Of(findings, EUiFinding.CutOff));
		Assert.True(findings.Single(finding => finding.Kind == EUiFinding.Close).IsNote);
	}

	[Fact]
	public void Words_as_wide_as_their_box_because_it_is_sized_by_them_are_not_close_and_one_word_at_the_floor_is_not_wrapped()
	{
		(CUiLaidWindow window, _, _) = Check("""
			window = { name = "w" column = {
				label = { name = "own" text = "abcdefgh" size = 20 }
				label = { name = "word" text = "abcdefgh" size = 12 fit = shrink width = 30 }
			} }
			""", scale: 0.5);
		List<CUiFinding> findings = CUiCheck.Fits(window);
		Assert.Empty(Of(findings, EUiFinding.Close));
		Assert.Empty(Of(findings, EUiFinding.CutOff));
		Assert.Equal(new[] { "word" }, Of(findings, EUiFinding.DoesNotFit));
	}

	[Fact]
	public void Words_that_wrap_at_their_own_size_are_not_noted_where_the_floor_takes_no_more_lines()
	{
		// The fake measure's letters are half the size wide: at 10 and at the floor of 22, four words of four in 40 are four lines.
		(CUiLaidWindow window, _, _) = Check("""
			window = { name = "w" column = { label = { name = "lines" text = "aaaa bbbb cccc dddd" size = 10 width = 40 } } }
			""", scale: 0.5);
		Assert.Empty(Of(CUiCheck.Fits(window), EUiFinding.CutOff));
	}

	[Fact]
	public void Only_what_a_player_presses_is_held_to_least_hit()
	{
		(CUiLaidWindow window, CUiHits hits, _) = Check("""
			window = { name = "w" row = { text = { name = "figure" size = { 10 10 } } icon = { name = "badge" size = { 10 10 } }
				button = { name = "go" size = { 10 10 } } } }
			""");
		Assert.Equal(new[] { "go" }, Of(CUiCheck.Sizes(window, hits, leastText: 1), EUiFinding.TooSmall));
	}

	[Fact]
	public void A_text_held_to_the_least_size_and_wrapped_is_noted_as_a_design_to_look_at()
	{
		(CUiLaidWindow window, _, _) = Check("""
			window = { name = "w" column = { label = { name = "small" text = "abcd efgh" size = 12 fit = shrink width = 60 } } }
			""", scale: 0.5);
		CUiFinding wrapped = Assert.Single(CUiCheck.Fits(window), finding => finding.Kind == EUiFinding.CutOff);
		Assert.Contains("held to the least size and wrap onto 2 lines", wrapped.Message);
	}

	[Fact]
	public void A_node_outside_the_clip_of_a_container_above_it_or_outside_the_screen_is_cut_off()
	{
		(CUiLaidWindow window, _, _) = Check("""
			window = { name = "w" column = { width = 1000
				free = { width = 50 height = 50 clip = yes spacer = { name = "inside" at = { 0 0 } size = { 10 10 } }
					spacer = { name = "past_clip" at = { 45 0 } size = { 10 10 } } }
				spacer = { name = "past_screen" width = 3000 height = 10 }
			} }
			""");
		List<CUiFinding> findings = CUiCheck.Outside(window, new CUiRect(0, 0, 1920, 1080));
		Assert.Equal(new[] { "past_clip", "past_screen" }, Of(findings, EUiFinding.CutOff));
	}

	[Fact]
	public void Siblings_overlapping_in_a_free_or_by_their_hit_areas_are_reported()
	{
		(CUiLaidWindow window, CUiHits hits, _) = Check("""
			window = { name = "w" free = { width = 200 height = 200
				key = { name = "a" at = { 0 0 } size = { 50 50 } }
				key = { name = "b" at = { 40 0 } size = { 50 50 } }
				key = { name = "c" at = { 80 0 } size = { 50 50 } over = yes }
				key = { name = "d" at = { 0 100 } size = { 50 50 } }
			} }
			""");
		List<CUiFinding> findings = CUiCheck.Overlaps(window, hits);
		// b over a, in the free and by their hit areas; c says over; d stands alone.
		Assert.Equal(new[] { "b", "b" }, Of(findings, EUiFinding.Overlap));
	}

	[Fact]
	public void A_hit_area_under_least_hit_and_words_under_the_least_size_are_too_small()
	{
		(CUiLaidWindow window, CUiHits hits, _) = Check("""
			window = { name = "w" row = { key = { name = "tiny" size = { 10 30 } } label = { name = "words" text = "a" size = 20 } } }
			""");
		List<CUiFinding> findings = CUiCheck.Sizes(window, hits, leastText: 24);
		Assert.Equal(new[] { "words", "tiny" }, Of(findings, EUiFinding.TooSmall));
	}

	[Fact]
	public void What_reads_the_screen_inside_a_tilt_lean_or_fade_or_on_the_huds_plane_is_reported()
	{
		(CUiLaidWindow window, _, UiFiles files) = Check("""
			style = { name = "glassy" layers = { body = { kind = fill material = glass } } }
			window = { name = "w" tilt = with_hud column = { row = { name = "pane" style = glassy width = 10 height = 10 } } }
			""", registry: UiFiles.Later);
		Assert.Equal(new[] { "pane" }, Of(CUiCheck.ScreenInGroups(window, files.Set), EUiFinding.BlurInGroup));
		(CUiLaidWindow grouped, _, UiFiles more) = Check("""
			window = { name = "w" column = { group = { effect = lean picture = { name = "behind" material = glass } }
				picture = { name = "free_of_it" material = glass } } }
			""", registry: UiFiles.Later);
		Assert.Equal(new[] { "behind" }, Of(CUiCheck.ScreenInGroups(grouped, more.Set), EUiFinding.BlurInGroup));
	}

	[Fact]
	public void An_element_taking_the_pointer_elsewhere_than_it_is_drawn_is_reported()
	{
		(CUiLaidWindow window, CUiHits hits, _) = Check("""
			window = { name = "w" row = { button = { name = "ok" size = { 40 20 } } button = { name = "cancel" size = { 40 20 } } } }
			""");
		int ok = window.Tree.Find("ok")!.Id, cancel = window.Tree.Find("cancel")!.Id;
		var taken = new Dictionary<int, CUiRect> { [ok] = new(0, 0, 40, 20), [cancel] = new(0, 0, 120, 60) };
		Assert.Equal(new[] { "cancel" }, Of(CUiCheck.HitsDrawn(window, hits, taken), EUiFinding.HitNotDrawn));
	}

	[Fact]
	public void A_colour_or_a_bare_length_written_in_a_window_is_not_themeable()
	{
		(CUiLaidWindow window, _, _) = Check("""
			theme = { name = "t" tokens = { size = { gap = 4 } } }
			window = { name = "w" column = { gap = @size.gap width = 300 label = { name = "l" text = "x" colour = "#FF0000" width = fill } } }
			""");
		List<CUiFinding> findings = CUiCheck.Themeable(window);
		Assert.Equal(2, findings.Count);
		Assert.Contains("width is a bare length, 300", findings[0].Message);
		Assert.Contains("colour is a colour written out", findings[1].Message);
	}

	[Fact]
	public void A_line_a_little_higher_than_its_room_and_words_nobody_sees_are_not_faults()
	{
		// The fake measure's line is as high as the size: 20 in 16 loses the air over its capitals, in 14 its letters.
		(CUiLaidWindow window, _, _) = Check("""
			window = { name = "w" column = {
				label = { name = "air" text = "ab" size = 20 height = 16 }
				label = { name = "letters" text = "ab" size = 20 height = 14 }
				label = { name = "clear" text = "abcdefgh" size = 20 width = 50 fit = ellipsis colour = "#00000000" }
				label = { name = "gone" text = "abcdefgh" size = 20 width = 50 fit = ellipsis opacity = 0 }
			} }
			""");
		Assert.Equal(new[] { "letters" }, CUiCheck.Fits(window).Select(finding => finding.Name));
	}

	[Fact]
	public void Words_that_are_a_guess_are_a_note_and_so_is_what_only_they_make_too_large()
	{
		(CUiLaidWindow window, _, _) = Check("""
			window = { name = "w" column = {
				label = { name = "guess" text = "abcdefgh" size = 20 fit = overflow width = 50 }
				label = { name = "said" text = "abcdefgh" size = 20 fit = overflow width = 50 }
				row = { name = "around" width = 50 label = { name = "wide" text = "abcdefgh" size = 20 fit = overflow } spacer = { width = 40 } }
			} }
			""");
		int[] guessed = window.Tree.Nodes.Where(node => node.Name is "guess" or "wide").Select(node => node.Id).ToArray();
		List<CUiFinding> findings = CUiCheck.Fits(window, guessed.ToHashSet());
		Assert.Contains("guess", Of(findings, EUiFinding.NoSample));
		Assert.Contains("around", Of(findings, EUiFinding.NoSample));
		Assert.Equal(new[] { "said" }, Of(findings, EUiFinding.DoesNotFit));
		Assert.All(findings.Where(finding => finding.Kind == EUiFinding.NoSample), finding => Assert.True(finding.IsNote));
	}

	[Fact]
	public void A_plate_past_the_screens_edge_cuts_nothing_and_a_turned_node_is_where_it_is_drawn()
	{
		(CUiLaidWindow window, _, _) = Check("""
			window = { name = "w" width = 1920 height = 1080 free = { width = fill height = fill
				column = { name = "plate" left = -16 top = 0 width = 200 height = 200 pad = { 0 0 0 16 }
					rule = { name = "seam" width = 4000 height = 1 } key = { name = "in" width = 20 height = 20 } }
				label = { name = "turned" left = 1850 top = 500 width = 90 height = 20 turn = 90 }
				key = { name = "past" left = 1910 top = 700 width = 20 height = 20 }
			} }
			""");
		var screen = new CUiRect(0, 0, 1920, 1080);
		double Turned(CUiTreeNode node) => node.Name == "turned" ? 90 : 0;
		Assert.Equal(new[] { "past" }, CUiCheck.Outside(window, screen, Turned).Select(finding => finding.Name));
		Assert.Equal(new[] { "turned", "past" }, CUiCheck.Outside(window, screen).Select(finding => finding.Name));
		Assert.Empty(CUiCheck.Outside(window, null));
	}

	[Fact]
	public void Lines_that_meet_and_texts_that_only_have_tooltips_do_not_overlap()
	{
		(CUiLaidWindow window, CUiHits hits, _) = Check("""
			window = { name = "w" free = { width = 200 height = 200
				rule = { name = "across" left = 0 top = 20 width = 100 height = 4 }
				rule = { name = "down" left = 50 top = 0 width = 4 height = 100 }
				stack = { name = "card" left = 90 top = 0 width = 40 height = 40 }
				label = { name = "words" text = "ab" left = 40 top = 60 width = 40 height = 20 }
			} }
			""");
		Assert.Equal(new[] { "words" }, CUiCheck.Overlaps(window, hits).Select(finding => finding.Name));

		(CUiLaidWindow texts, CUiHits areas, _) = Check("""
			window = { name = "w" stack = { text = { name = "a" size = { 50 50 } } text = { name = "b" size = { 50 50 } } } }
			""");
		Assert.Empty(CUiCheck.Overlaps(texts, areas));
	}
}
