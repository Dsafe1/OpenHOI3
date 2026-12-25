using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Content.Map;
using OpenHOI3.Gfx;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Map;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;
using OpenHOI3.Ui;

namespace OpenHOI3.Map;

/// <summary>
/// The markers of the land battles the player has a part in: a round badge half way between
/// the two sides' first units, green, yellow or red by how the battle goes for him,
/// pointing the way of the attack and carrying the attacker's share of the two sides'
/// strength. A click on one brings the battle's window up. A child of the counters, so
/// its coordinates are map pixels. See <c>docs/mechanics/combatview.md</c>, section 8.
/// Where a mod declares the marker, its declaration is drawn in the badge's place.
/// </summary>
public partial class CBattleMarkers : Node2D
{
	/// <summary>
	/// Where the badge's round part is in its picture and how much of the picture it
	/// fills, from the picture's middle. Measured on the picture.
	/// </summary>
	private static readonly Vector2 BadgeMiddle = new(0f, -0.06f);
	private const float BadgeShare = 0.58f;

	/// <summary>How high a line of the number is, in the badge's half sides. Measured on a screenshot of the original.</summary>
	private const float NumberHeight = 0.8f;

	/// <summary>How far under the middle of the badge's round part the middle of the number's line is, in lines. Measured likewise.</summary>
	private const float NumberDrop = 0.1f;

	/// <summary>Under this many pixels of the screen the number is not written.</summary>
	private const float LeastTextOnScreen = 5f;

	private sealed record Picture(CBillboardType Type, Texture2D Texture, CGuiFont? Font);

	private sealed record Marker(CCombat Combat, (int Province, int Nth) Key, Vector2 Place, float Turn, int Frame, string Text);

	/// <summary>
	/// Ours, where a mod's map look has the counters travel (<c>mapunits.md</c>, section 13): a marker whose sides' first units
	/// change travels to its new place with them. Null, it is there at once.
	/// </summary>
	public CCounterMotion? Motion { get; set; }

	private readonly CPointGlides<(int Province, int Nth)> _glides = new();
	private readonly HashSet<(int Province, int Nth)> _keys = new();

	/// <summary>Where a marker is drawn: on its way to its place, where it travels.</summary>
	private Vector2 PlaceOf(Marker marker) => _glides.Runs ? marker.Place + ShiftOf(marker.Key) : marker.Place;

	private Vector2 ShiftOf((int, int) key)
	{
		System.Numerics.Vector2 shift = _glides.ShiftOf(key);
		return new Vector2(shift.X, shift.Y);
	}

	private CMap _map = null!;
	private CGameState _state = null!;
	private Picture? _far;
	private Picture? _near;
	private Func<CUnit, Vector2>? _placeOf;
	private readonly List<Marker> _markers = new();
	private float _zoom = 1f;
	private Rect2 _view;

	/// <summary>The country the markers are shown for. A battle it has no part in has none.</summary>
	public CCountryTag? Player { get; set; }

	/// <summary>
	/// Ours: the name a mod declares a scene for in <c>interface/openhoi/scenes.txt</c> to draw the markers itself, in place
	/// of the billboard (<c>combatview.md</c>, section 8).
	/// </summary>
	public const string SceneName = "openhoi_battle_marker";

	/// <summary>The mod's scene drawing the markers, or null: the billboard drawn.</summary>
	private Control? _scene;

	private CGuiContext _gui = null!;

	private static readonly StringName BattlesMethod = "openhoi_battles";
	private static readonly StringName PlaceMethod = "openhoi_place";
	private static readonly StringName ReadyMethod = "openhoi_ready";
	private static readonly StringName ReachMeta = "openhoi_reach";

	/// <summary>
	/// Whether a mod declares the marker in the interface language (<c>uilanguage.md</c>, section 11.7), which stands before a
	/// scene; and the markers made of it, each for a battle in a province: the second there is another.
	/// </summary>
	private bool _declared;
	private readonly Dictionary<(int Province, int Nth), CUiMarkerSeat> _seats = new();
	private readonly List<CUiMarkerSeat> _going = new();

