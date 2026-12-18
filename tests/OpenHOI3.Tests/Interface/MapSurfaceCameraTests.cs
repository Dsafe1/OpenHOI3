using System.Numerics;
using OpenHOI3.Interface.Map;

namespace OpenHOI3.Tests.Interface;

/// <summary>The original's map camera set to the 2D view's, as <c>docs/mechanics/mapdraw.md</c>, section 3, has it.</summary>
public class MapSurfaceCameraTests
{
	/// <summary>Where a world point lands on a screen, in pixels from its top left, through a tile's matrices.</summary>
	private static Vector2 OnScreen(CMapSurfaceCamera camera, float[] world, Vector3 local, Vector2 screen)
	{
		float[] all = CD3DMatrix.Multiply(world, camera.ViewProjection);
		Vector4 clip = CD3DMatrix.Transform(new Vector4(local, 1), all);
		return new Vector2((clip.X / clip.W + 1) / 2 * screen.X, (1 - clip.Y / clip.W) / 2 * screen.Y);
	}

	[Fact]
	public void A_point_on_the_land_lands_where_the_2D_view_draws_it()
	{
		var screen = new Vector2(1920, 1080);
		const float zoom = 1.43f;
		var centre = new Vector2(2900, 559.5f);
		var camera = new CMapSurfaceCamera(centre, zoom, screen, 5616, 2160);

		// The 2D point (3000, 500), a hundred pixels east and 59.5 north of the middle: the world's (2999.5, 1659.5),
		// on the land's height 0.35, which the camera's height makes all but nothing.
		float[] world = CD3DMatrix.Translation(2999.5f - camera.X, 0, 1659.5f - camera.Z);
		Vector2 at = OnScreen(camera, world, new Vector3(0, 0, 0), screen);

		Assert.Equal(960 + 100 * zoom, at.X, 0.5f);
		Assert.Equal(540 - 59.5f * zoom, at.Y, 0.5f);
		// From that height the camera sees the screen's height in map pixels, as the 2D view does.
		Assert.Equal(1080 / zoom, 2 * camera.Height * System.MathF.Tan(CMapSurfaceCamera.FieldOfView / 2), 0.01f);
	}

	[Fact]
	public void A_tile_across_the_seam_is_moved_a_maps_width_to_the_nearer_copy()
	{
		var camera = new CMapSurfaceCamera(new Vector2(5600, 1000), 1f, new Vector2(1920, 1080), 5616, 2160);

		float[] world = camera.World(25, 1000);

		// The tile at the west edge is drawn a map's width east, beside the camera at the east edge.
		Assert.Equal(25 + 5616 - camera.X, world[12], 0.01f);
		// The view at the camera's place with the tile's own middle moved is the same product.
		float[] original = CD3DMatrix.Multiply(world, camera.View);
		float[] moved = CD3DMatrix.Multiply(camera.WorldAt(25, 1000), camera.ViewAt);
		for (int i = 0; i < 16; i++)
		{
			Assert.Equal(original[i], moved[i], 0.01f);
		}
		// And the far plane is kept past the camera where the 2D view is higher than the original's 1000.
		var high = new CMapSurfaceCamera(new Vector2(2808, 1080), 1080 / 2160f / 1.2f, new Vector2(1920, 1080), 5616, 2160);
		Assert.True(high.Height > 2000);
	}

	[Fact]
	public void The_camera_runs_on_across_the_seam_a_lap_away_and_a_tile_keeps_its_copy()
	{
		var screen = new Vector2(1920, 1080);
		var east = new CMapSurfaceCamera(new Vector2(5600, 1000), 1f, screen, 5616, 2160);

		// The 2D view folds its camera back to the west edge as it crosses the seam: the surface's goes on a lap east.
		int lap = CMapSurfaceCamera.LapAfter(east, 18, 5616);
		Assert.Equal(1, lap);
		var crossed = new CMapSurfaceCamera(new Vector2(18, 1000), 1f, screen, 5616, 2160, lap);
		Assert.Equal(18 - 0.5f + 5616, crossed.X);
		Assert.Equal(17.5f, crossed.FoldedX);

		// A tile at the west edge was drawn a map's width east, and still is; one at the east edge stays where it is.
		Assert.Equal(east.Shift(25), crossed.Shift(25));
		Assert.Equal(east.Shift(5590), crossed.Shift(5590));
		Assert.Equal(1, crossed.CopyOf(25));
		Assert.Equal(0, crossed.CopyOf(5590));
		// Half the world away from the camera (5633.5 - 2808) a tile passes from the map itself to the copy east of it.
		Assert.Equal(0, crossed.CopyOf(2830));
		Assert.Equal(1, crossed.CopyOf(2820));

		// Back across the seam the lap is given up; a move that crosses nothing keeps it; and no camera yet is the map itself.
		Assert.Equal(0, CMapSurfaceCamera.LapAfter(crossed, 5600, 5616));
		Assert.Equal(1, CMapSurfaceCamera.LapAfter(crossed, 2000, 5616));
		Assert.Equal(0, CMapSurfaceCamera.LapAfter(null, 18, 5616));
		// Westward the laps count below nought, and past the most laps the camera is set back on the map.
		Assert.Equal(-1, CMapSurfaceCamera.LapAfter(new CMapSurfaceCamera(new Vector2(18, 1000), 1f, screen, 5616, 2160), 5600, 5616));
		var far = new CMapSurfaceCamera(new Vector2(5600, 1000), 1f, screen, 5616, 2160, CMapSurfaceCamera.MostLaps);
		Assert.Equal(0, CMapSurfaceCamera.LapAfter(far, 18, 5616));
	}

	[Fact]
	public void Each_slot_draws_a_copy_about_the_camera_and_only_the_one_left_behind_changes_with_the_lap()
	{
		var screen = new Vector2(1920, 1080);
		var home = new CMapSurfaceCamera(new Vector2(2808, 1000), 1f, screen, 5616, 2160);
		var next = new CMapSurfaceCamera(new Vector2(2808, 1000), 1f, screen, 5616, 2160, 1);

		// The three slots draw the lap and one either side of it, each copy in the slot its number counted round three.
		int[] copies = { home.CopyInSlot(0), home.CopyInSlot(1), home.CopyInSlot(2) };
		Assert.Equal(new[] { 0, 1, -1 }, copies);
		for (int slot = 0; slot < CMapSurfaceCamera.CopySlots; slot++)
		{
			Assert.Equal(slot, CMapSurfaceCamera.SlotOf(home.CopyInSlot(slot)));
		}
		// A lap on, the copies 0 and 1 keep their slots and only the west one's is given the copy 2.
		Assert.Equal(new[] { 0, 1, 2 }, new[] { next.CopyInSlot(0), next.CopyInSlot(1), next.CopyInSlot(2) });
		Assert.Equal(2, CMapSurfaceCamera.SlotOf(-1));
	}
}
