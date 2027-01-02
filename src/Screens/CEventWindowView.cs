using System.Collections.Generic;
using System.Globalization;
using Godot;
using OpenHOI3.Content.Gui;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Events;
using OpenHOI3.Interface.Script;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Events;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Screens;

/// <summary>
/// The window of one open event: <c>EventWindow</c>, or <c>Event_Province_Window</c> where its scope
/// has a province, with the title, the subtitle where there is one, the description, the picture and
/// a button for each option, which cannot be pressed for the first second. Pressing one answers the
/// event. See <c>docs/mechanics/events.md</c>, section 10.
/// </summary>
public sealed partial class CEventWindowView : Control, Ui.IUiDeckHolder
{
	/// <summary>How long the buttons wait before they may be pressed, in seconds of real time.</summary>
	public const double Lockout = 1.0;

	private readonly List<CGuiButton> _options = new();
	private CGuiContext _context = null!;
	private CSimulation _simulation = null!;

	/// <summary>
	/// When it was opened, on the engine's clock of real time in microseconds. The second is told from it and not by
	/// adding up the frames' times: the HUD is not processed while hours run beside the frame, so at full speed most
	/// frames pass this window by, and frames counted made the second several (docs/mechanics/tick.md, section 2).
	/// </summary>
	private ulong _openedAt;

	private bool _answered;

	/// <summary>What a grown window keeps between its foot and the screen's.</summary>
	private const float OnScreenMargin = 10f;
	private CGuiWindow? _window;
	private bool _dismissed;

	public COpenEvent Open { get; private set; } = null!;

	/// <summary>Has to be called before the node enters the tree.</summary>
	public void Setup(CGuiContext context, CSimulation simulation, COpenEvent open)
	{
		_context = context;
		_simulation = simulation;
		Open = open;
	}

	/// <summary>Where the window comes up across the screen, an enhanced game's option (gameoptions.md, section 5).</summary>
	public OpenHOI3.Content.Settings.EEventWindowPlace Place { get; set; }

	/// <summary>How long a window of an answered event stands in a playback, in seconds of real time the clock is not paused for.</summary>
	public const double ShownSeconds = 5.0;

	/// <summary>What the options not taken are drawn at, beside the one taken.</summary>
	private static readonly Color NotTaken = new(1f, 1f, 1f, 0.35f);

	/// <summary>
	/// In a playback: the option the player took, the event being shown as it was answered (docs/replay.md, section 12).
	/// The option is marked - the others faint - and the window goes by itself after <see cref="ShownSeconds"/>, or at a
	/// click on any option. Null in a game, where the window waits for an answer.
	/// </summary>
	public int? Chosen { get; init; }

	private ulong _lastSeen;
	private double _stood;

	/// <summary>Whether its option has been chosen here, before the answer has run.</summary>
	public bool Answered => _answered;

	/// <summary>Whether a mod's card is playing its way out.</summary>
	public bool IsShutting => _window is { } window && IsInstanceValid(window) && window.IsLeaving;

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		_openedAt = Time.GetTicksUsec();
		CEventScope scope = Open.Scope;
		CEvent shown = Open.Event;
		CGameState state = _simulation.State;
		CGuiWindow? window = CGuiWindow.Create(_context, CEventWindowLayout.WindowName(scope));
		if (window is null)
		{
			return;
		}
		_window = window;
		// Where a mod gives the window a motion it is readied hidden and shown once it is filled, so its way in plays
		// (frontendlook.md, section 8).
		if (window.HasMotion)
		{
			window.ShowQuietly(false);
		}
		AddChild(window);
		Name = "Event" + shown.Id;
		// Put at the left or in the middle where the player chose so, at the height its file gives it.
		if (window.GuiType is OpenHOI3.Content.Gui.CGuiWindowType windowType
			&& CEventWindowLayout.PlacedX(scope, Place, windowType.Size.X, GetViewportRect().Size.X) is { } x)
		{
			window.MoveTo(new Vector2(x, windowType.Position.Y));
		}

