using System.Collections.Generic;
using OpenHOI3.Interface.Screens;

namespace OpenHOI3.Tests.Interface;

/// <summary>The settings' <c>outliner</c> list kept in step, as <c>docs/mechanics/outliner.md</c>, section 3, has it.</summary>
public class OutlinerSettingsTests
{
	[Fact]
	public void A_number_turned_on_goes_on_the_end_and_one_turned_off_comes_out()
	{
		IReadOnlyList<int> list = new[] { 10, 4, 5, 6 };

		list = COutlinerSettings.With(list, 2, on: true);
		Assert.Equal(new[] { 10, 4, 5, 6, 2 }, list);
		list = COutlinerSettings.With(list, COutlinerSettings.Open, on: false);
		Assert.Equal(new[] { 4, 5, 6, 2 }, list);
		// Opened again, ten goes on the end: the file's order is the order things were turned on in.
		list = COutlinerSettings.With(list, COutlinerSettings.Open, on: true);
		Assert.Equal(new[] { 4, 5, 6, 2, 10 }, list);
	}

	[Fact]
	public void A_number_already_standing_so_leaves_the_same_list()
	{
		IReadOnlyList<int> list = new[] { 10, 4 };

		Assert.Same(list, COutlinerSettings.With(list, 4, on: true));
		Assert.Same(list, COutlinerSettings.With(list, 7, on: false));
	}
}
