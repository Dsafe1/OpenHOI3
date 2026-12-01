using OpenHOI3.Interface.Input;

namespace OpenHOI3.Tests.Interface;

/// <summary>Where a dragged window goes, against <c>docs/mechanics/interface.md</c>, section 7.</summary>
public class WindowDragTests
{
	[Fact]
	public void A_window_goes_by_the_mouses_step()
	{
		Assert.Equal((330f, 90f), CWindowDrag.Step(320, 70, 10, 20, 500, 400, 1920, 1080));
		Assert.Equal((300f, 60f), CWindowDrag.Step(320, 70, -20, -10, 500, 400, 1920, 1080));
	}

	[Fact]
	public void It_is_held_on_the_screen_by_the_size_it_is_given()
	{
		// The brigade card's file declares 1024 by 768 around a picture far smaller. Held by what the file declares it
		// stops 1024 from the right; held by its picture - which is how the original holds it - it reaches the edge.
		Assert.Equal((896f, 70f), CWindowDrag.Step(800, 70, 600, 0, 1024, 768, 1920, 1080));
		Assert.Equal((1400f, 70f), CWindowDrag.Step(800, 70, 600, 0, 500, 400, 1920, 1080));
		Assert.Equal((1420f, 680f), CWindowDrag.Step(800, 70, 900, 900, 500, 400, 1920, 1080));
		// And at the left and the top.
		Assert.Equal((0f, 0f), CWindowDrag.Step(30, 20, -100, -100, 500, 400, 1920, 1080));
	}

	[Fact]
	public void The_point_held_slips_where_an_edge_held_the_window_back()
	{
		// The mouse goes 200 past where the window stops at the left, and comes 50 back: the window is 50 off the edge
		// at once, not still held until the mouse is back where it stopped.
		(float x, float y) = CWindowDrag.Step(100, 70, -300, 0, 500, 400, 1920, 1080);
		Assert.Equal((0f, 70f), (x, y));
		Assert.Equal((50f, 70f), CWindowDrag.Step(x, y, 50, 0, 500, 400, 1920, 1080));
	}

	[Fact]
	public void A_window_larger_than_the_screen_ends_with_its_far_edges_on_the_screens()
	{
		// The left and the top are held first and the right and the bottom after, so the second is what stands.
		Assert.Equal((-80f, -120f), CWindowDrag.Step(10, 10, 5, 5, 2000, 1200, 1920, 1080));
		Assert.Equal(-80f, CWindowDrag.Hold(-500, 2000, 1920));
		// One that just fits has nowhere to go.
		Assert.Equal(0f, CWindowDrag.Hold(40, 1920, 1920));
	}
}
