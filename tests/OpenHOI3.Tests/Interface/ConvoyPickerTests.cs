using System.Numerics;
using OpenHOI3.Interface.Map;

namespace OpenHOI3.Tests.Interface;

/// <summary>Which convoys a point of the map is on, against <c>docs/mechanics/ownconvoys.md</c>, section 7.</summary>
public class ConvoyPickerTests
{
	private readonly CConvoyPicker _picker = new();

	[Fact]
	public void The_disc_comes_before_a_line_and_the_nearer_line_before_the_other()
	{
		_picker.Add(1, new Vector2(100, 0), new[] { new Vector2(0, 0), new Vector2(100, 0) });
		_picker.Add(2, new Vector2(100, 3), new[] { new Vector2(0, 3), new Vector2(100, 3) });
		_picker.Add(3, new Vector2(50, 6), new Vector2[0]);
		Assert.Equal(new[] { 2, 1 }, _picker.At(new Vector2(20, 2), 5, 4, 1000));
		Assert.Equal(new[] { 3, 2, 1 }, _picker.At(new Vector2(50, 2.5f), 5, 4, 1000));
		Assert.Empty(_picker.At(new Vector2(50, 40), 5, 4, 1000));
	}

	[Fact]
	public void A_way_over_the_edge_of_the_map_is_met_on_both_sides()
	{
		_picker.Add(1, new Vector2(-50, 0), new[] { new Vector2(30, 0), new Vector2(-50, 0) });
		Assert.Equal(new[] { 1 }, _picker.At(new Vector2(980, 1), 5, 4, 1000));
		Assert.Equal(new[] { 1 }, _picker.At(new Vector2(20, 1), 5, 4, 1000));
	}
}
