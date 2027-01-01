using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Map;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Map;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Screens;

/// <summary>
/// Convoys on the map: the strip of tools the supply and the naval map mode have, the drawing of a new convoy from
/// harbour to harbour, and a convoy of the list shown. What is lit and said is <see cref="CConvoyDrawing"/>'s and
/// <see cref="COwnConvoyText"/>'s; this finds the mod's windows, hands them the words and takes the mouse. In a game or a
/// mod without them it does nothing. See <c>docs/mechanics/ownconvoys.md</c>, section 7.
/// </summary>
public sealed partial class CConvoyMapTool : Control
{
	/// <summary>How far the pointer may move between a press and its release for a click, in pixels of the screen.</summary>
	private const float ClickSlack = 6f;

	private CGuiContext _context = null!;
	private CSimulation _simulation = null!;
	private CMapView _mapView = null!;
	private Content.Map.CMap _map = null!;
	private CCountry _player = null!;
	private CConvoyDrawing _drawing = null!;
	private CConvoyMapLayer? _layer;
	private CGuiWindow? _tools;
	private CGuiWindow? _strip;
	private CGuiButton? _details;
	private Func<InputEvent, bool>? _plansInput;
	private bool _holdsInput;
	private Vector2? _press;
	private Vector2 _mouse;
	private int _pointed;
	private long _executed = -1;
	private CConvoyLook? _look;
	private Dictionary<int, bool> _lit = new();
	private string _said = "";
	private string _made = "";

	/// <summary>Whether a country screen or the menu stands over the map.</summary>
	public Func<bool> ScreenOpen { get; set; } = () => false;

	/// <summary>A convoy whose ships and settings are asked for from the map.</summary>
	public event Action<CConvoy>? DetailsAsked;

	public void Setup(CGuiContext context, CSimulation simulation, CMapView mapView, Content.Map.CMap map, CCountry player)
	{
		_context = context;
		_simulation = simulation;
		_mapView = mapView;
		_map = map;
		_player = player;
		_drawing = new CConvoyDrawing(simulation.State, player.Tag);
	}

	private Func<string, string> Localise => _context.Localisation.Localise;

	public bool IsOut => _drawing.Stage != EConvoyDrawing.Off;

	public override void _Ready()
	{
		Name = "ConvoyMapTool";
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		_tools = Window(COwnConvoyText.ToolsName);
		_strip = Window(COwnConvoyText.MapName);
		Bind(_tools, "new", "NEW", Begin);
		if (Bind(_tools, "close", null, () => _toolsShut = true) is { } shut)
		{
			shut.Tooltip = () => COwnConvoyText.Tip(Localise, "TOOLS_CLOSE");
		}
		MakeSeas();
		Bind(_strip, "close", null, PutAway);
		// Escape in a declared window is a step back, as the right button's click is (uilanguage.md, section 16).
		_strip?.PutAwayBy(Back);
		_seas?.PutAwayBy(Back);
		_details = Bind(_strip, "details", "DETAILS", () =>
		{
			if (_drawing.Shown is { } convoy)
			{
				PutAway();
				DetailsAsked?.Invoke(convoy);
			}
		});
	}

	public override void _ExitTree()
	{
		LetGoOfTheMap();
		_mapView.Shading = null;
		_mapView.HatchSeas(Array.Empty<(int, Color)>(), 0f);
		_signs?.QueueFree();
		_signs = null;
	}

	private CGuiWindow? Window(string name)
	{
		if (_context.Types.FindWindow(name) is null || CGuiWindow.Create(_context, name) is not { } window)
		{
			return null;
		}
		AddChild(window);
		window.ShowQuietly(false);
		return window;
	}

	/// <summary>A window put up or away by the motion a mod gives it, and left alone where it is so already.</summary>
	private static void Put(CGuiWindow? window, bool up)
	{
		if (window is null || window.IsUp == up)
		{
			return;
		}
		if (up)
		{
			window.ShowAgain();
		}
		else
		{
			window.HideGoing();
		}
	}

