using System;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Ui;

/// <summary>
/// The engine's named rectangles a declared window's expressions measure from (<c>docs/mechanics/uilanguage.md</c>,
/// section 7), in canvas units: <c>screen</c>, the canvas; <c>host</c>, where the <c>.gui</c> file and the screen put the
/// window; <c>pointer</c>; another declared window's, <c>window:name</c>, as it was last placed, or a named part of it, <c>node:window/part</c>; <c>minimap</c>, the game's
/// where it rests, and the empty rectangle at the screen's corner where there is no game. <c>topbar</c> is still the empty
/// rectangle at the screen's top: the engine's own is not yet handed in. Layout answers <c>parent</c> and <c>window</c> itself.
/// </summary>
public sealed class CUiWindowAnchors : IUiAnchors
{
	private readonly CUiSurface _surface;

	public CUiWindowAnchors(CUiSurface surface)
	{
		_surface = surface;
	}

	public string? Fact(string name) => _surface.FactOf(name);

	public bool TryGet(string rectangle, out CUiRect rect)
	{
		CUiRect screen = _surface.Screen();
		switch (rectangle)
		{
			case "screen":
				rect = screen;
				return true;
			case "host":
				rect = _surface.Host;
				return true;
			case "topbar":
				rect = new CUiRect(screen.X, screen.Y, screen.W, 0);
				return true;
			case "minimap":
				rect = _surface.Client.Minimap?.Invoke() is { } map
					? new CUiRect(map.Position.X, map.Position.Y, map.Size.X, map.Size.Y)
					: new CUiRect(screen.Right, screen.Bottom, 0, 0);
				return true;
			case "beside":
				rect = _surface.BesideWhat;
				return true;
			case "pointer":
				Godot.Vector2 at = _surface.GetGlobalMousePosition();
				rect = new CUiRect(at.X, at.Y, 0, 0);
				return true;
		}
		if (rectangle.StartsWith("node:", StringComparison.OrdinalIgnoreCase))
		{
			// A named part of another window, where it stands (section 7); of one not up yet, nowhere: the screen's corner.
			int slash = rectangle.LastIndexOf('/');
			rect = _surface.Client.PartOf(rectangle["node:".Length..slash], rectangle[(slash + 1)..]) ?? new CUiRect(screen.X, screen.Y, 0, 0);
			return true;
		}
		if (rectangle.StartsWith("window:", StringComparison.OrdinalIgnoreCase))
		{
			string name = rectangle["window:".Length..];
			foreach (CUiSurface other in _surface.Client.Surfaces)
			{
				if (other.WindowName.Equals(name, StringComparison.OrdinalIgnoreCase))
				{
					rect = other.Placed;
					return true;
				}
			}
		}
		// A window's or the front end's scene's rectangle, where it told (CGuiContext.TellDrawnAt).
		if (rectangle.StartsWith("window:", StringComparison.OrdinalIgnoreCase)
			&& _surface.Client.Context.DrawnAt.TryGetValue(rectangle["window:".Length..], out Godot.Rect2 told))
		{
			rect = new CUiRect(told.Position.X, told.Position.Y, told.Size.X, told.Size.Y);
			return true;
		}
		// The front end's scene before it has told where its picture lies: the canvas.
		if (rectangle.Equals("window:" + CUiFrontScene.Name, StringComparison.OrdinalIgnoreCase))
		{
			rect = screen;
			return true;
		}
		rect = CUiRect.Empty;
		return false;
	}
}
