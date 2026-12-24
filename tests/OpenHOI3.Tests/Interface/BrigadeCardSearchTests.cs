using OpenHOI3.Interface.Screens;
using Xunit;

namespace OpenHOI3.Tests.Interface;

/// <summary>The search over a card's figures, against <c>docs/mechanics/brigadecard.md</c>, <em>Ours: a declared card</em>.</summary>
public class BrigadeCardSearchTests
{
	[Theory]
	[InlineData("", "Statistics", "", true)]
	[InlineData("supply", "Supply Consumption", "0.24", true)]
	[InlineData("CONS sup", "Supply Consumption", "0.24", true)]
	[InlineData("supply armour", "Supply Consumption", "0.24", false)]
	[InlineData("stat", "Statistics", "", false)]
	public void A_figure_is_found_by_every_word_of_its_name_and_a_heading_never(string sought, string label, string value, bool found)
	{
		Assert.Equal(found, CBrigadeCardText.Found((label, value), sought));
	}
}