	private CGuiButton? Bind(CGuiWindow? window, string button, string? words, Action action)
	{
		if (window?.TryFindButton(button) is not { } found)
		{
			return null;
		}
		found.Pressed += action;
		if (words is not null)
		{
			found.SetText(COwnConvoyText.Say(Localise, words));
			found.Tooltip = () => COwnConvoyText.Tip(Localise, words);
		}
		return found;
	}

	/// <summary>Whether a game and a mod have it: the choice, the windows, and a country that takes the player's orders.</summary>
	public bool IsOffered => _strip is not null && _simulation.TakesCommands && CConvoyDrawing.IsOffered(_simulation.State);

	/// <summary>Whether the player closed the small box of the two buttons: it stays away until he chooses one of its map modes again, or a tool is taken out.</summary>
	private bool _toolsShut;
	private bool _wasInItsMode;

	/// <summary>A map mode chosen by its button, one that is on already too.</summary>
	public void ModeChosen() => _toolsShut = false;

	private bool InItsMode => _mapView.Mode is CMapView.MapMode.Supply or CMapView.MapMode.Naval;

	/// <summary>A new convoy drawn, in the supply map mode where the map is in neither of the two.</summary>
	public void Begin()
	{
		if (!IsOffered)
		{
			return;
		}
		TakeTheMap();
		_made = "";
		_drawing.Begin();
		Show();
	}

	/// <summary>A convoy shown on the map: its whole way in view and drawn over the others.</summary>
	public void ShowConvoy(CConvoy convoy)
	{
		if (!IsOffered)
		{
			return;
		}
		TakeTheMap();
		_drawing.Show(convoy);
		List<System.Numerics.Vector2> corners = CConvoyWayLine.Corners(_simulation.State,
			convoy.Path.Count >= 2 ? convoy.Path : new[] { convoy.Start, convoy.End }, _map.NavalBasePositions, _map.Width);
		var box = new Rect2(OnMap(corners[0]), Vector2.Zero);
		foreach (System.Numerics.Vector2 corner in corners)
		{
			box = box.Expand(OnMap(corner));
		}
		Vector2 screen = GetViewportRect().Size;
		// A margin round it for the bars above and below, and no nearer than a harbour is seen well from.
		float zoom = Mathf.Min(2.5f, Mathf.Min(screen.X / (box.Size.X * 1.3f + 1f), screen.Y / (box.Size.Y * 1.5f + 1f)));
		_mapView.View = (box.GetCenter(), zoom);
		Show();
	}

	/// <summary>The tool put away, the map as its mode has it again.</summary>
	public void PutAway()
	{
		_drawing.End();
		LetGoOfTheMap();
		CloseWarning();
		Tint(force: true);
		Put(_seas, false);
		Put(_strip, false);
	}

	private void TakeTheMap()
	{
		_toolsShut = false;
		if (!InItsMode)
		{
			_mapView.ClearCustom();
			_mapView.Mode = CMapView.MapMode.Supply;
		}
		// A unit still selected would take the right click that is the tool's.
		_mapView.ClearSelection();
		if (!_holdsInput)
		{
			_holdsInput = true;
			_plansInput = _mapView.PlanInput;
			_mapView.PlanInput = MapInput;
		}
		if (_layer is null)
		{
			_layer = new CConvoyMapLayer();
			_layer.Setup(_map.Width);
			_mapView.AddChild(_layer);
		}
	}

	private void LetGoOfTheMap()
	{
		_press = null;
		_boxFrom = null;
		_inBox = Array.Empty<int>();
		_pointed = 0;
		_look = null;
		_said = "";
		if (_holdsInput)
		{
			_holdsInput = false;
			_mapView.PlanInput = _plansInput;
		}
		if (_layer is not null)
		{
			_layer.QueueFree();
			_layer = null;
		}
	}

	/// <summary>A point of the positions file's frame in the map view's own, whose rows count down.</summary>
	private Vector2 OnMap(System.Numerics.Vector2 place) => new(place.X + 0.5f, _map.Height - 0.5f - place.Y);

	private Vector2 PointOnMap(Vector2 screen)
	{
		(float x, float y) = _mapView.WorldAt(screen);
		return new Vector2(x, _map.Height - y);
	}

