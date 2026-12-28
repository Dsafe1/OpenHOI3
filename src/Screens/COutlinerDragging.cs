using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Screens;

/// <summary>
/// A row of the outliner's fleets, air units or groups dragged to another place in its list, or with a selected unit all the
/// selected ones of its section: the rows themselves dimmed, a
/// line where it would land or the group it would go into brightened, and its name beside the mouse. Held near either
/// end of a list longer than its box, the list scrolls. See <c>docs/mechanics/outliner.md</c>, section 10.
/// </summary>
public partial class COutlinerDragging : Control
{
	/// <summary>How far the mouse goes before a press is a drag: a hand that shakes a little still clicks.</summary>
	private const float Threshold = 4f;

	/// <summary>How far above and below the box the mouse may be to scroll it, and how long a line takes.</summary>
	private const float ScrollReach = 24f;
	private const double ScrollEvery = 0.12;

	private static readonly Color Dimmed = new(1f, 1f, 1f, 0.45f);
	private static readonly Color Marked = new(1.7f, 1.7f, 1.4f);

	private CSimulation _simulation = null!;
	private CCountry _player = null!;
	private CGuiListBox _list = null!;
	private CGuiWindow? _line;
	private CGuiWindow? _label;
	private IReadOnlyList<COutlinerRow> _rows = Array.Empty<COutlinerRow>();
	private COutlinerRow? _held;

	/// <summary>The units dragged; none for a group.</summary>
	private IReadOnlyList<CUnit> _units = Array.Empty<CUnit>();
	private Vector2 _from;
	private Vector2 _mouse;
	private double _sinceScrolled;

	/// <summary>Whether a row is being dragged: its button is down and the mouse has moved.</summary>
	public bool IsDragging { get; private set; }

	/// <summary>Whether the button that just came up ended a drag: the row it went down on was not pressed.</summary>
	public bool JustEnded { get; private set; }

	/// <summary>Whether the order of battle browser is up: it shows a dragged unit itself.</summary>
	public Func<bool>? BrowserOpen { get; set; }

	/// <summary>Whether a point is over that browser, which takes the drop there.</summary>
	public Func<Vector2, bool>? OverBrowser { get; set; }

	public void Setup(CGuiContext context, CSimulation simulation, CCountry player, CGuiListBox list)
	{
		_simulation = simulation;
		_player = player;
		_list = list;
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		_line = Make(context, COutlinerGroupText.LineWindow);
		_label = Make(context, COutlinerGroupText.DragWindow);
	}

	private CGuiWindow? Make(CGuiContext context, string name)
	{
		if (context.Types.FindWindow(name) is null || CGuiWindow.CreateEntry(context, name) is not { } window)
		{
			return null;
		}
		AddChild(window);
		window.PassMouse();
		window.Visible = false;
		return window;
	}

	/// <summary>A row's button went down.</summary>
	/// <param name="units">The units a drag of it takes along, its own among them; none for a group's row.</param>
	public void Begin(COutlinerRow row, IReadOnlyList<CUnit> units)
	{
		_held = row;
		_units = units;
		IsDragging = false;
		_from = _mouse;
	}

	public void Cancel()
	{
		_held = null;
		IsDragging = false;
		foreach (Control entry in _list.Entries)
		{
			entry.Modulate = Colors.White;
		}
		Hide(_line);
		Hide(_label);
	}

	private static void Hide(CGuiWindow? window)
	{
		if (window is not null)
		{
			window.Visible = false;
		}
	}

