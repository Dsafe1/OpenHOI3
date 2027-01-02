using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim;

namespace OpenHOI3.Screens;

/// <summary>
/// The original's <c>datewidget</c>: a date with its hour and a pair of arrows each for
/// the year, the month, the day and the hour, the date held between the defines' start
/// and end. The air orders window has two, its start and its end. See
/// <c>docs/mechanics/fleetsandair.md</c>, section 4.
/// </summary>
public sealed class CDateWidget
{
	private readonly CGuiWindow _window;
	private readonly CGameState _state;
	private readonly Func<string, string> _localise;
	private readonly CGuiTextBox? _date;
	private readonly List<(CGuiButton Button, EDateStep Step)> _arrows = new();
	private readonly bool _quick;

	private CDateWidget(CGuiWindow window, CGameState state, Func<string, string> localise, long hour)
	{
		_window = window;
		_state = state;
		_localise = localise;
		_date = window.FindTextBox("date");
		_quick = state.Rules.Chooses(Sim.Rules.EChoice.QuickMissionDates);
		Hour = hour;
		Arrow("year_up", EDateStep.Year, 1);
		Arrow("year_down", EDateStep.Year, -1);
		Arrow("month_up", EDateStep.Month, 1);
		Arrow("month_down", EDateStep.Month, -1);
		Arrow("day_up", EDateStep.Day, 1);
		Arrow("day_down", EDateStep.Day, -1);
		Arrow("hour_up", EDateStep.Hour, 1);
		Arrow("hour_down", EDateStep.Hour, -1);
		Show();
	}

	/// <summary>
	/// Makes one inside a window, at the <c>positionType</c> of that name, showing an hour
	/// of the game. Null where no file declares <c>datewidget</c>.
	/// </summary>
	public static CDateWidget? Create(CGuiContext context, CGameState state, CGuiWindow owner, string place, long hour)
	{
		if (CGuiWindow.CreateEntry(context, CAirOrdersText.DateWidget) is not { } window)
		{
			return null;
		}
		// A window a mod declares takes it into its place of the name (uilanguage.md, section 11.4); any other window at the
		// place's position.
		if (owner.HasPlace(place))
		{
			owner.AddBeside(window, place);
			return new CDateWidget(window, state, context.Localisation.Localise, hour);
		}
		if (context.Types.FindPosition(place) is { } position)
		{
			window.MoveTo(new Vector2(position.Position.X, position.Position.Y));
		}
		owner.AddChild(window);
		return new CDateWidget(window, state, context.Localisation.Localise, hour);
	}

	/// <summary>The date, as an hour of the game.</summary>
	public long Hour { get; private set; }

	/// <summary>Raised when the date has moved.</summary>
	public event Action? Changed;

	/// <summary>Raised when the player has moved it, by an arrow or the wheel, after <see cref="Changed"/>.</summary>
	public event Action? Stepped;

	/// <summary>Moves the date on to an hour where it is earlier, as the window does a paradrop's start.</summary>
	public void HoldAtLeast(long hour)
	{
		if (Hour < hour)
		{
			Hour = hour;
			Show();
			Changed?.Invoke();
		}
	}

	/// <summary>Whether its arrows can be pressed. The date shows either way.</summary>
	public bool Enabled
	{
		set
		{
			foreach ((CGuiButton arrow, _) in _arrows)
			{
				arrow.Disabled = !value;
			}
		}
	}

	private void Arrow(string name, EDateStep step, int by)
	{
		if (_window.FindButton(name) is not { } arrow)
		{
			return;
		}
		arrow.Pressed += () => Move(step, by, arrow.LastPressAlt, arrow.LastPressCtrl, arrow.LastPressShift);
		_arrows.Add((arrow, step));
	}

	/// <summary>
	/// A notch of the wheel with the choice <c>quick_mission_dates</c>: anywhere from the upper arrows to the lower ones it
	/// is a press of the arrow of the nearest column. Answers whether the pointer was there.
	/// </summary>
	public bool Wheel(InputEventMouseButton wheel)
	{
		if (!_quick || _arrows.Count == 0)
		{
			return false;
		}
		Rect2 area = _arrows[0].Button.GetRect();
		foreach ((CGuiButton arrow, _) in _arrows)
		{
			area = area.Merge(arrow.GetRect());
		}
		// Where the notch was made, not where the pointer is now: one held while hours ran is given out later.
		Vector2 pointer = _window.GetGlobalTransformWithCanvas().AffineInverse() * wheel.Position;
		if (!area.HasPoint(pointer))
		{
			return false;
		}
		(CGuiButton Button, EDateStep Step) nearest = _arrows[0];
		foreach ((CGuiButton Button, EDateStep Step) arrow in _arrows)
		{
			if (Mathf.Abs(arrow.Button.GetRect().GetCenter().X - pointer.X)
				< Mathf.Abs(nearest.Button.GetRect().GetCenter().X - pointer.X))
			{
				nearest = arrow;
			}
		}
		Move(nearest.Step, wheel.ButtonIndex == MouseButton.WheelUp ? 1 : -1, wheel.AltPressed, wheel.CtrlPressed, wheel.ShiftPressed);
		return true;
	}

	/// <summary>The keys are the event's own: one held while hours ran is given out after they may have been let go.</summary>
	private void Move(EDateStep step, int by, bool alt, bool ctrl, bool shift)
	{
		int steps = _quick ? CAirOrdersText.StepsAtOnce(alt, ctrl, shift) : 1;
		Hour = CAirOrdersText.Step(_state, Hour, step, by * steps);
		Show();
		Changed?.Invoke();
		Stepped?.Invoke();
	}

	private void Show()
	{
		if (_date is not null)
		{
			_date.Text = CAirOrdersText.DateText(_localise, Hour);
		}
	}
}