	/// <summary>The markers of the player's friends' battles, where the mod declares them: under these.</summary>
	private CAlliedBattleMarkers _allied = null!;
	private readonly List<(System.Numerics.Vector2, System.Numerics.Vector2)> _stand = new();

	/// <summary>The room the billboard and a scene's marker take of the screen, for those of friends to give way to.</summary>
	private static readonly Vector2 PlainSize = new(64f, 64f);

	/// <summary>The friend's battle whose marker is at a point of the map, or null: it is pointed at, and takes no press.</summary>
	public CAlliedBattle? AlliedAt(Vector2 point) => _allied.At(point, _zoom, Height(), Lean);

	/// <summary>Where the pointer is on the map, or null where it is on none of it: what a small marker opens under (<c>uilanguage.md</c>, section 11.7).</summary>
	public Func<Vector2?> Pointer { get; set; } = () => null;

	/// <summary>
	/// Whether a counter stands at a point of the map, asking nothing of the game: one that a marker opened under the pointer lies over keeps its
	/// own clicks, and the marker closes as the pointer goes to it.
	/// </summary>
	public Func<Vector2, bool> CounterAt { get; set; } = _ => false;

	/// <summary>Whether a marker opened under the pointer is still what is at a point: its small view's place, or else what of it lies over no counter.</summary>
	internal bool StaysOpen(CUiMarkerSeat opened, Vector2 point, Vector2 drawn) =>
		opened.Holds(drawn, far: true) || (opened.Holds(drawn) && !CounterAt(point));

	private readonly CMarkerPointer<CUiMarkerSeat> _pointer = new();

	/// <summary>Whether the camera is so near that the markers of two views stand open.</summary>
	private bool _nearView;

	/// <summary>The two views the markers have, as the first of them has it; null where the mod gives them one, or there is none.</summary>
	private CMarkerViews? Views()
	{
		foreach (CUiMarkerSeat seat in _seats.Values)
		{
			return seat.Views;
		}
		return null;
	}

	/// <summary>
	/// Each marker of two views sent the way the camera's height has it, or opened under the pointer, over its neighbours. The friend's one
	/// pointed at gives way to one of the player's own under the pointer.
	/// </summary>
	private void LookFrom(float height, double now)
	{
		if (Views() is not { } views)
		{
			return;
		}
		_nearView = views.IsNear(height, _nearView);
		_pointer.Take(!_nearView && Pointer() is { } point ? SeatAt(point) : null, now, views.Wait);
		foreach (CUiMarkerSeat seat in _seats.Values)
		{
			bool pointed = ReferenceEquals(seat, _pointer.Opened);
			seat.Look(_nearView || pointed, now);
			seat.ZIndex = pointed || (seat.ZIndex > 0 && !_nearView && seat.IsOpen) ? 1 : 0;
		}
		foreach (CUiMarkerSeat seat in _going)
		{
			seat.ZIndex = 0;
		}
	}

	/// <summary>The marker drawn at a point of the map: the one opened under the pointer, else the one drawn last.</summary>
	private CUiMarkerSeat? SeatAt(Vector2 point)
	{
		if (CLeanDraw.Place(Lean, point) is not ({ } drawn, _))
		{
			return null;
		}
		CUiMarkerSeat? opened = _pointer.Opened, found = null;
		foreach (CUiMarkerSeat seat in _seats.Values)
		{
			if (ReferenceEquals(seat, opened))
			{
				if (StaysOpen(seat, point, drawn))
				{
					return seat;
				}
			}
			else if (seat.Holds(drawn, far: !_nearView))
			{
				found = seat;
			}
		}
		return found;
	}

	/// <summary>A file of the mod's by its path in the game, for the scene's fonts and sounds.</summary>
	public string ModFile(string gameRelative) => _gui.Directories?.Resolve(gameRelative) ?? gameRelative;

