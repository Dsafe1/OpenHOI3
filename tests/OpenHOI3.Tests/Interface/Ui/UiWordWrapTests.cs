using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Ui.Layout;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>A text broken into the lines a declared window draws, each drawn by itself (<c>docs/mechanics/uilanguage.md</c>, section 10.1).</summary>
public class UiWordWrapTests
{
	/// <summary>Ten units a letter, a colour escape none, as every measure has it.</summary>
	private static double Width(string run) => CColouredText.Strip(run).Length * 10;

	private static List<string> Lines(string text, double? most) => CUiWordWrap.Lines(text, Width, most);

	private static List<string> Colours(string text, double? most) =>
		Lines(text, most).Select(line => string.Join("|", CColouredText.Parse(line).Select(run => $"{(run.Colour == CColouredText.NoColour ? '-' : run.Colour)}:{run.Text}"))).ToList();

	[Fact]
	public void A_coloured_sentence_keeps_its_colour_on_every_line_it_is_broken_over()
	{
		Assert.Equal(new[] { "-:We |Y:must", "Y:hold the", "Y:line|!: or", "!:go home" }, Colours("We §Ymust hold the line§! or go home", 80));
	}

	[Fact]
	public void The_colour_goes_on_over_a_newline_until_the_next_escape_as_the_original_has_it()
	{
		Assert.Equal(new[] { "R:one", "R:two", "G:three" }, Colours("§Rone\ntwo\n§Gthree", null));
	}

	[Fact]
	public void Where_it_breaks_is_the_same_with_the_colours_and_without_and_a_text_with_none_gets_none()
	{
		const string Plain = "We must hold the line or go home";
		Assert.Equal(new[] { "We must", "hold the", "line or", "go home" }, Lines(Plain, 80));
		Assert.Equal(Lines(Plain, 80), Lines("We §Ymust hold the line§! or go home", 80).Select(CColouredText.Strip));
	}
}
