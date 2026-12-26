using System;
using Godot;
using OpenHOI3.Content.Messages;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Messages;
using OpenHOI3.Sim;

namespace OpenHOI3.Screens;

/// <summary>
/// The popups of messages, none queued: each stands at its window's place, 10 further right and down
/// for each before it and 40 down, the count going back to nought after ten, <b>each new one under those that
/// stand</b> - and a place whose window
/// would cross the screen's right or bottom edge is moved to the screen's size less 10, as the
/// original's is - which leaves it off the screen with its buttons still hearing Enter and Escape; an enhanced game's
/// fix keeps it on (<see cref="CPopupPlacement"/>). See <c>docs/mechanics/messages.md</c>, section 4.
/// </summary>
public sealed partial class CMessagePopups : Control
{
	private CGuiContext _context = null!;
	private CSimulation _simulation = null!;
	private int _count;

	/// <summary>
	/// Whether a popup is kept on the screen, an enhanced game's fix <c>popups_on_screen</c>: moved back by what it
	/// crosses the edge by, and its text cut to the lines the screen has room for.
	/// </summary>
	public Func<bool>? KeepOnScreen { get; set; }

	/// <summary>
	/// Where a popup comes up across the screen, an enhanced game's option: at the left, in the middle, or where its file
	/// puts it - the cascade then counting from there (<see cref="CPopupPlacement.WindowX"/>).
	/// </summary>
	public Func<OpenHOI3.Content.Settings.EEventWindowPlace>? Place { get; set; }

	/// <summary>Has to be called before the node enters the tree.</summary>
	public void Setup(CGuiContext context, CSimulation simulation)
	{
		_context = context;
		_simulation = simulation;
	}

	public override void _Ready()
	{
		Name = "MessagePopups";
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
	}

	/// <summary>Goes where a message's Goto goes, answering whether its popup stays.</summary>
	public Func<CMessage, bool>? Goto { get; set; }

	/// <summary>The settings window of a message's type, by the mouse and over everything (<c>messages.md</c>, section 4.2).</summary>
	public void OpenSettings(CMessageType type)
	{
		var window = new CMessageSettingWindow();
		window.Setup(_context, type);
		GetParent().AddChild(window);
	}

	public void Open(CMessage message)
	{
		var popup = new CMessagePopup();
		bool keepOnScreen = KeepOnScreen?.Invoke() == true;
		popup.Setup(_context, _simulation, message, keepOnScreen);
		popup.Goto = Goto;
		popup.SettingsAsked += OpenSettings;
		AddChild(popup);
		// Under the popups that stand: the original sends each new popup's window behind every other window.
		MoveChild(popup, 0);
		if (popup.Window is not { } window || window.IsDeclared)
		{
			// A declared popup stands where its declaration and its deck say, which is told of the player's option as an event's window is.
			popup.Window?.Publish("at_left", Place?.Invoke() == OpenHOI3.Content.Settings.EEventWindowPlace.Left ? "1" : "0");
			return;
		}
		_count = (_count + 1) % CPopupPlacement.Places;
		Vector2 screen = GetViewportRect().Size;
		float fileX = CPopupPlacement.WindowX(Place?.Invoke() ?? OpenHOI3.Content.Settings.EEventWindowPlace.AsFiled,
			window.Position.X, window.Size.X, screen.X);
		(float x, float y) = CPopupPlacement.Place(fileX, window.Position.Y, window.Size.X, window.Size.Y,
			screen.X, screen.Y, _count, keepOnScreen);
		window.Position = new Vector2(x, y);
		if (window.HasMotion)
		{
			window.Visible = true;
		}
	}
}