	/// <param name="placeOf">Where a unit's counter stands, on the middle copy of the map.</param>
	public void Setup(CMap map, CGameState state, CGuiContext gui, CBillboardTypes billboards, Func<CUnit, Vector2> placeOf)
	{
		_map = map;
		_state = state;
		_gui = gui;
		_placeOf = placeOf;
		_far = Load(gui, billboards.Find(CBillboardTypes.CombatStatus));
		_near = Load(gui, billboards.Find(CBillboardTypes.CombatStatusClose));
		TextureFilter = TextureFilterEnum.LinearWithMipmaps;
		// The badge through the install's billboard.fx, as the original draws a plain billboard; its number in an item of
		// its own over it, which the effect does not draw.
		Material = CBillboardMaterial.Make(gui, billboards);
		_numbers = RenderingServer.CanvasItemCreate();
		_allied = new CAlliedBattleMarkers { Name = "Allied", StaysOpen = StaysOpen };
		_allied.Setup(map, state, gui);
		AddChild(_allied);
		_declared = gui.UiLanguage?.Set.FindMarker(SceneName) is not null;
		if (_declared)
		{
			// The billboard's effect is its own; and the markers keep to the map whatever hours run beside the frame.
			Material = null;
			ProcessMode = ProcessModeEnum.Always;
		}
		else
		{
			MakeScene(gui);
		}
	}

	/// <summary>Where the markers' numbers are written: a canvas item under this one, drawn over its badges.</summary>
	private Rid _numbers;

	public override void _Ready()
	{
		RenderingServer.CanvasItemSetParent(_numbers, GetCanvasItem());
		// A mod's scene is placed after the map view has moved its camera and leant its ground for the frame: placed
		// before, it stood where the camera had been the frame before, and shook as the map moved.
		ProcessPriority = 100;
	}

	public override void _Process(double delta)
	{
		if (_glides.Step((float)delta) && !_declared && _scene is null)
		{
			QueueRedraw();
		}
		if (!IsVisibleInTree())
		{
			return;
		}
		if (_declared)
		{
			LookFrom(Height(), CUiAnimator.Now);
			PlaceSeats();
		}
		else if (_scene is not null)
		{
			PlaceScene();
		}
		if (_allied.Declared)
		{
			StepAllied((float)delta);
		}
	}

	/// <summary>The friends' markers, told where the player's own stand this frame, which they give way to.</summary>
	private void StepAllied(float seconds)
	{
		float zoom = Mathf.Max(_zoom, 0.0001f);
		_stand.Clear();
		foreach (Marker marker in _markers)
		{
			CUiMarkerSeat? seat = _declared ? _seats.GetValueOrDefault(marker.Key) : null;
			Vector2 size = seat?.SizeIn(_nearView) ?? PlainSize, place = PlaceOf(marker);
			float lift = seat?.LiftAt(Height()) ?? 0f;
			for (int copy = -1; copy <= 1; copy++)
			{
				var here = new Vector2(place.X + copy * _map.Width, place.Y);
				if (_view.Grow(size.X / zoom).HasPoint(here) && CLeanDraw.Place(Lean, here) is ({ } at, float scale))
				{
					_stand.Add((new System.Numerics.Vector2(at.X * zoom, at.Y * zoom - lift * scale), new System.Numerics.Vector2(size.X * scale, size.Y * scale)));
					break;
				}
			}
		}
		_allied.Step(seconds, _zoom, Height(), _view, Lean, _stand, _pointer.Opened is null ? Pointer() : null);
	}

	/// <summary>
	/// The declared markers brought to the battles there are: one made for a new battle, each handed what it says of its own,
	/// and one whose battle is over let go. Run where the game may be read, with the billboards'.
	/// </summary>
	private void TellSeats()
	{
		var there = new HashSet<(int, int)>();
		foreach (Marker marker in _markers)
		{
			(int, int) key = marker.Key;
			there.Add(key);
			if (!_seats.TryGetValue(key, out CUiMarkerSeat? seat))
			{
				if (CUiMarkerSeat.Make(_gui, SceneName) is not { } made)
				{
					return;
				}
				_seats[key] = seat = made;
				AddChild(seat);
			}
			seat.Place = marker.Place;
			seat.Take(DataOf(marker));
		}
		foreach (((int, int) key, CUiMarkerSeat seat) in _seats.Where(each => !there.Contains(each.Key)).ToList())
		{
			_seats.Remove(key);
			_going.Add(seat);
			seat.Leave();
		}
	}

