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
}
