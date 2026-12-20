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

	protected override void Build(CGuiWindow window)
	{
	}

	protected override void Refresh()
	{
	}
}
