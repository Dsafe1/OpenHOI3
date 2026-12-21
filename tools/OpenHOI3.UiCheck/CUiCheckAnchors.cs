using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.UiCheck;

/// <summary>
/// The rectangles a window's expressions measure from, as far as the check knows them (<c>docs/uicheck.md</c>, section 3):
/// <c>screen</c>, the canvas; <c>host</c>, where the window's <c>.gui</c> declaration puts it on the screen. The engine's
/// own - the top bar, the minimap, another window - are a running game's and are not answered: an expression that names
/// one is reported by the look, and comes to nought.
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
			default:
				rect = default;
				return false;
		}
	}
}
