using System.Collections.Generic;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Events;

namespace OpenHOI3.Screens;

/// <summary>
/// A window for each of the player's open events, each going when its event is answered. <b>A window comes up over
/// everything that stands</b> - an open country screen and the top bar with it - <b>and a screen opened afterwards goes
/// over it</b>, as the original's do, where each window is drawn in the order it was last raised. So the windows stand
/// in three places of the HUD, the newest on top in each: <see cref="OverBar"/>, where each comes up; <see
/// cref="OverScreens"/>, under the top bar, once a country screen has been shut since; and this node, under the screens,
/// once one has been opened since. See <c>docs/mechanics/events.md</c>, section 10.
/// </summary>
public sealed partial class CEventWindows : Control
{
	private readonly Dictionary<COpenEvent, CEventWindowView> _shown = new();

	/// <summary>The windows that stand over the country screens and under the top bar; the session puts it there.</summary>
	public Control OverScreens { get; } = Band("EventWindowsOverScreens");

	/// <summary>The windows nothing has been raised over yet, over the top bar too; the session puts it there.</summary>
	public Control OverBar { get; } = Band("EventWindowsOverBar");

	private static Control Band(string name)
	{
		var band = new Control { Name = name, MouseFilter = MouseFilterEnum.Ignore };
		band.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		return band;
	}

	/// <summary>
	/// A country screen or the Statistics has come up: it is raised over every window there is, the top bar then over it,
	/// so every event's window is under the screens from here on.
	/// </summary>
	public void ScreenOpened()
	{
		Raised?.Lower(OverBar);
		Lower(OverScreens, this);
		Lower(OverBar, this);
	}

	/// <summary>A country screen was shut by its toggle, which raises the top bar again: over the windows that stood over it.</summary>
	public void ScreenShut()
	{
		Raised?.Lower(OverBar);
		Lower(OverBar, OverScreens);
	}

	/// <summary>The dialogs in front of everything, which a new event's window and a screen opened go over.</summary>
	public CRaisedDialogs? Raised { get; set; }

	private void Add(CEventWindowView view)
	{
		Raised?.Lower(Newest);
		Newest.AddChild(view);
	}

	/// <summary>An offer has come up as a popup (<see cref="CDiploOffers"/>): over every window there is, which wait under it. What comes up from here on is over it.</summary>
	public void OfferOpened()
	{
		Raised?.Lower(OverBar);
		Lower(OverBar, OverScreens);
	}

	/// <summary>The windows of one place put on top of another's, in the order they stood in.</summary>
	private static void Lower(Control from, Control to)
	{
		foreach (Node window in from.GetChildren())
		{
			window.Reparent(to, keepGlobalTransform: false);
		}
	}

	/// <summary>Where a window comes up: over everything, or here where the session has not placed the other two.</summary>
	private Control Newest => OverBar.IsInsideTree() ? OverBar : this;
	private CGuiContext _context = null!;
	private CSimulation _simulation = null!;
	private CCountry _player = null!;

	/// <summary>What a window shown and an alert come up sound.</summary>
	public const string MessageSound = "message";

	/// <summary>Has to be called before the node enters the tree.</summary>
	public void Setup(CGuiContext context, CSimulation simulation, CCountry player)
	{
		_context = context;
		_simulation = simulation;
		_player = player;
	}

	/// <summary>Whether this machine's player is shown the country's events: not a player who shares it and was not the first. Null shows them.</summary>
	public System.Func<bool>? Shows { get; set; }

	/// <summary>Where a country event's window comes up, an enhanced game's option; the next window shown goes by it.</summary>
	public OpenHOI3.Content.Settings.EEventWindowPlace Place { get; set; }

	public override void _Ready()
	{
		Name = "EventWindows";
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		_simulation.State.EventAnswered += Answered;
	}

	public override void _ExitTree()
	{
		_simulation.State.EventAnswered -= Answered;
	}

	/// <summary>
	/// In a game looked on at - a playback - an event of the country that played is shown as it is answered, the choice
	/// taken marked, for <see cref="CEventWindowView.ShownSeconds"/>: it is only then that the choice is known, and until
	/// then the window would stand with nothing to say of it (docs/replay.md, section 12). Heard where the game runs the
	/// answer, shown on this thread.
	/// </summary>
	private void Answered(OpenHOI3.Sim.Script.CEvent answered, OpenHOI3.Sim.Script.CEventScope scope, int option)
	{
		// Only a country a person played: the AI answers its own at once, and there are a great many.
		if (_simulation.TakesCommands || scope.Country != _player.Tag || answered.Options.Count == 0
			|| !_simulation.State.Played.Contains(_player.Tag))
		{
			return;
		}
		long hour = _simulation.State.TotalHours;
		_simulation.OnMain(() =>
		{
			if (!IsInsideTree())
			{
				return;
			}
			var view = new CEventWindowView { Chosen = option };
			view.Setup(_context, _simulation, new COpenEvent(answered, scope, _player.Tag, hour, hour));
			view.Place = Place;
			Add(view);
			_context.Sounds?.Play(MessageSound);
		});
	}

	public override void _Process(double delta)
	{
		List<COpenEvent> open = _simulation.State.OpenEvents;
		// A playback shows an event as it is answered, and none that waits (see Answered).
		foreach (COpenEvent waiting in _simulation.TakesCommands && !IsOneShutting() ? open : new List<COpenEvent>())
		{
			// Of several players of one country only the first to have chosen it is shown its events
			// (docs/multiplayer.md, section 8).
			if (waiting.Country == _player.Tag && !_shown.ContainsKey(waiting) && Shows?.Invoke() != false)
			{
				var view = new CEventWindowView();
				view.Setup(_context, _simulation, waiting);
				view.Place = Place;
				Add(view);
				_shown[waiting] = view;
				// Each window shown sounds the message on a voice of its own, so that two at once are heard over each other -
				// the original's plain play (docs/mechanics/sound.md, section 7).
				_context.Sounds?.Play(MessageSound);
				if (_context.UiLanguage is not null)
				{
					break;                                  // a mod's card a frame: making each takes some 8 to 15 ms
				}
			}
		}
		foreach ((COpenEvent waiting, CEventWindowView view) in new List<KeyValuePair<COpenEvent, CEventWindowView>>(_shown))
		{
			if (!open.Contains(waiting))
			{
				view.Dismiss();
				_shown.Remove(waiting);
				if (view.IsShutting)
				{
					_shutting.Add(view);
				}
			}
		}
	}

	/// <summary>The windows whose event is answered, on their way out.</summary>
	private readonly List<CEventWindowView> _shutting = new();

	/// <summary>
	/// Whether a card a mod declares is playing its way out (ours): the next event's is made once it has, some four tenths of
	/// a second later at the most, since making one held the frames in which the one answered was shut.
	/// </summary>
	private bool IsOneShutting()
	{
		_shutting.RemoveAll(view => !IsInstanceValid(view) || view.IsQueuedForDeletion() || !view.IsShutting);
		if (_shutting.Count > 0)
		{
			return true;
		}
		foreach (CEventWindowView view in _shown.Values)
		{
			if (view.IsShutting)
			{
				return true;
			}
		}
		return false;
	}
}
