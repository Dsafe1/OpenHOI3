using System;
using Godot;

namespace OpenHOI3.Ui;

/// <summary>
/// Where declared windows are drawn once ahead of a game (<see cref="CUiUnseenAhead"/>): a viewport of its own that nothing shows,
/// with the screen's canvas and its pixels, so that a window in it is laid out and drawn as it is on the screen - its shaders, its
/// letters at their size and its pictures are then had. Nothing in it is processed, hears a key or the pointer, or makes a sound; and it
/// is drawn only when it is told to be.
/// </summary>
public partial class CUiUnseenView : SubViewport
{
	public CUiUnseenView()
	{
		Name = "Unseen";
		TransparentBg = true;
		Disable3D = true;
		HandleInputLocally = false;
		GuiDisableInput = true;
		ProcessMode = ProcessModeEnum.Disabled;
		RenderTargetUpdateMode = UpdateMode.Disabled;
		Size2DOverrideStretch = true;
	}

	/// <summary>As large as the screen, in its pixels and in the canvas's units.</summary>
	public void Cover(Window root)
	{
		Vector2 canvas = root.GetVisibleRect().Size;
		float scale = root.GetFinalTransform().Scale.X;
		Size = new Vector2I(Math.Max(2, Mathf.RoundToInt(canvas.X * scale)), Math.Max(2, Mathf.RoundToInt(canvas.Y * scale)));
		Size2DOverride = new Vector2I(Mathf.RoundToInt(canvas.X), Mathf.RoundToInt(canvas.Y));
		OversamplingOverride = scale;
	}

	/// <summary>Drawn in the frame there is, and no more.</summary>
	public void DrawNow() => RenderTargetUpdateMode = UpdateMode.Once;

	/// <summary>Whether something stands in one.</summary>
	public static bool Holds(Node node) => CUiLeanPane.Canvas(node) is CUiUnseenView;
}