	/// <summary>What a marker's declaration reads as its <c>data</c> (<see cref="Content.Ui.Registry.CUiMarkerKinds"/>).</summary>
	private Dictionary<string, object> DataOf(Marker marker)
	{
		CCombat combat = marker.Combat;
		CCountry? attacker = CCombatViewText.Flag(_state, combat.Attacker) is { } a ? _state.Country(a) : null;
		CCountry? defender = CCombatViewText.Flag(_state, combat.Defender) is { } d ? _state.Country(d) : null;
		bool defends = Player is { } player && CCombatViewText.Defends(combat, player);
		return new Dictionary<string, object>
		{
			["attacker"] = attacker?.Tag.ToString() ?? "",
			["defender"] = defender?.Tag.ToString() ?? "",
			["attacker_flag"] = attacker?.FlagFile ?? "",
			["defender_flag"] = defender?.FlagFile ?? "",
			["share"] = CCombatViewText.Progress(CCombatViewText.Share(combat)) / 100.0,
			["ours"] = (defends ? 100 - CCombatViewText.Progress(CCombatViewText.Share(combat)) : CCombatViewText.Progress(CCombatViewText.Share(combat))) / 100.0,
			["percent"] = marker.Text,
			["good"] = marker.Frame == CCombatViewText.MarkerGood,
			["even"] = marker.Frame is not (CCombatViewText.MarkerGood or CCombatViewText.MarkerBad),
			["bad"] = marker.Frame == CCombatViewText.MarkerBad,
			["defends"] = defends,
			["turn"] = Math.Round(Mathf.RadToDeg(marker.Turn), 1),
		};
	}

	/// <summary>
	/// Each declared marker where its battle is as the camera has the map this frame, as large on the screen whatever the
	/// zoom, as far as the ground there leans; one out of the view hidden, which costs nothing.
	/// </summary>
	private void PlaceSeats()
	{
		_going.RemoveAll(seat => !IsInstanceValid(seat) || seat.IsQueuedForDeletion());
		foreach (((int, int) key, CUiMarkerSeat seat) in _seats)
		{
			PlaceSeat(seat, _glides.Runs ? ShiftOf(key) : Vector2.Zero);
		}
		foreach (CUiMarkerSeat seat in _going)
		{
			PlaceSeat(seat, Vector2.Zero);
		}
	}

	private float Height() => CMapCamera.HeightAt(_zoom, GetViewportRect().Size.Y);

	private void PlaceSeat(CUiMarkerSeat seat, Vector2 shift)
	{
		float zoom = Mathf.Max(_zoom, 0.0001f);
		Rect2 near = _view.Grow(seat.Span / zoom);
		for (int copy = -1; copy <= 1; copy++)
		{
			var here = new Vector2(seat.Place.X + shift.X + copy * _map.Width, seat.Place.Y + shift.Y);
			if (near.HasPoint(here) && CLeanDraw.Place(Lean, here) is ({ } at, float scale))
			{
				seat.Stand(at, scale / zoom, seat.LiftAt(Height()));
				return;
			}
		}
		seat.Visible = false;
	}

	public override void _ExitTree()
	{
		RenderingServer.FreeRid(_numbers);
	}

	/// <summary>
	/// The mod's scene, where it declares one: laid in the markers' own map pixels, taking no mouse - a click on a marker is
	/// still the engine's - run while the game's hours run beside the frame, reading nothing of the game, told this node by
	/// <c>openhoi_ready</c>.
	/// </summary>
	private void MakeScene(CGuiContext gui)
	{
		if (gui.WindowScenes.Find(SceneName) is not { } declared)
		{
			return;
		}
		Node? root = null;
		try
		{
			root = ResourceLoader.Load<PackedScene>(declared.Path, "PackedScene", ResourceLoader.CacheMode.Reuse)?.Instantiate();
		}
		catch (Exception e)
		{
			Content.CDiagnostics.Problem($"map: the battle markers' scene '{declared.Scene}' could not be loaded: {e.Message}; the billboard is drawn");
			return;
		}
		if (root is not Control scene)
		{
			root?.QueueFree();
			Content.CDiagnostics.Problem($"map: the battle markers' scene '{declared.Scene}' could not be loaded as a control; the billboard is drawn");
			return;
		}
		// The billboard's effect is the markers' own drawing, not the scene's.
		Material = null;
		scene.MouseFilter = Control.MouseFilterEnum.Ignore;
		scene.ProcessMode = ProcessModeEnum.Always;
		_scene = scene;
		AddChild(scene);
		// Placed as each frame is processed, after the camera has moved, so the markers keep to the map; the hours beside
		// the frame do not hold it, as it reads nothing of the game.
		ProcessMode = ProcessModeEnum.Always;
		if (scene.HasMethod(ReadyMethod))
		{
			scene.Call(ReadyMethod, this);
		}
	}

