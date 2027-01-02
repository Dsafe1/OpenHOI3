using System;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.UiCheck;

/// <summary>
/// The rectangles a window's expressions measure from, as far as the check knows them (<c>docs/uicheck.md</c>, section 3):
/// <c>screen</c>, the canvas; <c>host</c>, where the window's <c>.gui</c> declaration puts it on the screen. The engine's
/// own are a running game's, and stood in for so that what is measured from them is laid out on the screen: another
/// window's, <c>window:name</c>, is taken to stand at the screen's left, 440 wide, as a unit's panel does; a named part of
/// one, <c>node:name/part</c>, where that window's own declaration puts it under the same look; what a window is brought up
/// <c>beside</c>, a key in that panel; the minimap and the top bar the empty rectangles they are with no game.
/// </summary>
internal sealed class CUiCheckAnchors : IUiAnchors
{
	private readonly Func<string, string, CUiRect?> _partOf;

	/// <param name="partOf">Where a named part of another declared window stands; null where there is none.</param>
	public CUiCheckAnchors(CUiRect screen, CUiRect host, Func<string, string, CUiRect?> partOf)
	{
		_partOf = partOf;
		Screen = screen;
		Host = host;
	}

	public CUiRect Screen { get; }

	public CUiRect Host { get; }

	public bool TryGet(string rectangle, out CUiRect rect)
	{
		switch (rectangle)
		{
			case "screen":
				rect = Screen;
				return true;
			case "host":
				rect = Host;
				return true;
			case "window:openhoi_menu_scene":
				rect = Screen;                              // the front end's scene covers it
				return true;
			case "topbar":
				rect = new CUiRect(Screen.X, Screen.Y, Screen.W, 0);
				return true;
			case "minimap":
				rect = new CUiRect(Screen.Right, Screen.Bottom, 0, 0);
				return true;
			case "beside":
				rect = new CUiRect(400, Screen.CentreY, 40, 28);
				return true;
			case "pointer":
				rect = new CUiRect(Screen.CentreX, Screen.CentreY, 0, 0);
				return true;
			case var part when part.StartsWith("node:", StringComparison.OrdinalIgnoreCase) && part.LastIndexOf('/') is > 5 and var slash:
				rect = _partOf(part["node:".Length..slash], part[(slash + 1)..]) ?? new CUiRect(Screen.X, Screen.Y, 0, 0);
				return true;
			case var other when other.StartsWith("window:", StringComparison.OrdinalIgnoreCase):
				rect = new CUiRect(0, 0, 440, Screen.H);
				return true;
			default:
				rect = default;
				return false;
		}
	}
}
