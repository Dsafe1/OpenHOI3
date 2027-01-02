using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Styles;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>
/// What the theatres screen's page needed of the language (<c>docs/mechanics/uilanguage.md</c>, 24): the game's pictures in
/// a text's line, a row told which of its list it is, and a hole of a template filled with nothing.
/// </summary>
public class UiTheatresPageTests
{
	private static readonly CUiAdvanceMeasure Measure = new((_, _) => 0.5);

	private static double Width(string text, double size, double spacing = 0, bool upper = false) =>
		Measure.Width(text, CUiTextStyle.Default with { Spacing = spacing, Upper = upper }, size);

	[Fact]
	public void A_counter_in_a_text_is_as_wide_beside_its_words_as_the_originals()
	{
		Assert.Equal(16 + CCounterIcons.Advance, Width("31£armour_brigade", 16), 3);
		// Larger words, a larger counter.
		Assert.Equal(2 * (16 + CCounterIcons.Advance), Width("31£armour_brigade", 32), 3);
		Assert.Equal(CFlagIcons.Advance + 8 * 3, Width("@ITA one"[..4] + "abc", 16), 3);
		Assert.Equal(CStrengthIcons.Advance + 8, Width("{07x", 16), 3);
	}

	[Fact]
	public void Spacing_stands_between_a_picture_and_the_letters_beside_it()
	{
		// 3, 1, the counter, a comma: three gaps of two.
		Assert.Equal(8 * 3 + CCounterIcons.Advance + 3 * 2, Width("31£infantry,", 16, spacing: 2), 3);
	}

	[Fact]
	public void Its_pictures_are_as_large_as_beside_another_size_where_the_text_says_so()
	{
		var style = new CUiTextStyle { Size = 12, Pictures = 16 };
		Assert.Equal(16, style.PicturesAt(12));
		Assert.Equal(8, style.PicturesAt(6));               // drawn at half its size, they are half as large too
		Assert.Equal(12, new CUiTextStyle { Size = 12 }.PicturesAt(12));
	}

	[Fact]
	public void Capitals_leave_a_pictures_name_as_it_is_looked_up_by()
	{
		Assert.Equal("NEEDS 18£infantry_brigade, 5£armour OF @ITA", CUiTextPictures.Upper("needs 18£infantry_brigade, 5£armour of @ITA"));
		Assert.Equal(Width("18£infantry_brigade", 16), Width("18£infantry_brigade", 16, upper: true), 3);
	}

	[Theory]
	[InlineData(4, 2)]      // inside the counter's name: before its mark
	[InlineData(1, 1)]
	[InlineData(12, 11)]    // inside the flag's tag
	public void A_text_is_never_cut_inside_a_picture(int keep, int cut)
	{
		Assert.Equal(cut, CUiTextPictures.Cut("18£infantry@ITA", keep));
	}

	[Fact]
	public void A_text_wraps_between_its_counts_and_not_inside_one()
	{
		var text = "18£infantry, 5£armour, 2£cavalry";
		var lines = CUiWordWrap.Lines(text, run => Width(run, 16), 110);
		Assert.Equal(new[] { "18£infantry, 5£armour,", "2£cavalry" }, lines);
	}

	[Fact]
	public void A_hole_filled_with_nothing_holds_nothing()
	{
		var files = new UiFiles("""
			template = { name = "head" params = { title }
				row = { label = { text = "$title$" } block = { name = steps button = { name = "left" } button = { name = "right" } } button = { name = "close" } } }
			window = { name = "with" row = { use = { template = head title = "a" } } }
			window = { name = "without" row = { use = { template = head title = "a" steps = { } } } }
			""");
		files.NoProblems();
		List<string> Elements(string window) => UiLayoutBuilderTests.Lay(files, window).Item1.Nodes.Skip(1).Where(node => node.IsElement).Select(node => node.Name).ToList();
		Assert.Equal(new[] { "left", "right", "close" }, Elements("with"));
		Assert.Equal(new[] { "close" }, Elements("without"));
	}

	[Fact]
	public void An_odd_row_is_a_state_a_style_may_answer()
	{
		var files = new UiFiles("""
			style = { name = "row" layers = { band = { kind = fill colour = "#00000000" } } odd = { band = { colour = "#FFFFFF10" } } }
			window = { name = "w" style = row row = { width = 10 height = 10 } }
			""");
		files.NoProblems();
		var sheet = new CUiStyleSheet(files.Look());
		Assert.Equal(0, sheet.Compute("row", new HashSet<string>()).Layers.Single().Colour.A, 3);
		Assert.Equal(16 / 255.0, sheet.Compute("row", new HashSet<string> { "odd" }).Layers.Single().Colour.A, 3);
	}
}