	/// <summary>The markers handed to the scene: each battle's two sides, its share and how it goes for the player.</summary>
	private void TellScene()
	{
		if (_scene is null || !_scene.HasMethod(BattlesMethod))
		{
			return;
		}
		var battles = new Godot.Collections.Array();
		foreach (Marker marker in _markers)
		{
			CCombat combat = marker.Combat;
			var battle = new Godot.Collections.Dictionary
			{
				["share"] = CCombatViewText.Progress(CCombatViewText.Share(combat)) / 100f,
				["text"] = marker.Text,
				["mood"] = marker.Frame == CCombatViewText.MarkerGood ? "good" : marker.Frame == CCombatViewText.MarkerBad ? "bad" : "even",
				["defends"] = Player is { } player && CCombatViewText.Defends(combat, player),
				["turn"] = marker.Turn,
				["province"] = combat.Province,
			};
			if (CCombatViewText.Flag(_state, combat.Attacker) is { } a && _state.Country(a) is { } ac && _gui.Shields.Flag(ac) is { } af)
			{
				battle["attacker"] = a.ToString();
				battle["attacker_flag"] = af;
			}
			if (CCombatViewText.Flag(_state, combat.Defender) is { } d && _state.Country(d) is { } dc && _gui.Shields.Flag(dc) is { } df)
			{
				battle["defender"] = d.ToString();
				battle["defender_flag"] = df;
			}
			battles.Add(battle);
		}
		_scene.Call(BattlesMethod, battles);
	}

	/// <summary>
	/// Where each marker stands now, for the scene: its place in the scene's own pixels - map pixels from the scene's
	/// corner, the scene laid over the view, as a control is drawn only where its rectangle shows - and the lean's scale
	/// there, a scale of nought for one out of the view; and the screen pixels to a map pixel.
	/// </summary>
	private Vector3[] _places = Array.Empty<Vector3>();

	private void PlaceScene()
	{
		if (_scene is null || !_scene.HasMethod(PlaceMethod))
		{
			return;
		}
		// One array kept, made again only as the markers' count changes: this runs every frame.
		if (_places.Length != _markers.Count)
		{
			_places = new Vector3[_markers.Count];
		}
		else
		{
			Array.Clear(_places);
		}
		Vector3[] places = _places;
		float reach = 40f / Mathf.Max(_zoom, 0.0001f);
		Rect2 over = _view.Grow(reach * 2f);
		// On whole map pixels: a control's place is snapped to whole units of its parent's, here the map's, which at a close
		// zoom are many screen pixels - the scene went in steps as the view moved while the places in it moved smoothly.
		over = new Rect2(over.Position.Floor(), over.Size.Ceil() + Vector2.One);
		_scene.Position = over.Position;
		_scene.Size = over.Size;
		for (int k = 0; k < _markers.Count; k++)
		{
			Vector2 place = PlaceOf(_markers[k]);
			for (int copy = -1; copy <= 1; copy++)
			{
				var here = new Vector2(place.X + copy * _map.Width, place.Y);
				if (_view.Grow(reach).HasPoint(here) && CLeanDraw.Place(Lean, here) is ({ } at, float scale))
				{
					places[k] = new Vector3(at.X - over.Position.X, at.Y - over.Position.Y, scale);
					break;
				}
			}
		}
		_scene.Call(PlaceMethod, places, _zoom);
	}

	private static Picture? Load(CGuiContext gui, CBillboardType? type)
	{
		if (type is null || type.TextureFile.Length == 0 || !gui.Textures.Exists(type.TextureFile)
			|| gui.Textures.LoadFromGamePath(type.TextureFile) is not { } texture)
		{
			return null;
		}
		return new Picture(type, texture, gui.Fonts.Find(type.Font));
	}

