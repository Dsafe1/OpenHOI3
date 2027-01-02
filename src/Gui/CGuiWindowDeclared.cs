using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace OpenHOI3.Gui;

/// <summary>
/// What a window is asked by its screen and by its declaration in the interface language alike
/// (<c>docs/mechanics/uilanguage.md</c>): its way out where it stands, what its keys ask while hours run beside the frame,
/// and the elements a screen makes beside it, writes and presses by name.
/// </summary>
public partial class CGuiWindow
{
	private static bool _interfaceHeld;

	/// <summary>
	/// The interface held while hours run beside the frame, or let go (CSession): what a declared window's keys asked of the
	/// engine meanwhile (<see cref="WhenFree"/>) is done as it is let go, now that the game may be read, in its order.
	/// </summary>
	public static void HoldCalls(bool held)
	{
		_interfaceHeld = held;
		if (held)
		{
			return;
		}
		while (HeldCalls.Count > 0)
		{
			HeldCalls.Dequeue()();
		}
	}

	/// <summary>
	/// A call that would open a screen or ask a page to act - which reads the game - asked while the hours run beside the
	/// frame: kept, and done as the interface is let go.
	/// </summary>
	private static readonly Queue<Action> HeldCalls = new();

	/// <summary>What was asked during the hold forgotten: the game it was asked of is going.</summary>
	public static void ForgetHeldCalls() => HeldCalls.Clear();

	/// <summary>The call done now, or kept for the hold's end while the interface is held.</summary>
	internal void WhenFree(Action call)
	{
		if (!_interfaceHeld)
		{
			call();
			return;
		}
		HeldCalls.Enqueue(() =>
		{
			if (IsInstanceValid(this))
			{
				call();
			}
		});
	}

	/// <summary>Whether the window is going where it stands, still shown (<see cref="GoInPlace"/>).</summary>
	public bool GoingInPlace { get; private set; }

	/// <summary>How long its going takes, as <see cref="GoInPlace"/> last answered.</summary>
	private float _goingTime;

	/// <summary>Whether a mod's declaration of the window gives it a way out, a <c>leave</c> (uilanguage.md, section 14).</summary>
	public bool HasLeave => OwnSurface is { HasLeave: true };

	/// <summary>
	/// For what keeps a window up while it goes - a country screen's node: a declared window's <c>leave</c> begun
	/// (uilanguage.md, section 14), the window still shown and the mouse let through it; <see cref="EndGoingInPlace"/> hides
	/// the window once it has gone. How long it takes; nought where it does not go.
	/// </summary>
	public float GoInPlace()
	{
		if (GoingInPlace)
		{
			return _goingTime;
		}
		if (OwnSurface is null)
		{
			return 0f;
		}
		_goingTime = GoDeclared();
		GoingInPlace = _goingTime > 0f;
		if (GoingInPlace)
		{
			TellSurface();                                  // the window it stands in, which may show by it
		}
		return _goingTime;
	}

	/// <summary>
	/// The window hidden, after its going where it has a <c>leave</c> - shown still and the mouse let through it while it
	/// goes; else at once. Shown again meanwhile, it stays.
	/// </summary>
	public void HideGoing()
	{
		Surface?.HiddenByScreen(this);                      // hidden already where the look leaves it out, and to stay so
		if (!Visible || GoingInPlace)
		{
			return;
		}
		float going = GoInPlace();
		if (going <= 0f || !IsInsideTree())
		{
			Visible = false;
			return;
		}
		// Counted, so that a going called off and begun again is ended by its own timer, not the first's.
		int mine = ++_goings;
		GetTree().CreateTimer(going + 0.02f).Timeout += () =>
		{
			if (IsInstanceValid(this) && GoingInPlace && _goings == mine)
			{
				EndGoingInPlace();
			}
		};
	}

	/// <summary>How many goings <see cref="HideGoing"/> has begun: a timer ends only the last.</summary>
	private int _goings;

	/// <summary>Shown, a going under way called off first so that it is not hidden when that ends.</summary>
	public void ShowAgain()
	{
		if (GoingInPlace)
		{
			GoingInPlace = false;
			OwnSurface?.StayAgain();
			Visible = false;
		}
		Visible = true;
	}

	/// <summary>Whether it is up and not on its way out.</summary>
	public bool IsUp => Visible && !GoingInPlace;

	/// <summary>The window's going over: it is hidden, quietly - or shown again, by whoever shows it next.</summary>
	public void EndGoingInPlace()
	{
		if (!GoingInPlace)
		{
			return;
		}
		GoingInPlace = false;
		ShowQuietly(false);
		OwnSurface?.StayAgain();
	}