	/// <summary>The stage as it is now put on the map and in the strip.</summary>
	private new void Show()
	{
		if (!IsOut)
		{
			PutAway();
			return;
		}
		_executed = _simulation.Executed;
		Tint(force: true);
		_lit = new Dictionary<int, bool>(_drawing.Lit);
		var harbours = new List<(int, Vector2, Color)>();
		foreach ((int harbour, bool supplies) in _drawing.Lit)
		{
			harbours.Add((harbour, PlaceOf(harbour), ToGodot(CConvoyMapColours.Of(supplies))));
		}
		if (_drawing.Start != 0)
		{
			harbours.Add((_drawing.Start, PlaceOf(_drawing.Start), ToGodot(CConvoyMapColours.Way)));
		}
		if (_drawing.Shown is { } shown)
		{
			CColor colour = CConvoyMapColours.Of(shown.IsSupply);
			harbours.Add((shown.Start, PlaceOf(shown.Start), ToGodot(colour)));
			harbours.Add((shown.End, PlaceOf(shown.End), ToGodot(colour)));
		}
		_layer?.ShowHarbours(harbours, _drawing.Shown?.Start ?? _drawing.Start);
		ShowStrip();
		Point(force: true);
	}

	/// <summary>Whether the harbours lit are those the map was last coloured with.</summary>
	private bool LitAsDrawn() => _lit.Count == _drawing.Lit.Count
		&& _drawing.Lit.All(port => _lit.TryGetValue(port.Key, out bool supplies) && supplies == port.Value);

	private static Color ToGodot(CColor colour) => new(colour.R, colour.G, colour.B, colour.A);

	private Vector2[] LineOf(IReadOnlyList<int> path) => CConvoyWayLine.Through(
		CConvoyWayLine.Corners(_simulation.State, path, _map.NavalBasePositions, _map.Width)).Select(OnMap).ToArray();

	private Vector2 PlaceOf(int harbour) => OnMap(CConvoyWayLine.PlaceOf(_simulation.State, harbour, _map.NavalBasePositions));

	private void ShowStrip()
	{
		bool seas = _drawing.Stage == EConvoyDrawing.Seas;
		Put(_seas, seas);
		if (seas)
		{
			Put(_strip, false);
			ShowSeasStrip();
			return;
		}
		if (_strip is null)
		{
			return;
		}
		Put(_strip, true);
		if (_strip.TryFindElement("title") is CGuiTextBox title)
		{
			title.Text = COwnConvoyText.Title(Localise, _simulation.State, _drawing);
		}
		if (_strip.TryFindElement("hint") is CGuiTextBox hint)
		{
			string next = COwnConvoyText.Hint(Localise, _simulation.State, _drawing);
			hint.Text = _made.Length > 0 && _drawing.Stage == EConvoyDrawing.PickStart ? _made + "\n" + next : next;
		}
		if (_details is not null)
		{
			_details.Visible = _drawing.Shown is not null;
		}
	}

	/// <summary>The harbour under the pointer: what it says and the way to it, worked out anew only as it changes.</summary>
	private void Point(bool force = false)
	{
		if (_drawing.Stage == EConvoyDrawing.Seas)
		{
			PointAtSea(force);
			return;
		}
		CGameState state = _simulation.State;
		int pointed = 0;
		if (_drawing.Stage is EConvoyDrawing.PickStart or EConvoyDrawing.PickEnd && GetViewport().GuiGetHoveredControl() is null)
		{
			pointed = _layer?.HarbourAt(PointOnMap(_mouse)) ?? 0;
			pointed = pointed != 0 ? pointed : _drawing.HarbourAt(_mapView.HoveredProvince);
		}
		if (pointed == _pointed && !force)
		{
			return;
		}
		_pointed = pointed;
		_look = pointed != 0 && _drawing.Stage == EConvoyDrawing.PickEnd ? _drawing.LookAt(pointed) : null;
		_said = COwnConvoyText.AtPointer(Localise, state, _player, _drawing, pointed, _look);
		IReadOnlyList<int> path = _drawing.Shown?.Path ?? _look?.Path ?? Array.Empty<int>();
		Vector2[] way = LineOf(path);
		CColor colour = _look is { } look && (look.Danger == EConvoyDanger.High || look.Avoided > 0) ? CConvoyMapColours.DangerousWay : CConvoyMapColours.Way;
		_layer?.ShowWay(way, ToGodot(colour), pointed);
	}

