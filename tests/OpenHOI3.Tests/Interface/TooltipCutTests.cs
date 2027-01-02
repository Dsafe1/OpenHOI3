using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Interface.Ui.Layout;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The whole of words drawn cut in the tooltip of what is under the mouse, against <c>docs/mechanics/tooltips.md</c>,
/// section 5.
/// </summary>
public class TooltipCutTests
{
	[Fact]
	public void Where_nothing_else_is_said_the_words_stand_by_themselves()
	{
		Assert.Equal("Consumer goods", CTooltipCut.Over(CTooltip.Empty, "Consumer goods").Text);
		Assert.Equal("§GFull§W text\nof it", CTooltipCut.Over(CTooltip.Empty, "§GFull§W text\nof it \n").Text);
	}

	[Fact]
	public void Over_what_is_said_a_line_of_them_is_a_heading()
	{
		var tooltip = new CTooltip { Text = "What the people want.", Delayed = "More", X = 4, Y = 7, Below = false };
		CTooltip over = CTooltipCut.Over(tooltip, "§RConsumer goods");
		Assert.Equal("§YConsumer goods§W\nWhat the people want.", over.Text);
		Assert.Equal(tooltip with { Text = over.Text }, over);
	}

	[Fact]
	public void Several_lines_of_them_stand_over_a_divider()
	{
		CTooltip over = CTooltipCut.Over(new CTooltip { Text = "Said" }, "One\ntwo");
		Assert.Equal("One\ntwo§W\n" + CTooltipText.Rule + "\nSaid", over.Text);
	}

	[Theory]
	[InlineData("The §YConsumer Goods§W of the country")]
	[InlineData("CONSUMER\n  GOODS: 12")]
	public void What_says_them_already_is_left_as_it_is(string said)
	{
		var tooltip = new CTooltip { Text = said };
		Assert.Same(tooltip, CTooltipCut.Over(tooltip, "Consumer goods"));
		var later = new CTooltip { Text = "A slider", Delayed = said };
		Assert.Same(later, CTooltipCut.Over(later, "Consumer goods"));
	}

	[Fact]
	public void Words_of_nothing_say_nothing()
	{
		Assert.Same(CTooltip.Empty, CTooltipCut.Over(CTooltip.Empty, " §W\n"));
	}

	[Fact]
	public void A_buttons_shortcut_stays_under_them()
	{
		CTooltip over = CTooltipCut.Over(new CTooltip { DelayedExtra = "Shortcut: F2" }, "Consumer goods");
		Assert.Equal("Consumer goods\n" + CTooltipText.Rule + "\nShortcut: F2", CTooltipText.Compose(over, still: true));
	}

	[Fact]
	public void A_declared_windows_words_are_for_where_nothing_is_said()
	{
		Assert.Equal("Africa", CTooltipText.WithDeclared(CTooltip.Empty, "Africa", "").Text);
		var said = new CTooltip { Text = "Said" };
		Assert.Same(said, CTooltipText.WithDeclared(said, "Africa", ""));
		var later = new CTooltip { Delayed = "Said later" };
		Assert.Same(later, CTooltipText.WithDeclared(later, "Africa", ""));
	}

	[Fact]
	public void Why_something_is_off_stands_under_whatever_is_said_of_it_once()
	{
		Assert.Equal("Free a country\n§RNone is occupied§W",
			CTooltipText.WithDeclared(new CTooltip { Text = "Free a country" }, "", "§RNone is occupied§W").Text);
		Assert.Equal("Free a country\nNone is occupied", CTooltipText.WithDeclared(CTooltip.Empty, "Free a country", "None is occupied").Text);
		Assert.Equal("None is occupied", CTooltipText.WithDeclared(CTooltip.Empty, "", "None is occupied").Text);
		var said = new CTooltip { Text = "Free a country", Delayed = "§RNone is\noccupied" };
		Assert.Same(said, CTooltipText.WithDeclared(said, "", "None is occupied"));
	}

	[Fact]
	public void A_text_is_not_cut_between_a_colour_escape_and_its_letter()
	{
		const string text = "Benito §RMussolini§W";
		Assert.Equal(7, CUiTextPictures.Cut(text, 8));
		Assert.Equal(9, CUiTextPictures.Cut(text, 9));
		Assert.Equal(text.Length, CUiTextPictures.Cut(text, text.Length));
	}
}