		string Text(string key) => CEventText.Localise(_context.Localisation.Localise, state, key, scope);
		if (window.FindTextBox("Title") is { } title)
		{
			title.Text = Text(shown.Title);
		}
		// The file's own text stays where the event has no subtitle.
		if (shown.Subtitle.Length > 0 && window.FindTextBox("Subtitle") is { } subtitle)
		{
			subtitle.Text = Text(shown.Subtitle);
		}
		if (window.FindTextBox("Description") is { } description)
		{
			// The immediate block's effects under it, where they say more than a character, in the
			// event's own scope set back to its seed.
			CEventScope own = scope.Detached();
			own.ResetToSeed();
			string immediate = CEffectText.For(Words(), shown.Immediate.Effects, own);
			string told = Text(shown.Description);
			if (window.IsDeclared)
			{
				told = told.TrimStart('\n', '\r', ' ');      // an event moved down in the original's box begins with empty lines
			}
			description.Text = told + (immediate.Length > 1 ? "\n\n§W" + immediate : "");
		}
		Tell(window, shown, scope, Text);
		if (window.FindIcon("event_images") is { } picture)
		{
			string? path = CEventWindowLayout.PicturePath(shown);
			if (path is not null && _context.Textures.LoadFromGamePath(path) is { } texture)
			{
				picture.ShowPicture(texture);
			}
			else
			{
				picture.SetSprite(CEventWindowLayout.NoPicture(scope));
			}
		}
		AddOptions(window, scope, Text);
		if (window.HasMotion)
		{
			window.Visible = true;
		}
	}

	/// <summary>
	/// What a mod's declaration may lay the window out by: how many choices there are and how long the longest is, so that many
	/// short ones may stand side by side, and whether the player has events at the left (<see cref="Place"/>).
	/// </summary>
	private void Tell(CGuiWindow window, CEvent shown, CEventScope scope, System.Func<string, string> text)
	{
		int longest = 0;
		foreach (CEventOption option in shown.Options)
		{
			longest = System.Math.Max(longest, text(option.Name).Length);
		}
		window.Publish("options", shown.Options.Count.ToString(CultureInfo.InvariantCulture));
		window.Publish("option_letters", longest.ToString(CultureInfo.InvariantCulture));
		window.Publish("at_left", Place == OpenHOI3.Content.Settings.EEventWindowPlace.Left && scope.Province < 1 ? "1" : "0");
	}

	/// <summary>
	/// The window put away: at once, or where a mod gives it a way out, hidden and gone once that has played - the
	/// picture of the window that plays it stands under this node.
	/// </summary>
	public void Dismiss(bool withDeck = false)
	{
		if (_dismissed)
		{
			return;
		}
		_dismissed = true;
		if (_window is { IsDeclared: true })
		{
			// A window a mod declares goes by its own leave, begun as it was answered where it was (uilanguage.md, section 14).
			CGuiWindow.FreeGoing(this, _window, withDeck);
			return;
		}
		if (_window is { HasMotion: true } window && IsInsideTree())
		{
			window.Visible = false;
			CGuiWindow.FreeAfter(this, window.MotionOut + 0.05f);
			return;
		}
		QueueFree();
	}

	private void AddOptions(CGuiWindow window, CEventScope scope, System.Func<string, string> text)
	{
		if (_context.Types.Find(CEventWindowLayout.ButtonType(scope)) is not CGuiButtonType type)
		{
			return;
		}
		CGuiPoint offset = _context.Types.FindPosition(CEventWindowLayout.OffsetName(scope))?.Position ?? default;
		int height = ((CGuiWindowType)window.GuiType).Size.Y;
		IReadOnlyList<CEventOption> options = Open.Event.Options;
		// Ours: where a mod's view stands over the description, the options are not let cover it - the window grows down
		// by what they would, and is moved up as far as it then crosses the screen's foot (frontendlook.md, section 8).
		if (window.View is { } view && CEventWindowLayout.GrownHeight(height, options.Count, offset, view.Bottom) is var grown
			&& grown > height)
		{
			height = grown;
			window.OffsetBottom = window.OffsetTop + height;
			float room = GetViewportRect().Size.Y - OnScreenMargin;
			if (window.OffsetBottom > room)
			{
				float up = Mathf.Min(window.OffsetBottom - room, window.OffsetTop);
				window.OffsetTop -= up;
				window.OffsetBottom -= up;
			}
		}
		for (int i = 0; i < options.Count; i++)
		{
			var button = new CGuiButton();
			button.Initialise(type, _context);
			window.AddBeside(button, CEventWindowLayout.OffsetName(scope));
			Vector2 size = button.Size;
			CGuiPoint at = CEventWindowLayout.OptionPosition(height, options.Count, i, offset);
			button.AnchorLeft = 0f;
			button.AnchorRight = 0f;
			button.AnchorTop = 0f;
			button.AnchorBottom = 0f;
			button.OffsetLeft = at.X;
			button.OffsetTop = at.Y;
			button.OffsetRight = at.X + size.X;
			button.OffsetBottom = at.Y + size.Y;
			button.Name = "event_option" + i;
			button.SetText(text(options[i].Name));
			CEventOption shownOption = options[i];
			button.Tooltip = () => new CTooltip { Text = CEffectText.For(Words(), shownOption.Effects, TooltipScope()) };
			button.Disabled = true;
			if (Chosen is { } taken && window.IsDeclared)
			{
				// A mod that draws the window is told the option taken by its button's mark, and draws the rest faint itself.
				button.Chosen = taken == i;
				window.Publish(AnsweredFact, "yes");
			}
			else if (Chosen is { } notTaken && notTaken != i)
			{
				button.Modulate = NotTaken;
			}
			int chosen = i;
			button.Pressed += () => Choose(chosen);
			_options.Add(button);
		}
	}

	private CScriptWords Words()
	{
		return new CScriptWords(_context.Localisation.Localise, _simulation.State, Open.Country)
		{
			ShowAll = () => Input.IsKeyPressed(Key.Alt),
		};
	}

	/// <summary>
	/// The scope an option's tooltip is asked in: the event's seed, its FROM country and its province,
	/// and the player's country - not the event's own. See <c>docs/mechanics/scripttext.md</c>, section 1.
	/// </summary>
	private CEventScope TooltipScope()
	{
		CEventScope scope = Open.Scope;
		return CEventScope.Start(Open.Country, scope.Province, fromCountry: scope.FromCountry, randomState: scope.Seed);
	}

	public override void _Process(double delta)
	{
		if (Chosen is not null)
		{
			// By the engine's clock and not by frames counted, which pass this window by while hours run; a paused
			// playback's time does not count, so that a window can be read.
			ulong now = Time.GetTicksUsec();
			if (_lastSeen != 0 && !_simulation.Clock.Paused)
			{
				_stood += (now - _lastSeen) / 1_000_000.0;
			}
			_lastSeen = now;
			if (_stood >= ShownSeconds)
			{
				Dismiss();
				return;
			}
		}
		double open = (Time.GetTicksUsec() - _openedAt) / 1_000_000.0;
		if (open >= Lockout && !_answered)
		{
			foreach (CGuiButton button in _options)
			{
				button.Disabled = false;
			}
		}
	}

	/// <summary>A declared window's fact that an option of its event has been taken: the one <c>chosen</c>.</summary>
	private const string AnsweredFact = "answered";

	/// <summary>Whether its event may be answered without being looked at (<see cref="CDeckClosing.MayClose"/>).</summary>
	public bool MayClose => !_answered && !_dismissed && CDeckClosing.MayClose(Open.Event, asks: Chosen is null);

	/// <summary>Closed with its whole deck: its one option taken, as by a press on it - not where its time ran out while the player was asked.</summary>
	public void CloseWithDeck()
	{
		if (MayClose && (Chosen is not null || _simulation.State.OpenEvents.Contains(Open)))
		{
			Choose(0, withDeck: true);
		}
	}

	private void Choose(int option, bool withDeck = false)
	{
		if (_answered)
		{
			return;
		}
		_answered = true;
		foreach (CGuiButton button in _options)
		{
			button.Disabled = true;
		}
		if (Chosen is not null)
		{
			// A playback's window: a click puts it away, and answers nothing.
			Dismiss(withDeck);
			return;
		}
		_simulation.Post(new CSelectEventOptionCommand(Open.Event, Open.Scope, option));
		// Its way out plays while the answer is taken - a declared window's leave, or a mod's motion; without one it goes at
		// once, as it did.
		if (_window is { IsDeclared: true } declared)
		{
			if (option < _options.Count)
			{
				_options[option].Chosen = true;
			}
			declared.Publish(AnsweredFact, "yes");
			if (declared.GoDeclared(withDeck) <= 0f)
			{
				Visible = false;
			}
		}
		else if (_window is { HasMotion: true } shown)
		{
			shown.Visible = false;
		}
		else
		{
			Visible = false;
		}
	}
}
