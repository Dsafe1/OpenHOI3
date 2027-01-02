using System.Linq;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Styles;
using Xunit;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>What the production screen asked of the interface language (<c>docs/mechanics/uilanguage.md</c>, section 24).</summary>
public class UiProductionPageTests
{
	[Theory]
	[InlineData("Camouflage : \u00a7YNo", "Camouflage", "\u00a7YNo")]
	[InlineData("Camouflage", "Camouflage", null)]
	[InlineData("A : b : c", "A", "b : c")]
	public void A_line_is_parted_at_the_first_of_its_sign(string line, string what, string? which)
	{
		var style = new CUiTextStyle { Pairs = " : " };
		Assert.Equal((what, which), style.Parted(line));
		Assert.Equal((line, null), new CUiTextStyle().Parted(line));
	}

	[Fact]
	public void A_scrollbars_mark_is_a_part_of_it_and_a_buttons_words_may_be_the_mods()
	{
		var files = new UiFiles("""
			style = { name = s }
			window = { name = "w" column = {
				scrollbar = { name = "bar" style = s mark = { style = s width = 2 } }
				button = { name = "b" style = s text = "OPENHOI_WORDS" text_pairs = " : " }
				icon = { name = "i" draw = own fit = none }
			} }
			""");
		Assert.Empty(files.Problems);
	}
}