	/// <summary>Words written into the text box or the button of that name; nothing where the window has neither.</summary>
	public void SetText(string name, string text)
	{
		if (_textBoxes.GetValueOrDefault(name) is { } box)
		{
			box.Text = text;
		}
		else if (_buttons.GetValueOrDefault(name) is { } button)
		{
			button.SetText(text);
		}
	}

	/// <summary>The words of the text box or the button of that name, or null.</summary>
	public string? GetText(string name) =>
		_textBoxes.GetValueOrDefault(name) is { } box ? box.Text : _buttons.GetValueOrDefault(name)?.CaptionText;

	/// <summary>A country's flag given to the element of that name: a shield's key or icon draws it as its sprite does.</summary>
	public void SetFlag(string name, Sim.Countries.CCountry country)
	{
		_buttons.GetValueOrDefault(name)?.SetCountry(country);
		_icons.GetValueOrDefault(name)?.SetCountry(country);
	}

	/// <summary>
	/// A key of a native page's declared window asks its page to act: handed to the page's Lua, <c>Act(action, value,
	/// player)</c>, done where the game may be read - what it orders is the player's order (nativepages.md, section 7).
	/// </summary>
	public void PageAct(string action, string value) => PageActed?.Invoke(action, value);

	/// <summary>Raised by <see cref="PageAct"/>: the native pages hear it for the page whose window this is.</summary>
	public event Action<string, string>? PageActed;

	/// <summary>
	/// A key of a declared window asks it to shut (<c>close = yes</c>, uilanguage.md, section 13.5): as its screen shuts it, where
	/// the screen says how (<see cref="CloseAsked"/>), else it goes by itself.
	/// </summary>
	public void AskToClose()
	{
		if (CloseAsked is { } asked)
		{
			asked();
		}
		else
		{
			HideGoing();
		}
	}

	/// <summary>How the window's screen shuts it, where its files give it no key for that.</summary>
	public event Action? CloseAsked;

	/// <summary>
	/// How the window's screen puts it away, or something it has open in it, by an Escape: what its Close or its Cancel does. Answers
	/// whether there was anything to put away. Only a declared window is asked: one the original's files draw has the keys they give it.
	/// </summary>
	public Func<bool>? PutsAway { get; set; }

	/// <summary>The same for a window that goes whole.</summary>
	public void PutAwayBy(Action shut) => PutsAway = () =>
	{
		shut();
		return true;
	};

	/// <summary>Whether an Escape it does nothing with is nobody's all the same: an offer that came up under the player's hand a moment ago.</summary>
	public Func<bool>? KeepsEscape { get; set; }

	/// <summary>
	/// An Escape with nothing over the window (<see cref="CEscapeKey"/>): a panel of it that is wide goes back, or it is put away - as
	/// its screen says, else as by a press on its veil, else by the button of it that has the key.
	/// </summary>
	internal Interface.Input.EEscapeAnswer AnswerEscape(InputEventKey key)
	{
		CGuiButton? shuts = _buttons.Values.FirstOrDefault(button => button.ShutsByEscape);
		if (!IsDeclared)
		{
			return shuts is null ? Interface.Input.EEscapeAnswer.Passed : Interface.Input.EEscapeAnswer.Held;   // its button hears the key itself
		}
		if (OwnSurface?.NarrowNow() == true || PutsAway?.Invoke() == true)
		{
			return Interface.Input.EEscapeAnswer.Taken;
		}
		if (CloseAsked is { } asked)
		{
			asked();
			return Interface.Input.EEscapeAnswer.Taken;
		}
		return OwnSurface?.PressVeil() == true || shuts?.TakeKey(key) == true || KeepsEscape?.Invoke() == true ? Interface.Input.EEscapeAnswer.Taken : Interface.Input.EEscapeAnswer.Passed;
	}

	/// <summary>
	/// An element a screen makes beside the window's declared ones, put in the window at the place the files name.
	/// <para>In a window a mod declares in the interface language, a child of the declared <c>place</c> of that name
	/// (uilanguage.md, section 11.4); <paramref name="offset"/> is then how far from that place's point it stands, in the
	/// files' pixels, where the screen measures from one. A screen still puts it where the files say, for any other window.</para>
	/// <para>A window put there is told where, by the fact <c>stands_at</c>: one date is larger than two side by side.</para>
	/// </summary>
	public void AddBeside(Control element, string place, Vector2? offset = null)
	{
		(element as CGuiWindow)?.Publish("stands_at", place);
		if ((OwnSurface ?? LaidBy)?.PutAtPlace(element, this, place, offset) != true)
		{
			AddChild(element);
		}
	}
}