	/// <summary>Works out again which battles there are, where their markers go and what they say.</summary>
	public void Refresh()
	{
		_markers.Clear();
		_keys.Clear();
		if (Player is { } player && _placeOf is not null)
		{
			foreach (CCombat combat in _state.Combats)
			{
				// Only a battle on land has a marker, and not before its fourth hour.
				if (!CCombatViewText.HasMarker(combat) || !CCombatViewText.TakesPart(combat, player)
					|| combat.Attacker.Units.Count == 0 || combat.Defender.Units.Count == 0)
				{
					continue;
				}
				CUnit attacker = combat.Attacker.Units[0];
				Vector2 from = _placeOf(attacker);
				Vector2 to = _placeOf(combat.Defender.Units[0]);
				// The short way round: the east edge of the map is beside the west.
				to.X += Mathf.Round((from.X - to.X) / _map.Width) * _map.Width;

				long share = CCombatViewText.Share(combat);
				(int, int) key = (combat.Province, 0);
				while (!_keys.Add(key))
				{
					key.Item2++;
				}
				_markers.Add(new Marker(combat, key, (from + to) / 2f, Turn(attacker, to - from),
					CCombatViewText.MarkerFrame(share, CCombatViewText.Defends(combat, player)),
					CCombatViewText.MarkerText(share)));
			}
		}
		TellGlides();
		if (_placeOf is { } places)
		{
			_allied.Refresh(Player, places, Motion);
		}
		if (_declared)
		{
			TellSeats();
			return;
		}
		TellScene();
		QueueRedraw();
	}

	private void TellGlides()
	{
		if (Motion is not { } motion)
		{
			_glides.Clear();
			return;
		}
		_glides.Begin();
		foreach (Marker marker in _markers)
		{
			_glides.Tell(marker.Key, new System.Numerics.Vector2(marker.Place.X, marker.Place.Y), motion.WaySeconds, motion.LongestWay, _map.Width);
		}
		_glides.End();
	}

	/// <summary>
	/// How far the badge is turned from pointing north, clockwise on the screen: the way
	/// the attacker's first unit is going, or with nowhere to go the way to the defender.
	/// </summary>
	private float Turn(CUnit attacker, Vector2 towards)
	{
		if (attacker.Path.Count > 0 && attacker.Location > 0)
		{
			CMapPosition here = _map.Positions[attacker.Location];
			CMapPosition next = _map.Positions[attacker.Path[0]];
			return Mathf.Pi / 2f - CCounterLayout.Heading(here.X, here.Y, next.X, next.Y, _map.Width);
		}
		return towards == Vector2.Zero ? 0f : Mathf.Atan2(towards.X, -towards.Y);
	}

	/// <summary>The player's <c>counter_distance</c>: under it the near marker is drawn (mapunits.md, section 7).</summary>
	public Func<float> CounterDistance { get; set; } = () => CMapCamera.CounterDistance;

	/// <summary>The leant camera's view, where a mod's map look leans it; null draws flat (<see cref="CLeanDraw"/>).</summary>
	public OpenHOI3.Interface.Map.CLeanView? Lean { get; set; }

	public void ViewChanged(float zoom, Rect2 view)
	{
		_zoom = zoom;
		_view = view;
		QueueRedraw();
	}

	/// <summary>The marker's picture for the present view: one from close by and another from further off.</summary>
	private Picture? Current()
	{
		bool near = CMapCamera.IsNear(CMapCamera.HeightAt(_zoom, GetViewportRect().Size.Y), CounterDistance());
		return near ? _near ?? _far : _far ?? _near;
	}

