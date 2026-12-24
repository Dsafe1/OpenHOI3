using System.Linq;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Tooltips;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The lines drawn between a tooltip's parts where a mod declares the box's look, against
/// <c>docs/mechanics/tooltips.md</c>, section 3.
/// </summary>
public class TooltipDividerTests
{
	private const string Mark = "\u001E";

	[Fact]
	public void The_line_between_the_halves_is_a_divider()
	{
		var tooltip = new CTooltip { Text = "Close", Delayed = "More", DelayedExtra = "Shortcut: F2" };
		string text = CTooltipDivider.Marked(CTooltipText.Compose(tooltip, still: true));
		Assert.Equal("Close\n" + Mark + "\nMore\n" + Mark + "\nShortcut: F2", text);
		Assert.Equal(new[] { false, true, false, true, false }, text.Split('\n').Select(CTooltipDivider.Is));
	}

	[Fact]
	public void A_text_without_one_comes_back_as_it_is()
	{
		const string text = "-5% -- a dash - or -----\n§R-0.50§W";
		Assert.Same(text, CTooltipDivider.Marked(text));
	}

	[Fact]
	public void A_localisations_own_dashes_are_one_too_whatever_their_length_and_colour()
	{
		// The colour set on the line runs on over it, as it does over the dashes.
		Assert.Equal("a\n" + Mark + "§G\nb", CTooltipDivider.Marked("a\n§G--------------------------\nb"));
		Assert.Equal("a\n" + Mark + "\nb", CTooltipDivider.Marked("a\n ------ \nb"));
		// Words with dashes are words.
		Assert.Equal("a\n-------- b\nc", CTooltipDivider.Marked("a\n-------- b\nc"));
	}

	[Fact]
	public void None_stands_before_the_first_words_or_after_the_last_and_two_together_are_one()
	{
		Assert.Equal("More", CTooltipDivider.Marked("--------------\nMore"));
		Assert.Equal("More", CTooltipDivider.Marked("More\n--------------"));
		Assert.Equal("a\n" + Mark + "\nb", CTooltipDivider.Marked("a\n--------------\n--------------\nb"));
		Assert.Equal("a\n" + Mark + "\nb", CTooltipDivider.Marked("a\n--------------\n\n--------------\nb"));
		Assert.Equal("a\n\n" + Mark + "\n\nb", CTooltipDivider.Marked("a\n\n--------------\n\nb"));
	}

	[Fact]
	public void A_divider_is_not_broken_and_keeps_its_line_as_the_box_lays_it_out()
	{
		string marked = CTooltipDivider.Marked("§Yone two\n--------------\nthree");
		var lines = CColouredText.CarryColour(CTextLayoutLineBreak.Break(marked, 40f, run => run.Length * 10f));
		Assert.Equal(1, lines.Count(CTooltipDivider.Is));
		Assert.Equal("§Ythree", string.Concat(lines.SkipWhile(line => !CTooltipDivider.Is(line)).Skip(1).Select((line, i) => i == 0 ? line : line[2..])));
	}
}
