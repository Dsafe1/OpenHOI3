using System;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Settings;

namespace OpenHOI3.Screens;

/// <summary>
/// What the screens the top bar opens have in common, as in the original, where six of
/// them share a base: a main window, a second window behind it for the colour along
/// the top, a picture that follows the country, a button that closes it and a line
/// saying who runs it. See <c>docs/mechanics/countryviews.md</c>.
/// </summary>
public abstract partial class CCountryView : Control
{
	private const string SkinFolder = "gfx/interface/skins/country_bg_";
	private const string SkinIcon = "bg_countryskin";

	private CGuiWindow? _topColour;
	private bool _skinned;

	protected CGuiContext Context { get; private set; } = null!;
	protected CSimulation Simulation { get; private set; } = null!;

	/// <summary>The main window, or null when no file declares it.</summary>
	protected CGuiWindow? Window { get; private set; }

	/// <summary>A control of the screen's scene by its name, for a docked page's window; null with no scene or none so named.</summary>
	public Control? SceneControl(string name) => Window?.FindSceneControl(name);

	/// <summary>The country the screen is about.</summary>
	public CCountry Player { get; set; } = null!;

	/// <summary>
	/// The country whose picture stands behind the screen, given once: the one played unless set after
	/// <see cref="Setup"/>. The session sets the country the game was entered with, which a <c>tag</c> does not change
	/// (<c>countryviews.md</c>, section 2); null leaves the sprite's own.
	/// </summary>
	public CCountryTag? SkinCountry { get; set; }

	/// <summary>The names of the two windows: the main one, and the one behind it.</summary>
	protected abstract string WindowName { get; }
	protected abstract string TopColourName { get; }

	/// <summary>Raised when the screen goes up or comes down.</summary>
	public event Action? Toggled;

	/// <summary>Raised by the close button, for the game screen's toggle; with nobody listening the screen closes itself.</summary>
	public event Action? CloseRequested;

	/// <summary>Has to be called before the node enters the tree.</summary>
	public void Setup(CGuiContext context, CSimulation simulation, CCountry player)
	{
		Context = context;
		Simulation = simulation;
		Player = player;
		SkinCountry = player.Tag;
	}

	public override void _Ready()
	{
		Name = WindowName;
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		Visible = false;
	}

	/// <summary>Whether the windows are made: on the first opening, or the first thing asked of them.</summary>
	private bool _made;

	/// <summary>
	/// The screen's windows made and its elements found, once, as it is first opened - not as the game is entered, where the
	/// eight screens the top bar opens took a quarter of a second of the main thread, the window not answering
	/// (<c>docs/mechanics/loadingscreen.md</c>, section 4). *Ours*: when the original makes its screens was not read.
	/// </summary>
	protected void Make()
	{
		if (_made)
		{
			return;
		}
		_made = true;
		// A mod's own screen has none (CModScreenView).
		_topColour = TopColourName.Length > 0 ? CGuiWindow.Create(Context, TopColourName) : null;
		if (_topColour is not null)
		{
			// The window at its declared size and place: its one picture, a tileSpriteType, is a quad of the size its sprite
			// declares, the strip repeated across it (CTileSprite) - the base game's under the top bar, BlackICE's standing up
			// from the window's declared foot (docs/mechanics/countryviews.md, section 6).
			AddChild(_topColour);
		}
		Window = CGuiWindow.Create(Context, WindowName);
		if (Window is null)
		{
			return;
		}
		AddChild(Window);

		if (Window.TryFindButton("close_button") is { } close)
		{
			close.Pressed += () =>
			{
				if (CloseRequested is { } requested)
				{
					requested();
				}
				else
				{
					Close();
				}
			};
		}
		_automationLine = Window.FindTextBox("automation_setting");
		_arrowLeft = Window.TryFindButton("mode_arrow_left");
		_arrowRight = Window.TryFindButton("mode_arrow_right");
		_close = Window.TryFindButton("close_button");
		if (AutomationArea is { } area)
		{
			if (_arrowLeft is not null)
			{
				_arrowLeft.Pressed += () => StepAutomation(area, left: true);
			}
			if (_arrowRight is not null)
			{
				_arrowRight.Pressed += () => StepAutomation(area, left: false);
			}
		}
		Build(Window);
	}

	private CGuiTextBox? _automationLine;
	private CGuiButton? _arrowLeft;
	private CGuiButton? _arrowRight;
	private CGuiButton? _close;

	/// <summary>
	/// The area of the player's the screen's arrows hand to the AI or take back: diplomacy, production, technology,
	/// politics or intelligence; null for a screen with none.
	/// </summary>
	protected virtual EAutomation? AutomationArea => null;

	/// <summary>
	/// The country the screen is about, where it is about one - the diplomacy's and the intelligence's chosen country - for
	/// a scene docked in it (<c>docs/mechanics/nativepages.md</c>, section 7); null for a screen about none.
	/// </summary>
	public virtual CCountry? ChosenCountry => null;

