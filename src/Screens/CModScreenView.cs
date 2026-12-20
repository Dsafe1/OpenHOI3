using System;
using Godot;
using OpenHOI3.Gui;

namespace OpenHOI3.Screens;

/// <summary>
/// Ours: a screen of a mod's own among the country screens - a native page that names a <c>screen</c>
/// (<c>docs/mechanics/nativepages.md</c>, section 8). It is a country screen in all but what fills it: made, opened,
/// closed, layered under the top bar, shut by Escape, by another screen's opening and by its own close button, and gone
/// through its scene's going, by the same code as the six; what it shows is the page's, which the native pages serve
/// into its window while it is open.
/// </summary>
public partial class CModScreenView : CCountryView
{
	/// <param name="screen">The screen's name, by which a scene opens it and a page docks in it.</param>
	/// <param name="window">The page's window, which the screen shows.</param>
	public CModScreenView(string screen, string window)
	{
		ScreenName = screen;
		_window = window;
	}

	/// <summary>Godot makes a node of the class by its constructor with no arguments, which none of ours calls.</summary>
	public CModScreenView()
	{
		ScreenName = "";
		_window = "";
	}

	private readonly string _window;

	/// <summary>The screen's name, as a page's <c>screen</c> gives it.</summary>
	public string ScreenName { get; }

	protected override string WindowName => _window;

	/// <summary>None: the screen's look is its scene's.</summary>
	protected override string TopColourName => "";

	/// <summary>The screen's window, made on first asking, for the native pages to serve.</summary>
	public CGuiWindow? PageWindow
	{
		get
		{
			Make();
			return Window;
		}
	}

	/// <summary>
	/// The key that opens and shuts the screen, as F1 to F6 do the six: a page's <c>shortcut</c>, by the engine's name for a
	/// key (<c>F9</c>); none where it names none.
	/// </summary>
	public Key OpenKey { get; set; } = Key.None;

	/// <summary>Whether the key may act now: the top bar, whose tabs' keys F1 to F6 are, is up.</summary>
	public System.Func<bool>? KeyAllowed { get; set; }

	/// <summary>The key pressed: the session opens or shuts the screen as a tab does.</summary>
	public event System.Action? KeyPressed;

	public override void _UnhandledKeyInput(InputEvent @event)
	{
		if (OpenKey == Key.None || @event is not InputEventKey { Pressed: true, Echo: false } key || key.Keycode != OpenKey
			|| key.CtrlPressed || key.AltPressed || key.ShiftPressed || key.MetaPressed || KeyAllowed?.Invoke() == false)
		{
			return;
		}
		GetViewport().SetInputAsHandled();
		KeyPressed?.Invoke();
	}

	protected override void Build(CGuiWindow window)
	{
	}

	protected override void Refresh()
	{
	}
}