	public override void _Input(InputEvent input)
	{
		// The event's own point and not the system pointer's, so that the developer switches drag too.
		if (input is InputEventMouse moved)
		{
			_mouse = moved.Position;
		}
		if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left } button)
		{
			JustEnded = false;
			if (!button.Pressed && _held is not null)
			{
				End();
			}
		}
		else if (IsDragging && input is InputEventKey { Pressed: true, Keycode: Key.Escape })
		{
			Cancel();
			JustEnded = true;
			GetViewport().SetInputAsHandled();
		}
		if (_held is not null && !IsDragging && _mouse.DistanceTo(_from) > Threshold)
		{
			IsDragging = true;
		}
	}

	/// <summary>The button came up: over the row it went down on that is a press, and anywhere else a drop.</summary>
	private void End()
	{
		if (IsDragging && Under() is var (row, part) && !(row < _rows.Count && Same(_rows[row], _held!)))
		{
			JustEnded = true;
			if (Target(row, part) is { } target)
			{
				Post(target.Place);
			}
		}
		else if (IsDragging && Under() is null)
		{
			JustEnded = true;
		}
		Cancel();
	}

	private void Post(COutlinerPlace place)
	{
		COutlinerRow held = _held!;
		if (COutlinerGroupText.KindOf(held.Section) is { } kind)
		{
			_simulation.Post(held.IsGroup
				? new CArrangeOutlinerCommand(_player.Tag, kind, EOutlinerChange.MoveGroup, held.GroupId, place: place)
				: new CArrangeOutlinerCommand(_player.Tag, kind, EOutlinerChange.MoveUnit, place: place, units: _units.Select(unit => unit.Id)));
		}
	}

	private static bool Same(COutlinerRow row, COutlinerRow other)
	{
		return row.Section == other.Section && row.IsTitle == other.IsTitle && row.Depth == other.Depth
			&& ReferenceEquals(row.Unit, other.Unit) && (row.Unit is not null || row.GroupId == other.GroupId);
	}

	/// <summary>Whether a row is one of the units that go along.</summary>
	private bool IsTaken(COutlinerRow row)
	{
		return row.Unit is { } unit && row.Depth == 0 && row.Section == _held!.Section && _units.Contains(unit);
	}

	private float RowHeight => _list.Entries.Count > 0 ? _list.Entries[0].Size.Y : 0f;

	/// <summary>
	/// The row under the mouse and how far down it, or the one past the last a little under the whole list; none beside the
	/// list and over the browser.
	/// </summary>
	private (int Row, float Part)? Under()
	{
		if (OverBrowser?.Invoke(_mouse) == true || _list.Entries.Count != _rows.Count || RowHeight <= 0f)
		{
			return null;
		}
		Rect2 box = _list.GetGlobalRect();
		Vector2 at = _mouse - box.Position;
		if (at.X < 0f || at.X >= box.Size.X || at.Y < 0f)
		{
			return null;
		}
		float rows = at.Y / RowHeight;
		int shown = Math.Min(_list.Rows, _rows.Count - _list.First);
		int row = _list.First + (int)rows;
		if ((int)rows < shown)
		{
			return (row, rows - (int)rows);
		}
		bool isEnd = _list.First + shown >= _rows.Count && at.Y < shown * RowHeight + ScrollReach;
		return isEnd ? (_rows.Count, 0f) : null;
	}

	private COutlinerDropTarget? Target(int row, float part) => COutlinerDrop.Find(_rows, _held!, row, part);

	/// <summary>Each frame, with the rows the list shows.</summary>
	public void Update(double delta, IReadOnlyList<COutlinerRow> rows)
	{
		_rows = rows;
		if (!IsDragging)
		{
			return;
		}
		int held = -1;
		for (int index = 0; index < rows.Count; index++)
		{
			if (Same(rows[index], _held!))
			{
				held = index;
			}
		}
		if (held < 0 || _list.Entries.Count != rows.Count)
		{
			Cancel();
			return;
		}
		Scroll(delta);
		COutlinerDropTarget? target = Under() is var (row, part) ? Target(row, part) : null;
		for (int index = 0; index < rows.Count; index++)
		{
			_list.Entries[index].Modulate = index == held || IsTaken(rows[index]) ? Dimmed
				: target is { IsOnGroup: true } && target.Value.Row == index ? Marked : Colors.White;
		}
		ShowLine(target);
		if (_label is not null)
		{
			_label.Visible = _held!.IsGroup || BrowserOpen?.Invoke() != true;
			if (_label.FindTextBox(COutlinerGroupText.DragName) is { } name)
			{
				name.Text = (_units.Count > 1 ? "(" + _units.Count + ") " : "") + (_held.Unit?.Name ?? _held.GroupName);
			}
			// Beside the list and not over it, so that its rows stay in sight, or by the mouse where that is further left.
			float right = Mathf.Min(_mouse.X - 8f, _list.GetGlobalRect().Position.X - 4f);
			_label.Position = new Vector2(right - _label.Size.X, _mouse.Y - _label.Size.Y / 2f);
		}
	}

	private void ShowLine(COutlinerDropTarget? target)
	{
		if (_line is null)
		{
			return;
		}
		int shown = (target?.Row ?? -1) - _list.First;
		_line.Visible = target is { IsOnGroup: false } && shown >= 0 && shown <= _list.Rows;
		if (_line.Visible)
		{
			_line.Position = _list.GetGlobalRect().Position
				+ new Vector2(target!.Value.IsInside ? COutliner.Indent : 0f, shown * RowHeight - _line.Size.Y / 2f);
		}
	}

	private void Scroll(double delta)
	{
		Rect2 box = _list.GetGlobalRect();
		int by = 0;
		if (_mouse.X >= box.Position.X && _mouse.X < box.End.X)
		{
			if (_mouse.Y < box.Position.Y + RowHeight && _mouse.Y > box.Position.Y - ScrollReach)
			{
				by = -1;
			}
			else if (_mouse.Y > box.End.Y - RowHeight && _mouse.Y < box.End.Y + ScrollReach)
			{
				by = 1;
			}
		}
		_sinceScrolled += delta;
		if (by == 0 || _sinceScrolled < ScrollEvery)
		{
			return;
		}
		_sinceScrolled = 0;
		_list.ScrollTo(_list.First + by);
	}
}