	/// <summary>An arrow pressed: the area's next value, the left one up and the right one down, wrapping (frontend.md, 4.4).</summary>
	private void StepAutomation(EAutomation area, bool left)
	{
		CPlayerAutomation automation = Simulation.State.Automation;
		int count = CAutomationText.Values(area).Length;
		int value = CAutomationText.Step(Interface.Screens.CLobbyOptionsText.Value(automation, area), left, count);
		Simulation.Post(new CSetAutomationCommand(area, value));
	}

	/// <summary>
	/// The automation line, every frame: the area's setting written, the screen greyed as it says (<see
	/// cref="ApplyAutomation"/>), and the arrows and the close button enabled whatever it says - the original's UpdateAutomationLine.
	/// </summary>
	private void UpdateAutomationLine()
	{
		if (AutomationArea is not { } area || _automationLine is null)
		{
			return;
		}
		CPlayerAutomation automation = Simulation.State.Automation;
		_automationLine.Text = CAutomationText.Setting(Context.Localisation.Localise, automation, area);
		ApplyAutomation(automation);
		foreach (CGuiButton? button in new[] { _arrowLeft, _arrowRight, _close })
		{
			if (button is not null)
			{
				button.Greying = EGreying.Enabled;
			}
		}
	}

	/// <summary>
	/// What the AI running the screen's area takes from the player: the whole window, as the original's base does - greyed here where the original's only stops taking the mouse (compatibility.md, entry 19); each screen whose
	/// original says otherwise answers for itself (<c>docs/mechanics/frontend.md</c>, section 4.4).
	/// </summary>
	protected virtual void ApplyAutomation(CPlayerAutomation automation)
	{
		if (Window is not null && AutomationArea is { } area)
		{
			Window.Greying = automation.Has(area) ? EGreying.Greyed : EGreying.Inherit;
		}
	}

	/// <summary>Grey an element and all it holds, or leave it to what holds it.</summary>
	protected static void Grey(CGuiObject? element, bool greyed)
	{
		if (element is not null)
		{
			element.Greying = greyed ? EGreying.Greyed : EGreying.Inherit;
		}
	}

	/// <summary>
	/// Whether the screen is open. Its node may stay up a moment longer than that: where a mod gives the screen's window
	/// a way out, the node is hidden only once it has played (<see cref="Close"/>).
	/// </summary>
	public bool IsOpen => _open;

	private bool _open;

	/// <summary>Counts the closings, so that a hide waiting on a way out that the screen was opened again during is dropped.</summary>
	private int _closings;

	/// <summary>
	/// Puts the screen away behind a window of its own - the production screen's builders - or brings it back: its main
	/// window hidden, the one behind it left up, the screen still up. So the picture behind country screens stays, the
	/// minimap stays down and the outliner shut, as the original's view still answers that it is shown while a builder is
	/// (<c>docs/mechanics/builders.md</c>, section 1).
	/// </summary>
	protected void PutAway(bool away)
	{
		// Never with the window's motion: the screen is not opened or closed, only covered.
		Window?.ShowQuietly(!away);
	}

	/// <summary>Whether the screen's window is drawn with a mod's scene (frontendlook.md, section 10).</summary>
	public bool DrawnByScene => Context?.WindowScenes.Find(WindowName) is not null;

	/// <summary>
	/// Whether the screen is made, filled and drawn once behind the loading screen (<see cref="DrawUnseen"/>): one drawn with
	/// a scene, or one a mod declares with <c>prepare = at_load</c> (uilanguage.md, section 11.3).
	/// </summary>
	public bool Prepared => DrawnByScene
		|| Context?.UiLanguage?.FindWindow(WindowName, null) is { } declared && declared.Props.Text("prepare") == "at_load";

	/// <summary>
	/// What a docked page's window is put in: the screen's scene's node of the dock's name, or the declared window itself,
	/// where its declaration places that window - which then takes it as any window a screen puts in (uilanguage.md, 11.2).
	/// </summary>
	public Control? DockFor(string dock, string window) =>
		Window is { OwnSurface: { } surface } declared ? surface.PutsIn(window) ? declared : null : SceneControl(dock);

	/// <summary>
	/// Ours, for a screen drawn with a mod's scene: the screen made, filled and shown behind the loading screen, or put away
	/// again - so that its first opening makes no window, fills no list and compiles no shader, which held that frame some
	/// 400 ms for BlackICE's diplomacy (frontendlook.md, section 10). Nothing is pressed and nothing is told it opened.
	/// </summary>
	public void DrawUnseen(bool shown)
	{
		if (shown)
		{
			Make();
			if (Window is null || _open)
			{
				return;
			}
			Visible = true;
			// The window itself shown too, quietly, so that its scene lays itself out and draws: hidden, it did neither, and the
			// screen's first opening did it all in one frame.
			Window.ShowQuietly(true);
			Opened();
			Refresh();
			FilledUnseen();
		}
		else if (!_open)
		{
			if (Window is not null)
			{
				DrawnUnseen();
			}
			Window?.ShowQuietly(false);
			Visible = false;
		}
	}