	public override void _Draw()
	{
		RenderingServer.CanvasItemClear(_numbers);
		if (_scene is not null || _declared)
		{
			return;
		}
		if (Current() is not { } picture)
		{
			return;
		}
		float half = picture.Type.Scale;
		float frameWidth = picture.Texture.GetWidth() / (float)picture.Type.Frames;
		foreach (Marker marker in _markers)
		{
			int frame = Math.Clamp(marker.Frame, 0, picture.Type.Frames - 1);
			var source = new Rect2(frame * frameWidth, 0f, frameWidth, picture.Texture.GetHeight());
			Vector2 place = PlaceOf(marker);
			for (int copy = -1; copy <= 1; copy++)
			{
				var here = new Vector2(place.X + copy * _map.Width, place.Y);
				if (!_view.Grow(half).HasPoint(here) || CLeanDraw.Place(Lean, here) is not ({ } at, float scale))
				{
					continue;
				}
				DrawSetTransform(at, marker.Turn, new Vector2(scale, scale));
				DrawTextureRectRegion(picture.Texture, new Rect2(-half, -half, 2f * half, 2f * half), source);
				DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
				DrawNumber(picture, marker.Text, at + (BadgeMiddle * half * scale).Rotated(marker.Turn), half * scale);
			}
		}
	}

	/// <summary>Writes the number upright in the middle of the badge's round part.</summary>
	private void DrawNumber(Picture picture, string text, Vector2 middle, float half)
	{
		float lineHeight = NumberHeight * half;
		if (text.Length == 0 || picture.Font?.Font is not { } typeface || picture.Font.LineHeight <= 0f
			|| lineHeight * _zoom < LeastTextOnScreen)
		{
			return;
		}
		float scale = lineHeight / picture.Font.LineHeight;
		Vector2 size = typeface.GetStringSize(text, HorizontalAlignment.Left, -1f, picture.Font.Size);
		float width = size.X * scale * picture.Font.Narrowing;
		// The line a digit stands on is its ascent under the top of the line.
		var start = new Vector2(middle.X - width / 2f,
			middle.Y + (NumberDrop - 0.5f) * lineHeight + picture.Font.Ascent * scale);
		RenderingServer.CanvasItemAddSetTransform(_numbers, new Transform2D(0f, new Vector2(scale * picture.Font.Narrowing, scale), 0f, start));
		typeface.DrawString(_numbers, Vector2.Zero, text, HorizontalAlignment.Left, -1f, picture.Font.Size, picture.Font.Color);
		RenderingServer.CanvasItemAddSetTransform(_numbers, Transform2D.Identity);
	}

	private CCombat? BattleOf(CUiMarkerSeat seat)
	{
		foreach (Marker marker in _markers)
		{
			if (_seats.GetValueOrDefault(marker.Key) == seat)
			{
				return marker.Combat;
			}
		}
		return null;
	}

	/// <summary>The battle whose marker is at a point of the map, or null: of two that overlap, the one drawn later.</summary>
	public CCombat? At(Vector2 point)
	{
		bool own = _declared || _scene is not null;
		Picture? picture = Current();
		if (!IsVisibleInTree() || (picture is null && !own))
		{
			return null;
		}
		float half = picture?.Type.Scale ?? 0f;
		float reach = half * BadgeShare;
		if (_declared && Views() is not null)
		{
			return SeatAt(point) is { } seat ? BattleOf(seat) : null;
		}
		if (_declared)
		{
			CUiMarkerSeat? any = _seats.Values.FirstOrDefault();
			reach = (any?.Reach ?? 0f) / Mathf.Max(_zoom, 0.0001f);
			// It is pressed where it is drawn.
			point.Y += (any?.LiftAt(Height()) ?? 0f) / Mathf.Max(_zoom, 0.0001f);
		}
		// A scene's markers reach as far as it says, in screen pixels, about their place.
		if (_scene is not null)
		{
			reach = (float)_scene.GetMeta(ReachMeta, 24f) / Mathf.Max(_zoom, 0.0001f);
		}
		float x = Mathf.PosMod(point.X, _map.Width);
		CCombat? found = null;
		foreach (Marker marker in _markers)
		{
			Vector2 middle = own ? PlaceOf(marker) : PlaceOf(marker) + (BadgeMiddle * half).Rotated(marker.Turn);
			float across = Mathf.Abs(Mathf.PosMod(middle.X, _map.Width) - x);
			across = Mathf.Min(across, _map.Width - across);
			if (across * across + (middle.Y - point.Y) * (middle.Y - point.Y) <= reach * reach)
			{
				found = marker.Combat;
			}
		}
		return found;
	}
}
