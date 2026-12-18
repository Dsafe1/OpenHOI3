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
	public void Leant_back_the_camera_sees_further_north_and_the_ground_at_its_middle_stays_there()
	{
		var screen = new Vector2(1920, 1080);
		var centre = new Vector2(2900, 559.5f);
		var level = new CMapSurfaceCamera(centre, 1.43f, screen, 5616, 2160);
		var leant = new CMapSurfaceCamera(centre, 1.43f, screen, 5616, 2160, 0.9f);

		// Straight down, the footprint is the screen's rectangle of the 2D view.
		float half = level.Height * System.MathF.Tan(CMapSurfaceCamera.FieldOfView / 2);
		Assert.Equal(level.Z - half, level.FootZ0, 0.5f);
		Assert.Equal(level.Z + half, level.FootZ1, 0.5f);
		Assert.Equal(level.X - half * 1920 / 1080, level.FootX0, 0.5f);

		// Leant back, the view's middle is still the middle of the screen, and far more of the north is seen.
		float[] world = CD3DMatrix.Translation(0, 0, 0);
		Vector2 at = OnScreen(leant, world, Vector3.Zero, screen);
		Assert.Equal(960, at.X, 0.5f);
		Assert.Equal(540, at.Y, 0.5f);
		Assert.True(leant.FootZ1 > level.FootZ1 + 2 * half);
		Assert.True(leant.FootZ0 < leant.Z);
		Assert.Equal(0.9f, leant.Tilt);
	}

	[Fact]
	public void The_ground_under_the_screen_is_the_2D_views_from_straight_down_and_farther_north_leant()
	{
		var screen = new Vector2(1920, 1080);
		var centre = new Vector2(2000, 800);
		var flat = new CMapSurfaceCamera(centre, 4f, screen, 5616, 2160);
		Vector2 middle = flat.GroundAt(screen / 2f);
		Assert.Equal(centre.X, middle.X, 2);
		Assert.Equal(centre.Y, middle.Y, 2);
		Vector2 corner = flat.GroundAt(new Vector2(100, 50));
		Assert.Equal(centre.X + (100 - 960) / 4f, corner.X, 1);
		Assert.Equal(centre.Y + (50 - 540) / 4f, corner.Y, 1);
		var leant = new CMapSurfaceCamera(centre, 4f, screen, 5616, 2160, 0.5f);
		Vector2 leantMiddle = leant.GroundAt(screen / 2f);
		Assert.Equal(centre.X, leantMiddle.X, 1);
		Assert.Equal(centre.Y, leantMiddle.Y, 1);
		// the top of the screen sees farther north - fewer rows down - than from straight down
		Assert.True(leant.GroundAt(new Vector2(960, 50)).Y < flat.GroundAt(new Vector2(960, 50)).Y);
	}

	[Fact]
	public void A_point_leant_is_drawn_where_its_ground_shows_upright_and_scaled_by_distance()
	{
		var screen = new Vector2(1920, 1080);
		var centre = new Vector2(2000, 800);
		var flat = new CLeanView(centre, 4f, screen, 5616, 2160, 0f);
		(Vector2 at, float scale) = flat.Place(new Vector2(2010, 790))!.Value;
		Assert.Equal(2010f, at.X, 2);
		Assert.Equal(790f, at.Y, 2);
		Assert.Equal(1f, scale, 3);
		var lean = new CLeanView(centre, 4f, screen, 5616, 2160, 0.5f);
		// the ground under a point of the screen is drawn back at that point
		Vector2 ground = lean.Camera.GroundAt(new Vector2(300, 200));
		(Vector2 back, float far) = lean.Place(ground)!.Value;
		Assert.Equal(centre.X + (300 - 960) / 4f, back.X, 1);
		Assert.Equal(centre.Y + (200 - 540) / 4f, back.Y, 1);
		// farther north is farther away and drawn smaller; the middle is at the camera's height
		Assert.True(far < 1f);
		Assert.Equal(1f, lean.Place(centre)!.Value.Scale, 2);
		(Vector2 min, Vector2 max) = lean.Seen();
		Assert.True(min.Y < centre.Y - 540 / 4f && max.Y > centre.Y);
	}
}