	public void Open()
	{
		Make();
		if (Window is null || _open)
		{
			return;
		}
		_open = true;
		_closings++;
		if (Window.HasMotion)
		{
			// A mod's way in for the screen's window (frontendlook.md, section 8): it plays where the window itself is shown
			// and what holds it is already up - so the window hidden quietly, the screen put up, and the window shown.
			Window.ShowQuietly(false);
			if (_topColour is not null)
			{
				_topColour.Visible = true;
			}
			Visible = true;
			Window.Visible = true;
		}
		else
		{
			Visible = true;
			// A window drawn with a scene that goes by itself was left hidden by its going: shown again, it comes in. One
			// opened again while it goes is hidden first, so that it comes in afresh.
			Window.EndGoingInPlace();
			Window.Visible = true;
		}
		ShowSkin();
		Opened();
		Refresh();
		UpdateAutomationLine();
		Toggled?.Invoke();
	}

	public void Close()
	{
		if (!_open)
		{
			return;
		}
		Closing();
		_open = false;
		if (Window is { HasMotion: true, MotionOut: > 0f } window && Visible && IsInsideTree())
		{
			// The window's way out plays inside the screen's node, so the node stays up until it has: the window hidden
			// now, what stands behind it with it, and the node once the way out is over - unless the screen was opened again.
			window.Visible = false;
			if (_topColour is not null)
			{
				_topColour.Visible = false;
			}
			int closing = ++_closings;
			GetTree().CreateTimer(window.MotionOut + 0.05).Timeout += () =>
			{
				if (IsInstanceValid(this) && !_open && closing == _closings)
				{
					Visible = false;
				}
			};
		}
		else if (Window is { SceneGoes: true } drawn && Visible && IsInsideTree())
		{
			// A window drawn with a scene that goes by itself (frontendlook.md, section 10): the scene asked to go where it
			// stands, the window still shown, and window and screen hidden once it has gone.
			float seconds = drawn.GoInPlace();
			if (_topColour is not null)
			{
				_topColour.Visible = false;
			}
			int closing = ++_closings;
			GetTree().CreateTimer(seconds + 0.05).Timeout += () =>
			{
				if (IsInstanceValid(this) && !_open && closing == _closings)
				{
					drawn.EndGoingInPlace();
					drawn.Visible = false;
					Visible = false;
				}
			};
		}
		else
		{
			Visible = false;
		}
		Toggled?.Invoke();
	}

	/// <summary>Every frame while it is up, as the original does.</summary>
	public override void _Process(double delta)
	{
		if (_open && Window is not null)
		{
			var started = Debug.CFrameSections.Start();
			ShowSkin();
			Refresh();
			// Which country it is about, for what a mod's page docked in it shows of it (uilanguage.md, section 13.4).
			if (Window.IsDeclared && ChosenCountry is { } about)
			{
				Window.Publish("chosen_country", about.Tag.Value);
			}
			UpdateAutomationLine();
			Tick(delta);
			Debug.CFrameSections.Stop(FrameSection, started);
		}
		else
		{
			Unseen(delta);
		}
	}

	private static readonly int FrameSection = Debug.CFrameSections.Register("country screen");

	/// <summary>
	/// The picture behind the screen is the country's own when the install has one:
	/// <c>gfx/interface/skins/country_bg_TAG.dds</c>. Otherwise whatever the icon's
	/// sprite names. Given once, by <see cref="SkinCountry"/>: the original gives it as the game
	/// is entered and never again.
	/// </summary>
	private void ShowSkin()
	{
		if (_skinned || Window is null)
		{
			return;
		}
		_skinned = true;
		if (SkinCountry is not { } tag || Window.TryFindIcon(SkinIcon) is not { } icon)
		{
			return;
		}
		string file = SkinFolder + tag + ".dds";
		if (Context.Textures.Exists(file) && Context.Textures.LoadFromGamePath(file) is { } skin)
		{
			icon.ShowPicture(skin);
		}
	}

	/// <summary>Finds the screen's elements, once.</summary>
	protected abstract void Build(CGuiWindow window);

	/// <summary>Fills them.</summary>
	protected abstract void Refresh();

	/// <summary>The screen has been made and filled behind the loading screen (<see cref="DrawUnseen"/>): what it opens later may be filled too.</summary>
	protected virtual void FilledUnseen()
	{
	}

	/// <summary>What was filled there has been drawn, and is put away: back to what the screen opens on.</summary>
	protected virtual void DrawnUnseen()
	{
	}

	/// <summary>The screen has just gone up.</summary>
	protected virtual void Opened()
	{
	}

	/// <summary>The screen is about to come down.</summary>
	protected virtual void Closing()
	{
	}

	/// <summary>Real time passing while the screen is up.</summary>
	protected virtual void Tick(double delta)
	{
	}

	/// <summary>
	/// Every frame the screen is not up, made or not - under the HUD, so never while the hours run beside the frame. What
	/// the original's screens do only while open and ours do throughout: a locked slider's amount kept
	/// (<c>docs/mechanics/sliders.md</c>, section 3).
	/// </summary>
	protected virtual void Unseen(double delta)
	{
	}

	protected static void Set(CGuiTextBox? box, string text)
	{
		if (box is not null)
		{
			box.Text = text;
		}
	}
}
