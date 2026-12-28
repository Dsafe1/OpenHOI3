using System.Collections.Generic;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Construction;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Screens;

/// <summary>
/// The production screen's box for the player's note, an enhanced game's own: it shows the note of the unit line the
/// mouse was last over, that line drawn brighter. A press on a line starts typing in the box at once, since the mouse
/// would cross other lines on its way there; while the player types the box stays on its line. What is typed is sent
/// as the player stops for a moment, and when he is done. See <c>docs/mechanics/buildqueue.md</c>, section 10.
/// </summary>
public sealed class CQueueNote
{
	/// <summary>How long after the last key what was typed is sent, so that a line finished meanwhile takes little less.</summary>
	private const double SendAfter = 0.5;

	/// <summary>What the line the box is about is multiplied by.</summary>
	private static readonly Color Brighter = new(1.3f, 1.3f, 1.3f);

	private readonly CProductionNoteBox _box;
	private readonly CGuiListBox _list;
	private readonly CSimulation _simulation;
	private Vector2 _mouse;
	private CConstruction? _shown;
	private CGuiWindow? _bright;
	private CConstruction? _pressed;
	private bool _typing;
	private bool _unsent;
	private double _sinceTyped;

	/// <summary>How many commands had run when the note was last sent: until another has, the line still has the old one.</summary>
	private long? _sentAt;

	public CQueueNote(CProductionNoteBox box, CGuiListBox list, CSimulation simulation)
	{
		_box = box;
		_list = list;
		_simulation = simulation;
		box.ReadOnly = true;
		box.Typed += () =>
		{
			_unsent = true;
			_sinceTyped = 0;
		};
	}

	/// <summary>
	/// The mouse, by the event's own point, so that the developer switches reach the box too; a press of the left button on a
	/// line, off its buttons, is remembered until the next frame.
	/// </summary>
	public void Input(InputEvent input, IReadOnlyList<CBuildQueueEntry> lines)
	{
		if (input is not InputEventMouse mouse)
		{
			return;
		}
		_mouse = mouse.Position;
		if (mouse is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }
			&& _list.GetViewport().GuiGetHoveredControl() is not CGuiButton
			&& Under(lines) is { Construction.IsUnit: true } line)
		{
			_pressed = line.Construction;
		}
	}

	/// <summary>Every frame the screen is up.</summary>
	public void Update(double delta, CCountry country, IReadOnlyList<CBuildQueueEntry> lines)
	{
		// The line was finished or cancelled.
		if (_shown is not null && !country.Constructions.Contains(_shown))
		{
			_unsent = false;
			Finish(country);
			Show(null);
		}
		if (_pressed is { } pressed)
		{
			_pressed = null;
			Finish(country);
			if (country.Constructions.Contains(pressed))
			{
				Show(pressed);
				_box.TakeKeyboard();
			}
		}
		if (_box.HasKeyboard)
		{
			_typing = true;
			_sinceTyped += delta;
			if (_unsent && _sinceTyped >= SendAfter)
			{
				Send(country);
			}
		}
		else
		{
			if (_typing)
			{
				Finish(country);
			}
			if (Under(lines) is { } line)
			{
				Show(line.Construction.IsUnit ? line.Construction : null);
			}
			if (_sentAt != _simulation.Executed)
			{
				_sentAt = null;
				_box.Text = _shown?.Note ?? "";
			}
		}
		Brighten(lines);
	}

	/// <summary>The player is done typing: what was not sent yet is, and the keyboard given up.</summary>
	public void Finish(CCountry country)
	{
		if (_unsent)
		{
			Send(country);
		}
		_typing = false;
		_box.GiveUpKeyboard();
	}

	private void Send(CCountry country)
	{
		_unsent = false;
		if (_shown is { } line)
		{
			_simulation.Post(new CSetProductionNoteCommand(country.Tag, line.Id, _box.Text));
			_sentAt = _simulation.Executed;
		}
	}

	private void Show(CConstruction? line)
	{
		if (ReferenceEquals(line, _shown))
		{
			return;
		}
		_shown = line;
		_sentAt = null;
		_box.ReadOnly = line is null;
		_box.Text = line?.Note ?? "";
	}

	/// <summary>The line the box is about, drawn brighter; its row may be another after the queue was made again.</summary>
	private void Brighten(IReadOnlyList<CBuildQueueEntry> lines)
	{
		CGuiWindow? row = null;
		for (int index = 0; _shown is not null && index < lines.Count; index++)
		{
			if (ReferenceEquals(lines[index].Construction, _shown))
			{
				row = lines[index].Window;
				break;
			}
		}
		if (ReferenceEquals(row, _bright))
		{
			return;
		}
		if (_bright is not null && GodotObject.IsInstanceValid(_bright))
		{
			_bright.Modulate = Colors.White;
		}
		if (row is not null)
		{
			row.Modulate = Brighter;
		}
		_bright = row;
	}

	/// <summary>The line under the mouse, where nothing stands over the list.</summary>
	private CBuildQueueEntry? Under(IReadOnlyList<CBuildQueueEntry> lines)
	{
		if (_list.RowAt(_mouse) is not { } row)
		{
			return null;
		}
		foreach (CBuildQueueEntry line in lines)
		{
			if (ReferenceEquals(line.Window, row))
			{
				return line;
			}
		}
		return null;
	}
}
