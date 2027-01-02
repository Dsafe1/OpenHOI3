using Godot;
using OpenHOI3.Content.Ui;
using OpenHOI3.Interface.Ui.Layout;

namespace OpenHOI3.Ui;

/// <summary>
/// Holds the canvas to the least scale a mod gives it (<c>docs/mechanics/uilanguage.md</c>, section 18;
/// <see cref="CUiCanvasSize"/>): a window too small for it has a smaller canvas, not a smaller drawing of the same one. The
/// interface's own scale (<c>ui_scale</c>) is laid on that as on any other. Where no mod says anything the project's base
/// stands, and nothing here changes it.
/// </summary>
public static class CUiCanvasScale
{
	private static Window? _root;
	private static double _least;

	/// <summary>Followed from the start, before all else that asks for the canvas's size as the window's changes.</summary>
	public static void Follow(Window root)
	{
		_root = root;
		root.SizeChanged += Hold;
		Hold();
	}

	/// <summary>What a set just read says of the canvas, from whichever thread read it: taken, and the canvas held to it, on the main thread.</summary>
	public static void Take(CUiSet set)
	{
		double least = set.Canvas?.LeastScale ?? 0;
		Callable.From(() =>
		{
			_least = least;
			Hold();
		}).CallDeferred();
	}

	private static void Hold()
	{
		if (_root is null || !GodotObject.IsInstanceValid(_root))
		{
			return;
		}
		(int width, int height) = CUiCanvasSize.Base(_root.Size.X, _root.Size.Y, _least);
		var wanted = new Vector2I(width, height);
		if (_root.ContentScaleSize != wanted)
		{
			_root.ContentScaleSize = wanted;
		}
	}
}
