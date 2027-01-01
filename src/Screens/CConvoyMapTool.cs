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
/// The convoy map mode: the bar of its tools, a convoy clicked and shown, one drawn from harbour to harbour
/// and one taken away. What is lit and said is <see cref="CConvoyDrawing"/>'s and
/// <see cref="COwnConvoyText"/>'s; this finds the mod's windows, hands them the words and takes the mouse. In a game or a
/// mod without them it does nothing. See <c>docs/mechanics/ownconvoys.md</c>, section 7.
/// </summary>
public sealed partial class CConvoyMapTool : Control
{
	/// <summary>How far the pointer may move between a press and its release for a click, in pixels of the screen.</summary>
	private const float ClickSlack = 6f;

	/// <summary>How near the pointer has to be to a convoy's disc or its line to mean it, in pixels of the screen.</summary>
	private const float DiscReach = 12f;
	private const float LineReach = 6f;

	private CGuiContext _context = null!;
	private CSimulation _simulation = null!;
	private CMapView _mapView = null!;
	private Content.Map.CMap _map = null!;
	private CCountry _player = null!;
	private CConvoyDrawing _drawing = null!;
	private CConvoyMapLayer? _layer;
	private CGuiWindow? _tools;
	private CGuiWindow? _strip;
	private CGuiButton? _removeShown;
	private readonly CConvoyPicker _picker = new();
	private (EConvoyDrawing Stage, int Changes, long Day) _pickerMade = (EConvoyDrawing.Off, -1, -1);
	private List<int> _under = new();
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

	/// <summary>Whether the map is in the mode and the tool has it.</summary>
	public bool IsOut => _drawing.Stage != EConvoyDrawing.Off;

	/// <summary>Whether a tool is in hand that takes the left button's every click.</summary>
	private bool HasTool => _drawing.Stage is EConvoyDrawing.PickStart or EConvoyDrawing.PickEnd or EConvoyDrawing.Remove or EConvoyDrawing.Seas;

	public override void _Ready()
	{
		Name = "ConvoyMapTool";
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		_tools = Window(COwnConvoyText.ToolsName, null);
		_strip = Window(COwnConvoyText.MapName, _tools);
		Bind(_tools, "new", "NEW", () => Toggle(_drawing.Stage is EConvoyDrawing.PickStart or EConvoyDrawing.PickEnd, Begin));
		Bind(_tools, "remove", "REMOVE", () => Toggle(_drawing.Stage == EConvoyDrawing.Remove, BeginRemove));
		MakeSeas();
		// Escape in a declared window is a step back, as the right button's click is (uilanguage.md, section 16), and with nothing to step back from the map's.
		if (_tools is not null)
		{
			_tools.PutsAway = () =>
			{
				if (!HasTool && _drawing.Stage != EConvoyDrawing.Shown)
				{
					return false;
				}
				Back();
				return true;
			};
			_tools.CloseAsked += LeaveTheMode;                // a mod's cross in its corner: the window is there for as long as the map is in the mode
		}
		Bind(_strip, "close", null, PutDown);
		Bind(_strip, "details", "DETAILS", () =>
		{
			if (_drawing.Shown is { } convoy)
			{
				PutDown();
				DetailsAsked?.Invoke(convoy);
			}
		});
		_removeShown = Bind(_strip, "remove", "REMOVE_THIS", () =>
		{
			if (_drawing.Shown is { } convoy)
			{
				TakeAway(convoy);
			}
		});
		if (_removeShown is not null)
		{
			_removeShown.Tooltip = () => _drawing.Shown is { } convoy
				? COwnConvoyText.RemovalTip(Localise, _simulation.State, convoy) : COwnConvoyText.Tip(Localise, "REMOVE_THIS");
		}
	}

	public override void _ExitTree()
	{
		LetGoOfTheMap();
		_mapView.Shading = null;
		_mapView.HatchSeas(Array.Empty<(int, Color)>(), 0f);
		_signs?.QueueFree();
		_signs = null;
	}

