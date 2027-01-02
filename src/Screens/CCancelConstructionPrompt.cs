using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Screens;

/// <summary>
/// What a build queue line's <c>cancel</c> opens, <c>DefaultConfirm</c>, another at each press
/// (<see cref="CBuildQueueCancel"/>): for one line "Cancel Construction?" and its question, for several no title and
/// "Are you sure that you want to cancel 4 constructions?". Ok posts a cancellation for each line, in the queue's order -
/// one gone by then cancels nothing - and Cancel only closes. See <c>docs/mechanics/productionscreen.md</c>, section 6.
/// </summary>
public sealed partial class CCancelConstructionPrompt : Control
{
	private CGuiContext _context = null!;
	private CSimulation _simulation = null!;
	private CCountryTag _player;
	private IReadOnlyList<int> _lines = Array.Empty<int>();

	/// <summary>Has to be called before the node enters the tree: the lines it cancels, by their ids.</summary>
	public void Setup(CGuiContext context, CSimulation simulation, CCountryTag player, IReadOnlyList<int> lines)
	{
		_context = context;
		_simulation = simulation;
		_player = player;
		_lines = lines;
	}

	public override void _Ready()
	{
		Name = "CancelConstruction";
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		if (CGuiWindow.Create(_context, CTradeCancelDialog.WindowName) is not { } window)
		{
			return;
		}
		Func<string, string> localise = _context.Localisation.Localise;
		bool several = _lines.Count > 1;
		CGameState state = _simulation.State;
		if (state.Country(_player)?.Constructions.FirstOrDefault(line => line.Id == _lines[0]) is { } first)
		{
			CConfirmDialog.Tell(window, CDialogSubject.Of(several ? "CONSTRUCTIONS" : "CONSTRUCTION", localise, state, first,
				sprite => _context.Sprites.Find(sprite) is not null));
		}
		CGuiWindow.PutUp(this, window);
		_window = window;
		// The several lines' prompt sets no title, so the file's empty one stands.
		if (!several && window.FindTextBox("Title") is { } title)
		{
			title.Text = CBuildQueueCancel.ConfirmTitle(localise);
		}
		if (window.FindTextBox("Description") is { } description)
		{
			description.Text = several ? CBuildQueueCancel.MultiPrompt(localise, _lines.Count) : CBuildQueueCancel.ConfirmDescription(localise);
		}
		// The buttons keep their file's words, Ok and Cancel.
		if (window.FindButton("AgreeButton") is { } agree)
		{
			agree.Pressed += Agree;
		}
		if (window.FindButton("DeclineButton") is { } decline)
		{
			decline.Pressed += () => CGuiWindow.FreeGoing(this, _window);
		}
	}

	/// <summary>The prompt's window, once made: what goes its way out, where a mod declares one, before this is freed.</summary>
	private CGuiWindow? _window;

	private void Agree()
	{
		foreach (int line in _lines)
		{
			_simulation.Post(new CCancelConstructionCommand(_player, line));
		}
		CGuiWindow.FreeGoing(this, _window);
	}
}
