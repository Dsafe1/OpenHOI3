using System;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Convoys;

namespace OpenHOI3.Screens;

/// <summary>
/// What the mod adds to a row of the convoys' list: the mark of a country's own one and the button that shows it on the
/// map. A window of the mod's made as a part of the row, and nothing where it declares none or the game has no own
/// convoys. See <c>docs/mechanics/ownconvoys.md</c>, section 7.
/// </summary>
public sealed class COwnConvoyMark
{
	private readonly CGuiWindow _window;
	private readonly CGameState _state;
	private readonly CConvoy _convoy;

	private COwnConvoyMark(CGuiWindow window, CGuiContext context, CGameState state, CConvoy convoy, Action<CConvoy> shown)
	{
		_window = window;
		_state = state;
		_convoy = convoy;
		if (window.TryFindButton("show") is { } show)
		{
			show.Pressed += () => shown(convoy);
			show.Tooltip = () => COwnConvoyText.Tip(context.Localisation.Localise, "SHOW");
		}
	}

	/// <summary>The mark of a row, or null where there is to be none.</summary>
	public static COwnConvoyMark? Add(CGuiWindow row, CGuiContext context, CGameState state, CConvoy convoy, Action<CConvoy> shown)
	{
		if (!CConvoyDrawing.IsOffered(state) || context.Types.FindWindow(COwnConvoyText.MarkName) is null
			|| CGuiWindow.CreateEntry(context, COwnConvoyText.MarkName) is not { } window)
		{
			return null;
		}
		row.AddChild(window);
		row.Publish("own_convoys", "yes");
		return new COwnConvoyMark(window, context, state, convoy, shown);
	}

	public void Update()
	{
		if (_window.TryFindIcon("own") is { } own)
		{
			own.Visible = COwnConvoys.IsOwn(_state, _convoy);
		}
	}
}
