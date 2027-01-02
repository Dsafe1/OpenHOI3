using Godot;

namespace OpenHOI3.Ui;

/// <summary>
/// Where the front end's scene has got to as it creeps in and out (<c>docs/mechanics/frontendlook.md</c>, section 4), told by the
/// scene each frame it is seen: what a <c>with_scene</c> group moves with (<c>docs/mechanics/uilanguage.md</c>, section 15.3).
/// Presentation only; where no scene is seen, at rest.
/// </summary>
public static class CUiFrontScene
{
	/// <summary>The name its picture's rectangle at rest is told under: <c>window:openhoi_menu_scene.left</c>.</summary>
	public const string Name = "openhoi_menu_scene";

	/// <summary>How a point of the scene at rest stands on the canvas now.</summary>
	public static Transform2D Pose { get; private set; } = Transform2D.Identity;

	private static bool _moved;

	/// <summary>The scene drawn so much larger about a point of the canvas.</summary>
	public static void Tell(Vector2 about, float scale)
	{
		var pose = new Transform2D(new Vector2(scale, 0f), new Vector2(0f, scale), about * (1f - scale));
		if (pose != Pose)
		{
			Pose = pose;
			_moved = true;
		}
	}

	/// <summary>Whether it has moved since this was last asked.</summary>
	public static bool Moved()
	{
		bool moved = _moved;
		_moved = false;
		return moved;
	}
}
