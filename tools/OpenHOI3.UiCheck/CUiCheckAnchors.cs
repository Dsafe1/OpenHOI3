using System;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.UiCheck;

/// <summary>
/// The rectangles a window's expressions measure from, as far as the check knows them (<c>docs/uicheck.md</c>, section 3):
/// <c>screen</c>, the canvas; <c>host</c>, where the window's <c>.gui</c> declaration puts it on the screen. The engine's
/// own - the top bar, the minimap, another window - are a running game's and are not answered: an expression that names
/// one is reported by the look, and comes to nought - but another window's, <c>window:name</c>, which is taken to stand
/// at the screen's left, 440 wide, as a unit's panel does: what stands beside it is then laid out on the screen.
/// </summary>
internal sealed class CUiCheckAnchors : IUiAnchors
{
	public CUiCheckAnchors(CUiRect screen, CUiRect host)
	{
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
			case var other when other.StartsWith("window:", StringComparison.OrdinalIgnoreCase):
				rect = new CUiRect(0, 0, 440, Screen.H);
				return true;
			default:
				rect = default;
				return false;
		}
	}
}
