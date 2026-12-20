using OpenHOI3.Content.Messages;
using OpenHOI3.Interface.Messages;

namespace OpenHOI3.Tests.Interface;

/// <summary>The log's category filters out of the player's settings, as <c>docs/mechanics/messages.md</c>, section 5.1, has them.</summary>
public class MessageLogFilterTests
{
	[Fact]
	public void A_one_is_shown_and_a_nought_is_hidden_with_its_box_ticked()
	{
		var filter = new CMessageLogFilter(new[] { 1, 0, 1, 1, 0, 1 });

		Assert.True(filter.Shown(EMessageCategory.Combat));
		Assert.False(filter.Ticked(EMessageCategory.Combat));
		Assert.False(filter.Shown(EMessageCategory.Diplomacy));
		Assert.True(filter.Ticked(EMessageCategory.Diplomacy));
		Assert.False(filter.Shown(EMessageCategory.Events));
		Assert.True(filter.Shown(EMessageCategory.Other));
		Assert.Equal(new[] { 1, 0, 1, 1, 0, 1 }, filter.Values);
	}

	[Fact]
	public void A_box_ticked_hides_a_shown_category_and_cleared_shows_a_hidden_one()
	{
		var filter = new CMessageLogFilter(new[] { 1, 0, 1, 1, 1, 1 });

		Assert.True(filter.BoxSet(EMessageCategory.Combat, ticked: true));
		Assert.False(filter.Shown(EMessageCategory.Combat));
		Assert.True(filter.BoxSet(EMessageCategory.Diplomacy, ticked: false));
		Assert.True(filter.Shown(EMessageCategory.Diplomacy));
		Assert.Equal(new[] { 0, 1, 1, 1, 1, 1 }, filter.Values);

		// A box that says what the number says already changes nothing.
		Assert.False(filter.BoxSet(EMessageCategory.Combat, ticked: true));
		Assert.False(filter.BoxSet(EMessageCategory.Units, ticked: false));
		Assert.Equal(new[] { 0, 1, 1, 1, 1, 1 }, filter.Values);
	}

	[Fact]
	public void A_number_the_file_leaves_out_is_a_nought_and_one_past_the_sixth_is_passed_over()
	{
		var few = new CMessageLogFilter(new[] { 1, 1, 1 });
		Assert.Equal(new[] { 1, 1, 1, 0, 0, 0 }, few.Values);
		Assert.True(few.Ticked(EMessageCategory.Province));

		var many = new CMessageLogFilter(new[] { 1, 0, 1, 1, 1, 1, 0, 0 });
		Assert.Equal(new[] { 1, 0, 1, 1, 1, 1 }, many.Values);
	}

	[Fact]
	public void A_number_that_is_neither_is_hidden_with_its_box_clear_and_no_box_shows_it()
	{
		var filter = new CMessageLogFilter(new[] { 2, 1, 1, 1, 1, 1 });

		Assert.False(filter.Shown(EMessageCategory.Combat));
		Assert.False(filter.Ticked(EMessageCategory.Combat));
		Assert.False(filter.BoxSet(EMessageCategory.Combat, ticked: true));
		Assert.False(filter.BoxSet(EMessageCategory.Combat, ticked: false));
		Assert.False(filter.Shown(EMessageCategory.Combat));
		Assert.Equal(2, filter.Values[0]);
	}

	[Fact]
	public void Six_noughts_and_no_numbers_at_all_are_every_category_shown()
	{
		foreach (int[] noughts in new[] { new[] { 0, 0, 0, 0, 0, 0 }, System.Array.Empty<int>(), new[] { 0, 0 } })
		{
			var filter = new CMessageLogFilter(noughts);
			Assert.Equal(new[] { 1, 1, 1, 1, 1, 1 }, filter.Values);
			Assert.True(filter.Shown(EMessageCategory.Other));
			Assert.False(filter.Ticked(EMessageCategory.Other));
		}
		// Five noughts are the player's own five hidden.
		Assert.Equal(new[] { 0, 0, 0, 0, 0, 1 }, new CMessageLogFilter(new[] { 0, 0, 0, 0, 0, 1 }).Values);
	}
}