	/// <summary>A window of the mod's, put away; with another given it is a part of that one, at the place it declares there.</summary>
	private CGuiWindow? Window(string name, CGuiWindow? of)
	{
		if (_context.Types.FindWindow(name) is null || CGuiWindow.Create(_context, name) is not { } window)
		{
			return null;
		}
		(of ?? (Control)this).AddChild(window);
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

	/// <summary>Whether the game has the mode: one of its choices is on and the mod declares its tools.</summary>
	public bool HasMode => _tools is not null && (IsOffered || OffersSeas);

	private bool InItsMode => _mapView.Mode == CMapView.MapMode.Convoy;

	/// <summary>The map mode before this one; the Naval one, whose list has it, where the game came up in it.</summary>
	private CMapView.MapMode _modeBefore = CMapView.MapMode.Naval;

	private void LeaveTheMode()
	{
		_mapView.ClearCustom();
		_mapView.Mode = _modeBefore;
	}

	/// <summary>A tool's button: the tool taken, or put down where it is in hand.</summary>
	private void Toggle(bool inHand, Action take)
	{
		if (inHand)
		{
			PutDown();
		}
		else
		{
			take();
		}
	}

	/// <summary>Convoys taken away, each by a click.</summary>
	private void BeginRemove()
	{
		if (!IsOffered)
		{
			return;
		}
		TakeTheMap();
		_made = "";
		_drawing.BeginRemove();
		Show();
	}

	/// <summary>The tool put down, the map staying in its mode.</summary>
	private void PutDown()
	{
		CloseWarning();
		_made = "";
		_drawing.Browse();
		Show();
	}

	/// <summary>A new convoy drawn, the map put in the convoy mode first where it is in another.</summary>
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

	/// <summary>The map let go, as it goes to another mode or under a screen.</summary>
	public void PutAway()
	{
		_drawing.End();
		LetGoOfTheMap();
		CloseWarning();
		Tint(force: true);
		ShowPart();
	}

	private void TakeTheMap()
	{
		if (!InItsMode)
		{
			_mapView.ClearCustom();
			_mapView.Mode = CMapView.MapMode.Convoy;
		}
		// A unit still selected would take the right click that is the tool's.
		_mapView.ClearSelection();
		HoldTheMap();
	}

	/// <summary>The mouse over the map and the layer that is drawn on, held for as long as the map is in the mode.</summary>
	private void HoldTheMap()
	{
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
		_made = "";
		_under = new List<int>();
		_picker.Clear();
		_pickerMade = (EConvoyDrawing.Off, -1, -1);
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
		else if (_drawing.Stage is EConvoyDrawing.Browse or EConvoyDrawing.Remove)
		{
			// The country's own by the harbour that tells them apart; the automatic ones have their arrows alone.
			foreach (CConvoy convoy in _drawing.Pickable.Where(convoy => CConvoyDrawing.MayRemove(_simulation.State, convoy) == EConvoyRemoval.May))
			{
				int far = CConvoyDrawing.FarEnd(convoy);
				if (!harbours.Exists(port => port.Item1 == far))
				{
					harbours.Add((far, PlaceOf(far), ToGodot(CConvoyMapColours.Of(convoy.IsSupply))));
				}
			}
		}
		MakePicker();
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
		ShowTools();
		ShowPart();
		if (_drawing.Stage == EConvoyDrawing.Seas)
		{
			ShowSeasStrip();
		}
		if (_strip is null || _drawing.Shown is null)
		{
			return;
		}
		if (_strip.TryFindElement("title") is CGuiTextBox title)
		{
			title.Text = COwnConvoyText.Title(Localise, _simulation.State, _drawing);
		}
		if (_strip.TryFindElement("hint") is CGuiTextBox hint)
		{
			hint.Text = COwnConvoyText.Hint(Localise, _simulation.State, _drawing);
		}
		if (_removeShown is not null)
		{
			_removeShown.Visible = IsOffered;
			_removeShown.Disabled = _drawing.Shown is { } shown && CConvoyDrawing.MayRemove(_simulation.State, shown) != EConvoyRemoval.May;
		}
	}

	/// <summary>
	/// The window as high as what is open in it: the brushes, the convoy shown or neither. The mod declares a background for
	/// each, and the window has the size of the one shown - by which it is dragged, and held on the screen as it grows.
	/// </summary>
	private void ShowPart()
	{
		if (_tools is null)
		{
			return;
		}
		bool seas = _seas is not null && _drawing.Stage == EConvoyDrawing.Seas;
		bool shown = _strip is not null && _drawing.Shown is not null;
		if (_seas is not null)
		{
			Put(_seas, seas);
		}
		if (_strip is not null)
		{
			Put(_strip, shown);
		}
		string wanted = seas ? "background_seas" : shown ? "background_shown" : "background";
		if (_tools.TryFindIcon(wanted) is not { } ground)
		{
			return;
		}
		foreach (string name in new[] { "background", "background_seas", "background_shown" })
		{
			if (_tools.TryFindIcon(name) is { } one)
			{
				one.Visible = one == ground;
			}
		}
		if (_tools.Size != ground.Size)
		{
			_tools.Size = ground.Size;
			_tools.DragTo(_tools.GlobalPosition);
		}
	}

	/// <summary>The bar of the mode's tools: the one in hand framed, and where no strip stands under it what a click does, or what the last one did.</summary>
	private void ShowTools()
	{
		if (_tools is null)
		{
			return;
		}
		ShowTool("new", IsOffered, _drawing.Stage is EConvoyDrawing.PickStart or EConvoyDrawing.PickEnd);
		ShowTool("remove", IsOffered, _drawing.Stage == EConvoyDrawing.Remove);
		ShowTool("seas", OffersSeas, _drawing.Stage == EConvoyDrawing.Seas);
		if (_tools.TryFindElement("hint") is CGuiTextBox hint)
		{
			hint.Text = _made.Length > 0 && _drawing.Stage != EConvoyDrawing.PickEnd ? _made : COwnConvoyText.Next(Localise, _simulation.State, _drawing);
		}
	}

	/// <summary>The lines and discs of the convoys a click may take, made again as the convoys, the tool or the day changes.</summary>
	private void MakePicker()
	{
		(EConvoyDrawing, int, long) now = (_drawing.Stage, _player.ConvoyChanges, _simulation.State.TotalHours / CGameState.HoursPerDay);
		if (now == _pickerMade)
		{
			return;
		}
		_pickerMade = now;
		_picker.Clear();
		foreach (CConvoy convoy in _drawing.Pickable)
		{
			// Supplies beside resources on the same way, as their arrows are.
			int shift = convoy.IsSupply ? CConvoyArrows.SupplyShift : 0;
			System.Numerics.Vector2 disc = CConvoyWayLine.PlaceOf(_simulation.State, CConvoyDrawing.FarEnd(convoy), _map.NavalBasePositions);
			List<System.Numerics.Vector2> line = convoy.Path.Count < 2 ? new() : CConvoyWayLine.Through(
				CConvoyWayLine.Corners(_simulation.State, convoy.Path, _map.NavalBasePositions, _map.Width));
			_picker.Add(convoy.Id, disc, line.Select(point => point + new System.Numerics.Vector2(shift, shift)).ToList());
		}
	}

	/// <summary>The convoys at a point of the screen, the one meant first.</summary>
	private List<int> ConvoysAt(Vector2 screen)
	{
		float scale = _mapView.View.Zoom;
		if (scale <= 0f || GetViewport().GuiGetHoveredControl() is not null)
		{
			return new List<int>();
		}
		(float x, float y) = _mapView.WorldAt(screen);
		return _picker.At(new System.Numerics.Vector2(x - 0.5f, y - 0.5f), DiscReach / scale, LineReach / scale, _map.Width);
	}

	private CConvoy? Find(int id) => _player.Convoys.Find(convoy => convoy.Id == id);

	/// <summary>The convoy under the pointer: lit, and what it is said.</summary>
	private void PointAtConvoy(bool force)
	{
		List<int> under = ConvoysAt(_mouse);
		int sea = under.Count == 0 && _drawing.Stage == EConvoyDrawing.Browse && OffersSeas && GetViewport().GuiGetHoveredControl() is null
			? _mapView.HoveredProvince : 0;
		if (!force && sea == _pointed && under.SequenceEqual(_under))
		{
			return;
		}
		_under = under;
		_pointed = sea;
		CConvoy? convoy = under.Count > 0 ? Find(under[0]) : null;
		_said = convoy is not null ? COwnConvoyText.AtConvoy(Localise, _simulation.State, _drawing, convoy, under.Count - 1)
			: sea != 0 ? CSeaMarkText.AtPointer(Localise, _simulation.State, _player, _drawing.DangerFrom(sea), sea) : "";
		// One shown stays lit, whatever the pointer is on.
		CConvoy? lit = _drawing.Shown ?? convoy;
		CColor colour = _drawing.Stage == EConvoyDrawing.Remove ? CConvoyMapColours.Going : CConvoyMapColours.Way;
		_layer?.ShowWay(LineOf(lit?.Path ?? (IReadOnlyList<int>)Array.Empty<int>()), ToGodot(colour), lit is null ? 0 : CConvoyDrawing.FarEnd(lit));
	}

	/// <summary>A click on the convoys at a place: taken away with that tool, otherwise shown - the next of them where one is already.</summary>
	private void ClickConvoy()
	{
		if (_under.Count == 0)
		{
			_context.Sounds?.PlayUnlessPlaying(Interface.Sound.CSelectionSounds.Refused);
			return;
		}
		if (_drawing.Stage == EConvoyDrawing.Remove)
		{
			if (Find(_under[0]) is { } going)
			{
				TakeAway(going);
			}
			return;
		}
		int next = (_under.IndexOf(_drawing.Stage == EConvoyDrawing.Shown ? _drawing.ShownId : 0) + 1) % _under.Count;
		if (Find(_under[next]) is { } convoy)
		{
			_context.Sounds?.PlayUnlessPlaying("click");
			_made = "";
			_mapView.ClearSelection();
			_drawing.Show(convoy);
			Show();
		}
	}

	private void TakeAway(CConvoy convoy)
	{
		if (_drawing.Remove(convoy.Id) is not { } command)
		{
			return;
		}
		_context.Sounds?.PlayUnlessPlaying("click");
		string said = COwnConvoyText.Removed(Localise, _simulation.State, convoy);
		_simulation.Post(command);
		if (_drawing.Stage == EConvoyDrawing.Shown)
		{
			_drawing.Browse();
		}
		_made = said;
		Show();
	}

	/// <summary>The harbour under the pointer: what it says and the way to it, worked out anew only as it changes.</summary>
	private void Point(bool force = false)
	{
		if (_drawing.Stage == EConvoyDrawing.Seas)
		{
			PointAtSea(force);
			return;
		}
		if (_drawing.Stage is EConvoyDrawing.Browse or EConvoyDrawing.Shown or EConvoyDrawing.Remove)
		{
			PointAtConvoy(force);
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
		IReadOnlyList<int> path = _look?.Path ?? Array.Empty<int>();
		Vector2[] way = LineOf(path);
		CColor colour = _look is { } look && (look.Danger == EConvoyDanger.High || look.Avoided > 0) ? CConvoyMapColours.DangerousWay : CConvoyMapColours.Way;
		_layer?.ShowWay(way, ToGodot(colour), pointed);
	}

	/// <summary>What the map says at the pointer while the tool is out, or null while it is not and the map speaks for itself.</summary>
	public CTooltip? Tooltip => HasTool || _said.Length > 0 ? new CTooltip { Text = _said } : null;

	private static readonly int FrameSection = Debug.CFrameSections.Register("convoy tool");

	public override void _Process(double delta)
	{
		var started = Debug.CFrameSections.Start();
		Step();
		Debug.CFrameSections.Stop(FrameSection, started);
	}

	private void Step()
	{
		bool covered = ScreenOpen();
		bool offered = HasMode;
		if (!InItsMode)
		{
			_modeBefore = _mapView.Mode;
		}
		if (IsOut && (covered || !InItsMode || !offered))
		{
			PutAway();
		}
		else if (!IsOut && !covered && InItsMode && offered)
		{
			HoldTheMap();
			_drawing.Browse();
			Show();
		}
		if (_tools is not null)
		{
			Put(_tools, IsOut);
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
			if (_drawing.Stage != before || !LitAsDrawn() || !SameMarks(Marking.Marks) || _pickerMade.Changes != _player.ConvoyChanges)
			{
				Show();
				return;
			}
			// An hour that changed no harbour: the map's colours stand, and what is said of it is said anew.
			_executed = _simulation.Executed;
			Tint();
			MakePicker();
			ShowStrip();
			Point(force: true);
			return;
		}
		Point();
	}

	private void ShowTool(string name, bool offered, bool inHand)
	{
		if (_tools?.TryFindButton(name) is { } button)
		{
			button.Visible = offered;
			button.Chosen = offered && inHand;
		}
		if (_tools?.TryFindIcon(name + "_chosen") is { } frame)
		{
			frame.Visible = offered && inHand;
		}
	}

	/// <summary>
	/// The mouse over the map in the mode. With a tool in hand the left button's clicks are its own, and the right button and
	/// Escape take a step back; with none only a click on a convoy is, and the rest goes to the map as ever.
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
		if (@event is InputEventMouseMotion moved)
		{
			_mouse = moved.Position;
		}
		if (_drawing.Stage is EConvoyDrawing.Browse or EConvoyDrawing.Shown)
		{
			return BrowseInput(@event);
		}
		switch (@event)
		{
			case InputEventMouseMotion:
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
			case InputEventMouseButton { ButtonIndex: MouseButton.Left } left:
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

	/// <summary>The mouse with no tool in hand.</summary>
	private bool BrowseInput(InputEvent @event)
	{
		bool shown = _drawing.Stage == EConvoyDrawing.Shown;
		switch (@event)
		{
			case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } left when ConvoysAt(left.Position).Count > 0:
				_press = left.Position;
				return true;
			case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } left when _press is { } down:
				_press = null;
				if (left.Position.DistanceTo(down) <= ClickSlack)
				{
					_mouse = left.Position;
					Point();
					ClickConvoy();
				}
				return true;
			case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } when shown:
				// Beside every convoy: the one shown is let go, and the click is the map's.
				PutDown();
				break;
			case InputEventMouseButton { ButtonIndex: MouseButton.Right } right when shown:
				if (!right.Pressed)
				{
					PutDown();
				}
				return true;
			case InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape } when shown:
				PutDown();
				return true;
		}
		return _plansInput?.Invoke(@event) ?? false;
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
		if (_drawing.Stage == EConvoyDrawing.Remove)
		{
			ClickConvoy();
			return;
		}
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