	/// <summary>What the map says at the pointer while the tool is out, or null while it is not and the map speaks for itself.</summary>
	public CTooltip? Tooltip => IsOut && _drawing.Stage != EConvoyDrawing.Shown ? new CTooltip { Text = _said } : null;

	public override void _Process(double delta)
	{
		bool covered = ScreenOpen();
		bool seas = _drawing.Stage == EConvoyDrawing.Seas;
		_toolsShut &= InItsMode == _wasInItsMode;
		_wasInItsMode = InItsMode;
		if (IsOut && (covered || !InItsMode || !(seas ? OffersSeas : IsOffered)))
		{
			PutAway();
		}
		if (_tools is not null)
		{
			Put(_tools, !IsOut && !_toolsShut && !covered && InItsMode && (IsOffered || OffersSeas));
			ShowTool("new", IsOffered);
			ShowTool("seas", OffersSeas);
		}
		if (!IsOut)
		{
			Tint();
			return;
		}
		if (_mapView.Mode != _modeTinted)
		{
			Tint(force: true);
		}
		if (_executed != _simulation.Executed)
		{
			EConvoyDrawing before = _drawing.Stage;
			_drawing.Refresh();
			if (_drawing.Stage != before || !LitAsDrawn() || !SameMarks(Marking.Marks))
			{
				Show();
				return;
			}
			// An hour that changed no harbour: the map's colours stand, and what is said of it is said anew.
			_executed = _simulation.Executed;
			Tint();
			ShowStrip();
			Point(force: true);
			return;
		}
		Point();
	}

	private void ShowTool(string name, bool offered)
	{
		if (_tools?.TryFindButton(name) is { } button)
		{
			button.Visible = offered;
		}
	}

	/// <summary>
	/// The mouse over the map while the tool is out: the left button's clicks are its own, the right button and Escape
	/// take a step back, and what moves the map is left to it.
	/// </summary>
	private bool MapInput(InputEvent @event)
	{
		// A question up is answered first: nothing is painted under it, and the right button and Escape say no.
		if (_asked is not null)
		{
			if (@event is InputEventKey { Pressed: true, Keycode: Key.Escape } or InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Right })
			{
				CloseWarning();
				return true;
			}
			return @event is InputEventMouseButton { ButtonIndex: MouseButton.Left or MouseButton.Right };
		}
		if (_drawing.Stage == EConvoyDrawing.Seas && SeasInput(@event))
		{
			return true;
		}
		switch (@event)
		{
			case InputEventMouseMotion motion:
				_mouse = motion.Position;
				return false;
			case InputEventMouseButton { ButtonIndex: MouseButton.Right } right:
				if (!right.Pressed)
				{
					Back();
				}
				return true;
			case InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape }:
				Back();
				return true;
			case InputEventMouseButton { ButtonIndex: MouseButton.Left } left when _drawing.Stage != EConvoyDrawing.Shown:
				if (left.Pressed)
				{
					_press = left.Position;
				}
				else if (_press is { } down)
				{
					_press = null;
					if (left.Position.DistanceTo(down) <= ClickSlack)
					{
						_mouse = left.Position;
						Click();
					}
				}
				return true;
			default:
				return false;
		}
	}

	private void Back()
	{
		// A box being drawn is let go first.
		if (_boxFrom is not null)
		{
			EndBox();
			return;
		}
		_made = "";
		_drawing.Back();
		Show();
	}

	private void Click()
	{
		Point();
		if (_pointed == 0)
		{
			return;
		}
		EConvoyDrawing before = _drawing.Stage;
		CConvoyLook? look = _look;
		CCommand? command = _drawing.Click(_pointed);
		if (command is null && _drawing.Stage == before)
		{
			_context.Sounds?.PlayUnlessPlaying(Interface.Sound.CSelectionSounds.Refused);
			return;
		}
		_context.Sounds?.PlayUnlessPlaying("click");
		_made = "";
		if (command is not null && look is not null)
		{
			_simulation.Post(command);
			_made = COwnConvoyText.Made(Localise, _simulation.State, look);
		}
		Show();
	}
}
