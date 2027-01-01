using System;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Screens;

/// <summary>
/// What the mod adds to the convoy windows for a country's own convoys: in <c>convoy_details</c> the tick that makes one
/// own, the numbers it keeps and the way to the map, and in <c>convoy_settings</c> the button that draws one. Both are
/// windows of the mod's made as parts of those two; with neither declared, or in a game without the choice, the windows
/// are the original's. See <c>docs/mechanics/ownconvoys.md</c>, section 7.
/// </summary>
public sealed class COwnConvoyPart
{
	private readonly CGuiContext _context;
	private readonly CSimulation _simulation;
	private readonly CGuiWindow? _settings;
	private readonly CGuiWindow? _settingsPart;
	private readonly CGuiWindow? _part;
	private readonly CGuiButton? _own;
	private readonly CGuiWindow? _details;
	private CConvoy? _convoy;
	private readonly CConvoyStopKept _stops;

	/// <summary>A new convoy is to be drawn on the map.</summary>
	public event Action? DrawAsked;

	/// <summary>A convoy is to be shown on the map.</summary>
	public event Action<CConvoy>? MapAsked;

	public COwnConvoyPart(CGuiContext context, CSimulation simulation, CGuiWindow? settings, CGuiWindow? details)
	{
		_context = context;
		_simulation = simulation;
		_stops = new CConvoyStopKept(simulation);
		_details = details;
		_settings = settings;
		_settingsPart = Part(settings, COwnConvoyText.SettingsPartName);
		_part = Part(details, COwnConvoyText.DetailsPartName);
		Bind(_settingsPart, "draw", "DRAW", () => DrawAsked?.Invoke());
		_own = Bind(_part, "own", "OWN", () => Order(convoy => new CSetConvoyOwnCommand(convoy.Owner, convoy.Id, !COwnConvoys.IsOwn(State, convoy))));
		Bind(_part, "show", "SHOW", () =>
		{
			if (_convoy is not null)
			{
				MapAsked?.Invoke(_convoy);
			}
		});
		if (_own is not null)
		{
			_own.Tooltip = OwnTooltip;
		}
	}

	private CGameState State => _simulation.State;

	private Func<string, string> Localise => _context.Localisation.Localise;

	private CGuiWindow? Part(CGuiWindow? window, string name)
	{
		if (window is null || _context.Types.FindWindow(name) is null || CGuiWindow.Create(_context, name) is not { } part)
		{
			return null;
		}
		window.AddChild(part);
		return part;
	}

	private CGuiButton? Bind(CGuiWindow? part, string name, string words, Action pressed)
	{
		if (part?.TryFindButton(name) is not { } button)
		{
			return null;
		}
		button.Pressed += pressed;
		if (button.IsCheckbox)
		{
			if (part.TryFindElement(name + "_label") is CGuiTextBox label)
			{
				label.Text = COwnConvoyText.Say(Localise, words);
			}
		}
		else
		{
			button.SetText(COwnConvoyText.Say(Localise, words));
		}
		button.Tooltip = () => COwnConvoyText.Tip(Localise, words);
		return button;
	}

	/// <summary>The mark's tooltip, and where it cannot be set why not.</summary>
	private CTooltip OwnTooltip()
	{
		CTooltip tip = COwnConvoyText.Tip(Localise, "OWN");
		EOwnConvoyRefusal refusal = _convoy is { } convoy ? RefuseMark(convoy) : EOwnConvoyRefusal.None;
		return refusal == EOwnConvoyRefusal.None ? tip
			: tip with { Text = tip.Text + "\n§R" + COwnConvoyText.Refusal(Localise, State, refusal, _convoy!.Start, _convoy.End) + "§!" };
	}

	private EOwnConvoyRefusal RefuseMark(CConvoy convoy) =>
		COwnConvoyOrders.RefuseMark(State, convoy.Owner, convoy.Id, !COwnConvoys.IsOwn(State, convoy));

	private void Order(Func<CConvoy, CCommand> command)
	{
		if (_convoy is not null)
		{
			_simulation.Post(command(_convoy));
		}
	}

	/// <summary>Whether an element is one of the mod's own, which speaks where the original's windows are silent.</summary>
	public bool Holds(Godot.Control element) =>
		_settingsPart is not null && _settingsPart.IsAncestorOf(element) || _part is not null && _part.IsAncestorOf(element);

	/// <summary>Each frame the details are up, after the window has written its own.</summary>
	public void Update(CConvoy convoy)
	{
		_convoy = convoy;
		bool offered = CConvoyDrawing.IsOffered(State);
		if (_part is null || _details is null)
		{
			return;
		}
		_part.Visible = offered;
		// For a declaration, which makes room for what the part adds.
		_details.Publish("own_convoys", offered ? "yes" : "no");
		if (!offered)
		{
			return;
		}
		if (_own is not null)
		{
			_own.Checked = COwnConvoys.IsOwn(State, convoy);
			_own.Disabled = RefuseMark(convoy) != EOwnConvoyRefusal.None;
		}
		CConvoyStop stop = _stops.Of(convoy);
		if (_part.TryFindElement("note") is CGuiTextBox note)
		{
			note.Text = COwnConvoyText.Note(Localise, State, convoy, stop);
		}
		if (_part.TryFindIcon("note_ground") is { } under)
		{
			under.Visible = stop.Reason != EConvoyStop.None;
		}
		if (_part.TryFindElement("advice") is CGuiTextBox advice)
		{
			advice.Text = COwnConvoyText.Advice(Localise, State, convoy, stop);
		}
		if (_part.TryFindIcon("advice_ground") is { } ground)
		{
			ground.Visible = COwnConvoyText.Advice(Localise, State, convoy, stop).Length > 0;
		}
	}

	/// <summary>Each frame the settings are up: their part shown in a game that has it.</summary>
	public void UpdateSettings()
	{
		if (_settingsPart is not null)
		{
			bool offered = CConvoyDrawing.IsOffered(State);
			_settingsPart.Visible = offered;
			_settings?.Publish("own_convoys", offered ? "yes" : "no");
		}
	}
}
