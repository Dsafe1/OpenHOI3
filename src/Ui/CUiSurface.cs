using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Content;
using OpenHOI3.Content.Gui;
using OpenHOI3.Content.Ui;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Bindings;
using OpenHOI3.Interface.Ui.Decks;
using OpenHOI3.Interface.Ui.Draw;
using OpenHOI3.Interface.Ui.Hits;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Motion;
using OpenHOI3.Interface.Ui.Shapes;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tokens;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Ui;

/// <summary>
/// A declared window as Godot shows it (<c>docs/mechanics/uilanguage.md</c>, sections 11, 13.1, 16 and 19): the control,
/// first in its window and so under every element, that **draws the window's display list** through its canvas items
/// (<see cref="CUiCanvasPainter"/>), **owns its hit table** and takes the pointer for what is the mod's own - a <c>key</c>,
/// a plate that swallows the pointer - and **lays out the engine's elements** its window and the windows placed in it hold,
/// each where layout puts it, its face drawn by its style or its own picture by itself.
/// <para>**Pushed, never polled.** An element tells its surface it changed (<see cref="CGuiObject.Surface"/>); the surface
/// asks the one animator for the frame and, after the screens have written (<see cref="CUiAnimator"/>), compares what it
/// last saw: other words or another shown lay the window out again, another state eases its face to the new one, and
/// only the commands of the nodes that changed are made again - only the canvas items that hold them drawn again. A window
/// at rest runs no code in a frame.</para>
/// <para>**A switch restyles in place** (section 18): the tree's variants taken again under the new look, laid out,
/// painted; no element freed or made.</para>
/// </summary>
public partial class CUiSurface : Control, IUiMoving, IUiTips, Interface.Ui.Layout.IUiPictures
{
	private CUiClient _client = null!;
	private CGuiWindow _window = null!;
	private CGuiWindowType _type = null!;
	private CUiWindow _declared = null!;
	private string? _within;
	private CUiCanvasPainter? _painter;
	private CUiWindowConditions _conditions = null!;
	private CUiWindowSources _sources = null!;
	private CUiWindowAnchors _anchors = null!;

	private static readonly IReadOnlySet<string> NoStates = new HashSet<string>();

	private readonly List<CUiSeat> _seats = new();
	private readonly Dictionary<Control, CUiSeat> _seatOf = new();
	private readonly Dictionary<int, CUiNodeLife> _life = new();
	private readonly HashSet<CUiSeat> _told = new();
	private readonly HashSet<int> _active = new();
	private readonly Dictionary<int, CUiComputedStyle> _targets = new();

	private CUiTree _tree = null!;
	private CUiLayoutBuilder _layout = null!;
	private CUiBox _root = null!;
	private CUiDrawListBuilder _drawer = null!;
	private CUiDrawList _list = null!;
	private CUiHits _hits = null!;
	private bool _placing;
	private bool _rebuild;
	private double _now;
	private int _hover = -1;
	private int _held = -1;

	public CUiClient Client => _client;

	/// <summary>The look, on the ground the window stands on where what holds it - a list on a card - begins one (section 8.6).</summary>
	public CUiLook Look => _client.Look.On(_ground);

	private string _ground = "";

	/// <summary>The ground of what holds the window: that of the element of the next window out which it stands in, a row's its list's.</summary>
	private void FindGround()
	{
		_ground = "";
		if (!_client.Look.HasGrounds)
		{
			return;
		}
		var inside = new HashSet<Node>();
		for (Node? at = _window; at is not null; at = at.GetParent())
		{
			if (at != _window && at is CGuiWindow { OwnSurface: { } outer })
			{
				CUiSeat? held = outer._seats.FirstOrDefault(seat => inside.Contains(seat.Control));
				string ground = held is null ? "" : outer.NodeOf(held)?.Ground ?? "";
				_ground = ground.Length > 0 ? ground : outer._ground;
				return;
			}
			inside.Add(at);
		}
	}

	/// <summary>The <c>.gui</c> window it draws, by its type's name.</summary>
	public string WindowName => _type.Name;

	public CUiWindow Declaration => _declared;

	public CUiTree Tree => _tree;

	public CUiBox Root => _root;

	public IReadOnlyDictionary<int, CUiComputedStyle> Styles => _layout.Styles;

	public CUiHits Hits => _hits;

	public CUiDrawList DrawList => _list;

	public CUiCanvasPainter? Painter => _painter;

	public IReadOnlyList<CUiSeat> Seats => _seats;

	/// <summary>Where the <c>.gui</c> file and its screen put the window, in its parent's coordinates: the anchor <c>host</c>.</summary>
	public CUiRect Host { get; private set; }

	/// <summary>Where the window stands now, in its parent's coordinates.</summary>
	public CUiRect Placed { get; private set; }

	/// <summary>The scale from canvas units to the screen's pixels: the canvas's stretch times the interface's scale.</summary>
	public double PixelScale()
	{
		// With no screen - a headless run, whose window is of no size that means anything - a unit is a pixel.
		if (!IsInsideTree() || DisplayServer.GetName() == "headless")
		{
			return 1;
		}
		if (CUiLeanPane.Of(this) is { } plane)
		{
			return plane.Scale_;
		}
		float scale = GetViewport().GetFinalTransform().Scale.X;
		return scale > 0 ? scale : 1;
	}

	/// <summary>The canvas, in units: what the anchor <c>screen</c> is. Before the window is put up, as wide as the client knows it to be.</summary>
	public CUiRect Screen()
	{
		if (!IsInsideTree())
		{
			return new CUiRect(0, 0, _client.CanvasWidth, 1080);
		}
		Rect2 visible = CUiLeanPane.Canvas(this).GetVisibleRect();
		return new CUiRect(0, 0, visible.Size.X, visible.Size.Y);
	}

	public double CanvasWidth() => Screen().W;

	/// <summary>
	/// Made for a declared window, its tree built under the look chosen; the elements are then adopted
	/// (<see cref="Adopt"/>) and the window laid out (<see cref="Lay"/>).
	/// </summary>
	public void Setup(CUiClient client, CGuiWindow window, CGuiWindowType type, CUiWindow declared, string? within)
	{
		_client = client;
		_window = window;
		_type = type;
		_declared = declared;
		_within = within;
		Name = "UiSurface";
		MouseFilter = MouseFilterEnum.Stop;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		_conditions = new CUiWindowConditions(this);
		_sources = new CUiWindowSources(this);
		_anchors = new CUiWindowAnchors(this);
		_tree = client.TreeOf(declared, _conditions);
		foreach (CUiProp fact in declared.Props.Get("facts")?.Block?.All ?? CUiProps.Empty.All)
		{
			window.Publish(fact.Key, FactText(fact.Value, null));
		}
		_changedFacts.Clear();                              // what a fact begins with is no change of it: nothing plays, and sounds, for that
		if (window.LaidBy is null && declared.Props.Get("veil")?.Block is { } veil)
		{
			MakeVeil(veil);
		}
		window.VisibilityChanged += WindowShownOrHidden;
		window.ChildEnteredTree += PutIn;
		Watch();
	}

	// ---- what it depends on outside its own elements ------------------------------------------------------------------

	private double? _given;
	private double? _givenHeight;
	private bool _factChanged;
	private bool _follow;

	/// <summary>The elements a condition's <c>of</c> or a binding reads, and whether one asks where the pointer is.</summary>
	private readonly Dictionary<string, bool> _watched = new(StringComparer.OrdinalIgnoreCase);
	private readonly HashSet<string> _beside = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>The nodes whose face follows an element's states (<c>states_of</c>, section 9.4), by that element's name.</summary>
	private readonly Dictionary<string, List<CUiTreeNode>> _following = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>
	/// The width what holds the window gives it (section 11.2): a list its rows, a declared window one its screen put in it.
	/// The width last given a window of the name is what the next one is first laid out in, so a row is laid out once.
	/// </summary>
	/// <param name="tall">The height too, where what it stands in says one: laid out that high, whatever it holds.</param>
	public void Give(double width, double? tall = null)
	{
		if (_given is { } known && Math.Abs(known - width) < 0.01 && Math.Abs((_givenHeight ?? -1) - (tall ?? -1)) < 0.01)
		{
			return;
		}
		_given = width;
		_givenHeight = tall;
		_client.LastGiven[_type.Name] = width;
		if (OwnHeight() is { } height)
		{
			Size_(width, height);
			_rebuild = true;
			if (IsInsideTree())
			{
				_client.Animator(this).Want(this);
			}
		}
		else if (_stale)
		{
			_rebuild = true;                                // laid out with the look taken again, as it is seen
		}
		else if (_layout is not null)
		{
			Relayout(CUiAnimator.Now, restyled: false);
		}
	}

	/// <summary>Let off the width it was given: as wide as what it holds again, where a density places it as it comes and another in a column.</summary>
	private void AskAgain()
	{
		_given = _givenHeight = null;
		_client.LastGiven.Remove(_type.Name);
		_rebuild = true;
		_client.Animator(this).Want(this);
	}

	/// <summary>A fact published under the window, or one it stands in (<see cref="CGuiWindow.Publish"/>).</summary>
	public string? FactOf(string name) => _window.FactOf(name);

	/// <summary>What the window's page last gathered (section 13.3); null for a window of no page, or before it has.</summary>
	public CUiPageData? Data { get; private set; }

	/// <summary>The page's data handed over, another than before: laid out again in the animator's turn.</summary>
	public void TakeData(string json)
	{
		Data = CUiPageData.Read(json);
		FactChanged();
	}

	/// <summary>Whether a condition of the window asks which screens or pages are open.</summary>
	internal bool AsksWhatIsOpen { get; private set; }

	/// <summary>The facts that changed since the window was last looked at: what a node's own animation may begin on.</summary>
	private readonly HashSet<string> _changedFacts = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>A fact changed: laid out again in the animator's turn, whatever asks it with it.</summary>
	/// <param name="name">Which, where one was published: a node's <c>animate</c> with <c>on</c> that name plays.</param>
	public void FactChanged(string name = "")
	{
		_factChanged = true;
		if (name.Length > 0)
		{
			_changedFacts.Add(name);
			foreach (CUiSeat seat in _seats)
			{
				// A window in it with a surface of its own reads the facts of the one it stands in: a page docked in a screen.
				if (seat.Control is CGuiWindow { OwnSurface: { } inner } && IsInstanceValid(inner))
				{
					inner.FactChanged(name);
				}
			}
		}
		if (IsInsideTree())
		{
			_client.Animator(this).Want(this);
		}
	}

	/// <summary>The elements a condition's <c>of</c> or a binding names, whose every change lays the window out again; the windows its place names.</summary>
	private void Watch()
	{
		_watched.Clear();
		_beside.Clear();
		_measuresOthers = false;
		AsksWhatIsOpen = false;
		_following.Clear();
		_scrolls.Clear();
		_tables.Clear();
		_sliders.Clear();
		_views.Clear();
		_groups.Clear();
		_raisers.Clear();
		_walks.Clear();
		_walked = null;
		_animated.Clear();
		_worded.Clear();
		_edits.Clear();
		foreach (CUiTreeNode node in _tree.Nodes)
		{
			if (node.Kind.Name == "scroll")
			{
				_scrolls.Add(node);
			}
			if (node.Kind.Name == "table")
			{
				_tables.Add(node);
			}
			if (node.Kind.Name == "slider")
			{
				_sliders.Add(node);
			}
			if (node.Kind.Name == "view")
			{
				_views.Add(node);
			}
			if (node.Kind.Name == "group" && node.Props.Text("effect") is "lean" or "sway" or "with_scene")
			{
				_groups.Add(node);
			}
			FindRaiser(node);
			FindWorded(node);
			if (node.Props.Get("walk")?.IsTrue == true)
			{
				_walks.Add(node);
			}
			if (node.Props.Has("animate"))
			{
				_animated.Add(node);
			}
			if (node.Props.Text("states_of") is { Length: > 0 } followed)
			{
				if (!_following.TryGetValue(followed, out List<CUiTreeNode>? followers))
				{
					_following[followed] = followers = new List<CUiTreeNode>();
				}
				followers.Add(node);
			}
			foreach (CUiWhen when in node.Whens)
			{
				WatchOf(when.Conditions, node);
			}
			foreach (CUiStyle style in StyleChainOf(node))
			{
				foreach (CUiWhen when in style.Whens)
				{
					WatchOf(when.Conditions, node);
				}
				WatchBound(style.Props);                        // a layer's frame or colour, asked of an element
			}
			foreach (CUiProp prop in node.Props.All)
			{
				if (prop.Key == "flag_of")
				{
					_watched.TryAdd(prop.Value.Text, false);
				}
				if (prop.Value.Text.Contains(':') && Beside(prop.Value.Text))
				{
					_measuresOthers = true;
				}
			}
			WatchBound(node.Props);
		}
		FindPlates();
		HearKeys();
		foreach (CUiProp prop in _declared.Props.Get("place")?.Block?.All ?? CUiProps.Empty.All)
		{
			Beside(prop.Value.Text);
		}
		_client.KeepStandsBy(this, IsInsideTree());
	}

	/// <summary>Whether it stands beside another window, or measures from one: the few that are told of every window laid out or moved.</summary>
	internal bool StandsBy => _beside.Count > 0;

	/// <summary>Whether it is among the ones the client keeps for that, and for their words (<see cref="CUiClient.WithWords"/>): the client's to set.</summary>
	internal bool KeptByStanding { get; set; }

	internal bool KeptByWords { get; set; }

	/// <summary>The elements a style's or a node's keys are bound to, found once for as long as the files' reading stands.</summary>
	private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<CUiProps, HashSet<string>> ElementsBound = new();

	/// <summary>The elements that keys are bound to, however deep in blocks they stand, watched for another value.</summary>
	private void WatchBound(CUiProps props)
	{
		foreach (string element in ElementsBound.GetValue(props, BoundIn))
		{
			_watched.TryAdd(element, false);
		}
	}

	private static HashSet<string> BoundIn(CUiProps props)
	{
		var bound = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (CUiProp prop in props.All)
		{
			foreach (CUiBinding binding in prop.Value.Bindings)
			{
				if (binding.Source == "element")
				{
					int dot = binding.Path.LastIndexOf('.');
					bound.Add(dot < 0 ? binding.Path : binding.Path[..dot]);
				}
			}
			if (prop.Value.Block is { } block)
			{
				bound.UnionWith(BoundIn(block));
			}
		}
		return bound;
	}

	/// <summary>Whether something in the window, not only its place, measures from another window.</summary>
	private bool _measuresOthers;

	/// <summary>The windows an expression measures from, kept; whether it does from any.</summary>
	private bool Beside(string expression)
	{
		bool any = false;
		foreach (System.Text.RegularExpressions.Match match in System.Text.RegularExpressions.Regex.Matches(expression, @"\bwindow:([\w/]+)|\bnode:(\w+)/"))
		{
			_beside.Add(match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value);
			any = true;
		}
		return any;
	}

	private IReadOnlyList<CUiStyle> StyleChainOf(CUiTreeNode node) => node.Props.Text("style") is { Length: > 0 } name
		? new CUiStyleSheet(Look, _sources, _client.StyleChains).Chain(name) : Array.Empty<CUiStyle>();

	/// <summary>
	/// What a condition or a binding could read of an element, as one text: another, and the window is laid out again. The
	/// pointer's coming and going is left out where none asks it, so that a key others depend on is lit without a layout.
	/// </summary>
	private string ReadOf(CUiSeat seat, bool pointer)
	{
		IEnumerable<string> states = StatesOf(seat.Control).Where(state => pointer || state is not ("hover" or "held")).Order(StringComparer.Ordinal);
		return string.Join('\u001f', FrameOf(seat.Control), seat.Control is CGuiListBox list ? list.Count : 0, WordsOf(seat.Control),
			ValueOf(seat, "value"), ValueOf(seat, "country"), ValueOf(seat, "colour"), Shows(seat) ? "" : "hidden", string.Join(',', states));
	}

	/// <param name="own">The node the condition stands on, which it asks where it names no other.</param>
	private void WatchOf(CUiProps conditions, CUiTreeNode own)
	{
		AsksWhatIsOpen |= conditions.Has("screen_open") || conditions.Has("page_open");
		if (conditions.Text("shows") is { Length: > 0 } shows)
		{
			_watched.TryAdd(shows, false);
		}
		if (conditions.Text("of") is { Length: > 0 } of)
		{
			_watched[of] = _watched.GetValueOrDefault(of) || conditions.Text("state") is "hover" or "held";
		}
		else if (own.IsElement && (conditions.Has("frame") || conditions.Has("rows") || conditions.Has("rows_over")))
		{
			_watched.TryAdd(own.Name, false);               // its states are its style's own to follow
		}
		foreach (CUiProp prop in conditions.All)
		{
			if (prop.Key == "not" && prop.Value.Block is { } inner)
			{
				WatchOf(inner, own);
			}
		}
	}

	/// <summary>A window it stands beside is drawn elsewhere: placed again, in the animator's turn.</summary>
	internal void OtherMoved(string name)
	{
		if (_beside.Contains(name) && IsInsideTree())
		{
			_follow = true;
			_factChanged |= _measuresOthers;
			_client.Animator(this).Want(this);
		}
	}

	/// <summary>Whether the declaration places a window of the files' top level by that name, for whoever makes it to put in.</summary>
	/// <param name="holder">The window it is put in, where that is one laid out by this surface and not its own.</param>
	public bool PutsIn(string window, string? holder = null) => _client.Set.PutIn.Contains($"{holder ?? _type.Name}/{window}");

	/// <summary>A window laid out by this surface, whose screen may put others in it as it may in the surface's own.</summary>
	public void Holds(CGuiWindow window, string name) => window.ChildEnteredTree += child => PutIn(child, name);

	/// <summary>
	/// A window its screen put in this one (section 11.2) that the declaration places: seated as an element is, laid out
	/// where its node stands and drawn by its own surface - or as its files have it, where nothing declares it.
	/// </summary>
	private void PutIn(Node child) => PutIn(child, _type.Name);

	private void PutIn(Node child, string holder)
	{
		if (child is not CGuiWindow { GuiType: { } type } window || _seatOf.ContainsKey(window) || !PutsIn(type.Name, holder))
		{
			return;
		}
		Adopt(holder, type.Name, window);
		Callable.From(() =>
		{
			// Not while the tree is adding it.
			if (IsInstanceValid(this) && _seatOf.TryGetValue(window, out CUiSeat? seat) && NodeOf(seat) is { } node)
			{
				UnderLaterWindows(window, node);
			}
		}).CallDeferred();
		_rebuild = true;
		_client.Animator(this).Want(this);
	}

	// ---- what its screen makes at a place (section 11.4) -----------------------------------------------------------------

	private readonly List<(CUiPlacedItem Item, Control Control)> _placed = new();
	private int _placedCount;
	private bool _grown;

	/// <summary>
	/// An element its screen made, put at a place the declaration has: a child of that place's node, laid out and drawn as
	/// one the declaration names. Added to the window that holds the place; false where the declaration has no such place,
	/// and it is left where its screen puts it.
	/// </summary>
	public bool PutAtPlace(Control element, CGuiWindow holder, string place, Vector2? offset)
	{
		string window = holder.GuiType?.Name ?? _type.Name;
		string? kind = element switch
		{
			CGuiWindow => "window",
			CGuiButton { IsCheckbox: true } => "checkbox",
			CGuiButton => "button",
			CGuiIcon => "icon",
			CGuiTextBox => "text",
			_ => null,
		};
		if (kind is null || !_tree.Elements.Contains(place))
		{
			return false;
		}
		// Known by a number of its own, never used again: a list of markers is made anew at every filter.
		string name = $"{place}#{++_placedCount}";
		var item = new CUiPlacedItem(window, place, name, kind) { Offset = offset is { } at ? (at.X, at.Y) : null };
		_placed.Add((item, element));
		holder.AddChild(element);
		Adopt(window, name, element);
		element.TreeExited += () => Callable.From(LetGo).CallDeferred();
		Grown();
		return true;
	}

	/// <summary>
	/// What a screen put at a place stands in it in this order, whatever order it was put there in: rows made as they come into
	/// view, the first of them at the top.
	/// </summary>
	public void Arrange(IReadOnlyList<Control> elements)
	{
		var order = new Dictionary<Control, int>(ReferenceEqualityComparer.Instance);
		for (int i = 0; i < elements.Count; i++)
		{
			order[elements[i]] = i;
		}
		List<int> held = Enumerable.Range(0, _placed.Count).Where(i => order.ContainsKey(_placed[i].Control)).ToList();
		var sorted = held.Select(i => _placed[i]).OrderBy(placed => order[placed.Control]).ToList();
		bool changed = false;
		for (int i = 0; i < held.Count; i++)
		{
			changed |= !ReferenceEquals(_placed[held[i]].Control, sorted[i].Control);
			_placed[held[i]] = sorted[i];
		}
		if (changed)
		{
			Grown();
		}
	}

	/// <summary>
	/// How high a named part may grow with the window kept on the screen: from its top to the screen's foot, less what stands
	/// under it in the window. Null where the window has no such part, or was not laid out yet.
	/// </summary>
	public float? RoomFor(string part)
	{
		if (_layout is null || _stale || PartRect(part) is not { } rect)
		{
			return null;
		}
		double under = Placed.Bottom - rect.Bottom;
		return (float)(Screen().H - rect.Y - under);
	}

	/// <summary>Whatever was put at a place and is freed, or was taken elsewhere, let go.</summary>
	private void LetGo()
	{
		if (!IsInstanceValid(this))
		{
			return;
		}
		int before = _placed.Count;
		for (int i = _placed.Count - 1; i >= 0; i--)
		{
			Control control = _placed[i].Control;
			if (IsInstanceValid(control) && !control.IsQueuedForDeletion() && control.GetParent() is not null)
			{
				continue;
			}
			_placed.RemoveAt(i);
			if (_seatOf.Remove(control, out CUiSeat? seat))
			{
				_seats.Remove(seat);
				_told.Remove(seat);
			}
		}
		if (_placed.Count != before)
		{
			Grown();
		}
	}

	private void Grown()
	{
		_grown = true;
		_seatByNode.Clear();
		if (IsInsideTree())
		{
			_client.Animator(this).Want(this);
		}
	}

	/// <summary>The window's tree under the look: shared by every window of the declaration, until its screen puts something at a place of this one.</summary>
	private CUiTree TreeNow() => _placed.Count == 0 && _client.TreeOf(_declared, _conditions) is { Repeats.Count: 0 } shared ? shared
		: CUiTreeBuilder.Build(_client.Set, _declared, _conditions, _ => { }, Look, _placed.Select(placed => placed.Item).ToList(), Entries);

	/// <summary>What the window's <c>each</c>es repeat over now: its page's data (section 13.3).</summary>
	private CUiEntries Entries => new(Data, _sources, Look);

	/// <summary>
	/// The tree made again with what now stands at its places. The nodes that stayed keep their states and whatever is
	/// easing: what the declaration names is the same nodes in the same order, what a screen put there is known by its name, and
	/// what an <c>each</c> made by its entry's key.
	/// </summary>
	private void Grow()
	{
		CUiTree was = _tree;
		_tree = TreeNow();
		_seatByNode.Clear();
		var now = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		foreach ((string known, CUiTreeNode node) in Known(_tree))
		{
			now[known] = node.Id;
		}
		var moved = new Dictionary<int, int>();
		foreach ((string known, CUiTreeNode node) in Known(was))
		{
			if (now.TryGetValue(known, out int id))
			{
				moved[node.Id] = id;
			}
		}
		var lives = _life.ToList();
		_life.Clear();
		foreach ((int id, CUiNodeLife life) in lives)
		{
			if (moved.TryGetValue(id, out int to))
			{
				_life[to] = life;
			}
		}
		List<int> active = _active.Where(moved.ContainsKey).Select(id => moved[id]).ToList();
		_active.Clear();
		_active.UnionWith(active);
		_targets.Clear();
		_hover = moved.GetValueOrDefault(_hover, -1);
		_held = moved.GetValueOrDefault(_held, -1);
		Watch();
	}

	/// <summary>Every node of a tree by what it is known by from one making of it to the next.</summary>
	private static IEnumerable<(string Known, CUiTreeNode Node)> Known(CUiTree tree)
	{
		var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		foreach (CUiTreeNode node in tree.Nodes)
		{
			if (node.IsPlaced)
			{
				yield return (node.Name, node);
				continue;
			}
			int nth = counts.GetValueOrDefault(node.Entry);
			counts[node.Entry] = nth + 1;
			yield return ($"{node.Entry}.{nth}", node);
		}
	}

	private string _ownKeys = "";

	/// <summary>The keys the window declares for the <c>free</c> of a window it is put in, as they stand now (section 11.4).</summary>
	public CUiProps OwnKeys { get; private set; } = CUiProps.Empty;

	private void TakeOwnKeys()
	{
		var keys = new CUiProps(_tree.Root.EffectiveProps(_conditions).All
			.Where(prop => CUiLayoutBuilder.OwnKeys.Contains(prop.Key, StringComparer.OrdinalIgnoreCase)).ToList());
		string written = string.Join(" ", keys.All.Select(prop => $"{prop.Key}={prop.Value}"));
		if (written != _ownKeys)
		{
			_ownKeys = written;
			OwnKeys = keys;
			_window.TellSurface();
		}
	}

	// ---- the window's coming and going, and its veil (sections 14 and 16) ---------------------------------------------

	private CUiAnimationPlay.Spec? _motion;
	private double _motionStart;
	private bool _leaving;
	private bool _entered;
	private Vector2 _motionDelta;
	private CUiVeil? _veil;

	/// <summary>Whether its <c>leave</c> is playing: the window still drawn, taking no pointer, freed once it has played.</summary>
	public bool Leaving => _leaving;

	/// <summary>Whether it declares a way out, so that whoever hides it asks it to go first.</summary>
	public bool HasLeave => _declared.Props.Get("leave") is not null;

	/// <summary>Whether the tooltips of what is in it stand aside (<c>tooltips = aside</c>, section 11.3): over the minimap's corner.</summary>
	public bool TipsAside => _declared.Props.Text("tooltips") == "aside";

	/// <summary>One of the window's own animations, as its conditions have it now: an order given goes another way than one put away.</summary>
	private CUiAnimationPlay.Spec? Animation(string key) => CUiAnimationPlay.Read(Own(key), Look);

	private CUiValue? Own(string key) => (_tree is null ? _declared.Props : _tree.Root.EffectiveProps(_conditions)).Get(key) ?? _declared.Props.Get(key);

	/// <summary>How much later its <c>enter</c> begins for the rows over it in its list (<c>each_row</c>, section 14).</summary>
	private double RowDelay => !_leaving && _eachRow > 0 ? _eachRow * Math.Min(_row, 12) : 0;

	private double _eachRow;
	private int _row;

	private void MakeVeil(CUiProps veil)
	{
		string covers = veil.Text("covers", "screen");
		if (covers != "screen" && covers != "host" && covers != "view")
		{
			_client.NotBuilt("veil covers", "a veil covering a named window: it covers the screen");
			covers = "screen";
		}
		_veil = new CUiVeil(covers, VeilDark(veil),
			veil.Get("blur") is { } blur ? Look.NumberOf(blur) : 0);
		if (veil.Get("press") is { } press)
		{
			_veil.Pressed = () => Act(press, _tree.Root);
		}
		TakeVeil();
		_window.AddChild(_veil);
		_window.MoveChild(_veil, 0);
	}

	private double VeilDark(CUiProps veil) => veil.Get("dark") is { } dark ? Look.NumberOf(dark) : 0.45;

	/// <summary>The veil as the look has it: how dark, and towards the theme's <c>colour.veil</c> - black where it gives none.</summary>
	private void TakeVeil()
	{
		if (_veil is not null && _declared.Props.Get("veil")?.Block is { } veil)
		{
			_veil.Take(VeilDark(veil), _client.VeilColour);
		}
	}

	/// <summary>Whether its veil covers the whole screen: such a window stands over all the interface (<see cref="CGuiWindow.PutUp"/>).</summary>
	public bool CoversScreen => _veil is { Covers: "screen" };

	/// <summary>The veil made the window's first child, under the surface and every element: called once the surface is in.</summary>
	public void PutVeilUnder()
	{
		if (_veil is not null)
		{
			_window.MoveChild(_veil, 0);
		}
	}

	/// <summary>The window shown - its <c>enter</c> plays, unless it was shown quietly - or hidden, its motion let go.</summary>
	private void WindowShownOrHidden()
	{
		_deck?.Changed();
		if (!_window.Visible)
		{
			_stood = false;
			_shift = Vector2.Zero;
		}
		else
		{
			PlaceVeil();
		}
		TellPlace();
		PutOnTop();
		if (!IsInsideTree() || _leaving)
		{
			return;
		}
		if (_window.Visible && !_window.MotionHeld)
		{
			Come();
		}
		else if (!_window.Visible && _motion is not null)
		{
			_motion = null;
			ApplyMotion(CUiAnimFrame.Rest);
		}
	}

	/// <summary>
	/// A window that says <c>layer = top</c> comes over all else in what holds it as it is shown - drawn over it and first
	/// for the pointer -, wherever the files have it among them: the multiplayer menu over the main menu's panel.
	/// </summary>
	private void PutOnTop()
	{
		if (_window.Visible && _declared.Props.Text("layer") == "top" && _window.GetParent() is { } holder && holder.IsNodeReady()
			&& _window.GetIndex() < holder.GetChildCount() - 1)
		{
			holder.MoveChild(_window, -1);
		}
	}

	/// <summary>Its <c>enter</c> begun from its first pose, this frame.</summary>
	private void Come()
	{
		if (Animation("enter") is not { } enter)
		{
			return;
		}
		_motion = enter;
		_eachRow = Own("enter")?.Block?.Get("each_row") is { } each ? Look.NumberOf(each) : 0;
		_motionStart = CUiAnimator.Now;
		Sound(enter);
		ApplyMotion(CUiAnimationPlay.Sample(enter, 0, Placed, Look));
		_client.Animator(this).Want(this);
	}

	/// <summary>
	/// What the pointer is over asked again without its moving: Godot asks only as the mouse moves, so what a veil comes up
	/// over would stay lit and keep its tooltip up over the window until then, and what it leaves stay unlit.
	/// </summary>
	private void AskPointerAgain()
	{
		if (IsInsideTree())
		{
			GetViewport().UpdateMouseCursorState();
		}
	}

	/// <summary>
	/// Its <c>leave</c> begun where it stands: the window is held on the screen for its length, drawn going and taking no
	/// pointer, for whoever hides it to free it after (<see cref="CGuiWindow.GoDeclared"/>). Answers that length in
	/// seconds; nought where it declares none.
	/// </summary>
	public float Go()
	{
		if (_leaving)
		{
			return (float)Math.Max(0, CUiAnimationPlay.Length(_motion!) - (CUiAnimator.Now - _motionStart));
		}
		if (Animation("leave") is not { } leave)
		{
			return 0f;
		}
		double length = CUiAnimationPlay.Length(leave);
		if (double.IsInfinity(length) || length <= 0)
		{
			return 0f;
		}
		_leaving = true;
		_motion = leave;
		_motionStart = CUiAnimator.Now;
		_backing = false;
		Sound(leave);
		LeaveDeck();
		Quiet(_window);
		if (_veil is not null)
		{
			Callable.From(AskPointerAgain).CallDeferred();
		}
		_client.Animator(this).Want(this);
		return (float)length;
	}

	private readonly List<(Control Control, MouseFilterEnum Filter)> _quieted = new();

	/// <summary>A window hidden once its <c>leave</c> has played, or shown again before: at rest, taking the pointer as it did.</summary>
	public void StayAgain()
	{
		if (!_leaving)
		{
			return;
		}
		_leaving = false;
		_motion = null;
		_depthTo = -1;
		JoinDeck();
		foreach ((Control control, MouseFilterEnum filter) in _quieted)
		{
			if (IsInstanceValid(control))
			{
				control.MouseFilter = filter;
			}
		}
		_quieted.Clear();
		ApplyMotion(CUiAnimFrame.Rest);
	}

	/// <summary>The window and all in it let the pointer through: it is on its way out.</summary>
	private void Quiet(Control control)
	{
		_quieted.Add((control, control.MouseFilter));
		control.MouseFilter = MouseFilterEnum.Ignore;
		foreach (Node child in control.GetChildren())
		{
			if (child is Control inner)
			{
				Quiet(inner);
			}
		}
	}

	/// <summary>The motion played to the moment: answers whether it still moves.</summary>
	private bool Advance(double now)
	{
		if (_motion is not { } motion)
		{
			return false;
		}
		CUiAnimFrame frame = CUiAnimationPlay.Sample(motion, now - _motionStart - RowDelay, Placed, Look, _leaving);
		ApplyMotion(frame);
		if (!frame.Ended)
		{
			return true;
		}
		if (!_leaving)
		{
			_motion = null;
			ApplyMotion(CUiAnimFrame.Rest);
			if (_backing)
			{
				PutAtBack();
			}
		}
		return false;
	}

	/// <summary>
	/// What a motion does at a moment, done to the window itself, live: moved, faded, scaled and turned about its middle with
	/// everything in it - its elements too - and its veil kept over what it covers.
	/// </summary>
	private void ApplyMotion(CUiAnimFrame frame)
	{
		if (frame.PulseKey.Length > 0)
		{
			_client.NotBuilt("window motion", "a window's pulse: its other motions are played");
		}
		if (frame.Sweep != _sweep)
		{
			_sweep = frame.Sweep;
			SweepRules();
		}
		_frame = frame;
		Pose();
	}

	private CUiAnimFrame _frame = CUiAnimFrame.Rest;
	private CUiMotionOver? _over;
	private Rect2? _uncovered;

	/// <summary>How much narrower a window is as it is shut into its line, and the least of its height it is squeezed to: never nought, which no pointer or picture survives.</summary>
	private const double ShutNarrower = 0.05, LeastSqueeze = 0.012;

	/// <summary>How far past its plate a window grown from its strip is uncovered by the end: its shadow's reach.</summary>
	private const double ShadowReach = 60;

	/// <summary>The window drawn as its motion has it at the moment and its deck stands it.</summary>
	private void Pose()
	{
		CUiAnimFrame frame = _frame;
		var delta = new Vector2((float)frame.Dx, (float)frame.Dy) + DeckDelta();
		Rect2? uncovered = null;
		if (frame.Reveal < 1)
		{
			double share = Math.Max(0, frame.Reveal);
			CUiRect at = frame.RevealFrom switch
			{
				"strip" when _strip.H > 0 => new CUiRect(_strip.X - Placed.X, _strip.Y - Placed.Y, _strip.W, Math.Min(Placed.H, _spec?.Step ?? 0)),
				"bottom" => new CUiRect(0, Placed.H, Placed.W, 0),
				"left" => new CUiRect(0, 0, 0, Placed.H),
				"right" => new CUiRect(Placed.W, 0, 0, Placed.H),
				_ => new CUiRect(0, 0, Placed.W, 0),
			};
			var whole = new CUiRect(0, 0, Placed.W, Placed.H);
			CUiRect now = CUiRect.FromEdges(CUiMotion.Between(at.Left, whole.Left, share), CUiMotion.Between(at.Top, whole.Top, share),
				CUiMotion.Between(at.Right, whole.Right, share), CUiMotion.Between(at.Bottom, whole.Bottom, share));
			if (frame.RevealFrom == "strip")
			{
				// Its head goes with it from where the strip stood.
				delta += new Vector2((float)now.X, (float)now.Y);
				now = new CUiRect(0, 0, now.W, now.H);
			}
			now = now.Inflate(ShadowReach * share);
			uncovered = new Rect2((float)now.X, (float)now.Y, (float)now.W, (float)now.H);
		}
		Uncover(uncovered);
		_window.Position += delta - _motionDelta;
		_motionDelta = delta;
		float light = (float)((_spec?.Light(_depth) ?? 1) * (1 - frame.Shade));
		_window.Modulate = new Color(light, light, light, Buried ? 0f : (float)Math.Clamp(frame.Opacity, 0, 1));
		double squeezed = Math.Max(1 - frame.Shut, LeastSqueeze);
		if (frame.Scale != 1 || frame.Turn != 0 || frame.Shut > 0 || _window.Scale != Vector2.One || _window.RotationDegrees != 0)
		{
			_window.PivotOffset = new Vector2(_window.Size.X / 2f, (float)Level(frame.About));
			_window.Scale = new Vector2((float)(frame.Scale * (1 - ShutNarrower * frame.Shut)), (float)(frame.Scale * squeezed));
			_window.RotationDegrees = (float)frame.Turn;
		}
		if (CUiMotionOver.Has(frame))
		{
			if (_over is null)
			{
				_over = new CUiMotionOver();
				_window.AddChild(_over);
			}
			_window.MoveChild(_over, -1);
			_over.Show(frame, Plate(), (float)Level(frame.About), (float)squeezed);
		}
		else if (_over is { Visible: true })
		{
			_over.Visible = false;
		}
		PlaceVeil();
	}

	/// <summary>The outline of the window's plate: the first container drawn in a style, or all of the window.</summary>
	private IReadOnlyList<System.Numerics.Vector2> Plate()
	{
		foreach (CUiBox box in CUiDrawOrder.Walk(_root, _tree))
		{
			if (box.Node >= 0 && _layout.Styles.GetValueOrDefault(box.Node) is { Layers.Count: > 0 } style)
			{
				return style.Shape.Outline(box.Rect);
			}
		}
		return CUiShape.Rectangle.Outline(new CUiRect(0, 0, Placed.W, Placed.H));
	}

	/// <summary>The level a motion is about, down the window: a named node's middle, that of the element in a state, or its own.</summary>
	private double Level(string about)
	{
		if (about.Length > 0)
		{
			foreach (CUiTreeNode node in _tree.Nodes)
			{
				if ((node.Answers(about) || (node.IsElement && _life.TryGetValue(node.Id, out CUiNodeLife? life) && life.States.Contains(about)))
					&& _layout.Boxes.TryGetValue(node.Id, out CUiBox? box))
				{
					return box.Rect.CentreY;
				}
			}
		}
		return Placed.H / 2;
	}

	/// <summary>
	/// The window and all in it cut to what is uncovered, its shadow with it; null for all of it. Set on the renderer's item,
	/// since a control cuts at its own rectangle alone - and again as the control is drawn, which sets it back.
	/// </summary>
	private void Uncover(Rect2? shown)
	{
		if (shown is null && _uncovered is null)
		{
			return;
		}
		if (_uncovered is null)
		{
			_window.Draw += CutAgain;
		}
		_uncovered = shown;
		if (shown is null)
		{
			_window.Draw -= CutAgain;
			RenderingServer.CanvasItemSetClip(_window.GetCanvasItem(), false);
			RenderingServer.CanvasItemSetCustomRect(_window.GetCanvasItem(), true, new Rect2(Vector2.Zero, _window.Size));
			return;
		}
		CutAgain();
	}

	private void CutAgain()
	{
		if (_uncovered is { } shown)
		{
			RenderingServer.CanvasItemSetClip(_window.GetCanvasItem(), true);
			RenderingServer.CanvasItemSetCustomRect(_window.GetCanvasItem(), true, shown);
		}
	}

	private double _sweep = 1;

	/// <summary>Every rule with <c>sweep = yes</c> painted as far out as the motion has it, a text's room and all else as they stand.</summary>
	private void SweepRules()
	{
		if (_list is null)
		{
			return;
		}
		foreach (CUiTreeNode node in _tree.Nodes)
		{
			if (node.Props.Get("sweep")?.IsTrue == true)
			{
				_drawer.Repaint(_list, node.Id);
			}
		}
		Paint();
	}

	/// <summary>What holds the outermost window this one stands in: the country screen itself, its page and the map beside it.</summary>
	private Control? ViewOver()
	{
		Control? view = _window.GetParentControl();
		for (Control? at = view; at is not null; at = at.GetParentControl())
		{
			if (at is CGuiWindow)
			{
				view = at.GetParentControl();
			}
		}
		return view;
	}

	/// <summary>The veil over what it covers - the screen, the window's host or the view that holds it all - in the window's own coordinates.</summary>
	private void PlaceVeil()
	{
		if (_veil is null || !IsInsideTree())                 // the window is in the tree, and shown there, before this is
		{
			return;
		}
		Control? host = _veil.Covers == "view" ? ViewOver() : _window.GetParentControl();
		FollowVeilHost(host);
		Rect2 covered = GetViewport().GetVisibleRect();
		if (_veil.Covers != "screen" && host is not null)
		{
			covered = host.GetGlobalRect();
		}
		Transform2D back = _window.GetGlobalTransformWithCanvas().AffineInverse();
		Vector2 from = back * covered.Position, to = back * covered.End;
		_veil.Position = new Vector2(Math.Min(from.X, to.X), Math.Min(from.Y, to.Y));
		_veil.Size = (to - from).Abs();
		_veil.SetPixelScale(PixelScale());
	}

	private Control? _veilHost;

	/// <summary>
	/// The veil laid again whenever what holds the window moves or changes its size: a page is laid out to a resized canvas after
	/// the window over it is, in the same frame, and the veil had been laid over it as it was before.
	/// </summary>
	private void FollowVeilHost(Control? host)
	{
		if (host == _veilHost)
		{
			return;
		}
		if (_veilHost is not null && IsInstanceValid(_veilHost))
		{
			_veilHost.ItemRectChanged -= VeilHostMoved;
		}
		_veilHost = host;
		if (host is not null)
		{
			host.ItemRectChanged += VeilHostMoved;
		}
	}

	private void VeilHostMoved()
	{
		if (_window.Visible)                                // a hidden one is laid as it is shown
		{
			PlaceVeil();
		}
	}

	/// <summary>
	/// What a press does (section 13.5): an element's name pressed as a click of it; a block's actions in their order -
	/// <c>press</c> and <c>sound</c> are done, the rest are not built yet.
	/// </summary>
	private void Act(CUiValue action, CUiTreeNode? from)
	{
		if (action.Block is not { } block)
		{
			PressElement(action.Text);
			return;
		}
		foreach (CUiProp step in block.All)
		{
			switch (step.Key)
			{
				case "press":
					PressElement(step.Value.Text);
					break;
				case "sound":
					Play(Look.SoundOf(step.Value));
					break;
				case "set":
					Publish(step.Value.Block, from);
					break;
				case "act":
					_window.PageAct(FactText(step.Value, from), block.Get("value") is { } value ? FactText(value, from) : "");
					break;
				case "close":
					_window.WhenFree(() =>
					{
						_window.AskToClose();
						return true;
					});
					break;
				case "value":
					break;                                  // what `act` hands the page
				case "deck":
					if (step.Value.Text is "out" or "in")
					{
						TakeOut(step.Value.Text == "out");
					}
					else
					{
						MoveInDeck(step.Value.Text == "front");
					}
					break;
				case "open_screen":
					_window.WhenFree(() => _client.Context.OpenScreen?.Invoke(step.Value.Text) == true);
					break;
				case "toggle_screen":
					_window.WhenFree(() => _client.Context.ToggleScreen?.Invoke(step.Value.Text) == true);
					break;
				case "toggle_page":
					_window.WhenFree(() => _client.Context.TogglePage?.Invoke(step.Value.Text) == true);
					break;
				default:
					_client.NotBuilt("action " + step.Key, "the action " + step.Key + ": it does nothing");
					break;
			}
		}
	}

	/// <summary>Facts published under the window: an action's <c>set</c>, a key's <c>point</c>. A binding is written out as it stands.</summary>
	private void Publish(CUiProps? facts, CUiTreeNode? from, bool taken = true)
	{
		foreach (CUiProp fact in facts?.All ?? CUiProps.Empty.All)
		{
			_window.Publish(fact.Key, taken ? FactText(fact.Value, from) : "");
		}
	}

	private string FactText(CUiValue value, CUiTreeNode? from) => value.Form == EUiValueForm.Bool ? (value.IsTrue ? "yes" : "no")
		: value.Text.Contains('[') ? CUiBindingEval.Text(value.Text, from is null ? _sources : _sources.Within(from.Window), Look)
		: value.Text.Length == 0 && value.Form == EUiValueForm.Number ? value.Number.ToString(System.Globalization.CultureInfo.InvariantCulture) : value.Text;

	private void PressElement(string name)
	{
		if (SeatNamed(name)?.Control is CGuiButton button && IsInstanceValid(button))
		{
			button.PressFrom();
		}
		else if (PlacedAbout(name) is { } about)
		{
			about.PressFrom();
		}
		else
		{
			CDiagnostics.Problem($"interface language: window {_type.Name} presses '{name}', which is not a button it places");
		}
	}

	/// <summary>
	/// A button of a window beside this one, both put in another: <c>tools/select</c>, looked for in the window this one stands
	/// in, then in the one that one does. Its Cancel for a prompt that has none of its own.
	/// </summary>
	private CGuiButton? PlacedAbout(string name)
	{
		int slash = name.LastIndexOf('/');
		if (slash < 0)
		{
			return null;
		}
		for (Node? at = _window.GetParent(); at is not null; at = at.GetParent())
		{
			if (at is CGuiWindow holder && holder.FindWindow(name[..slash])?.TryFindButton(name[(slash + 1)..]) is { } button)
			{
				return button;
			}
		}
		return null;
	}

	private void Problem(string message) => CDiagnostics.Problem(message);

	/// <summary>Whether the declaration places an element of a window's by that name, in any variant.</summary>
	public bool Places(string element) => _tree.Elements.Contains(element);

	/// <summary>Whether the declaration has a <c>place</c> of that name, where its screen puts what it makes (section 11.4).</summary>
	public bool IsPlace(string name) => _tree.Nodes.Any(node => node.Kind.Name == "place" && node.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

	/// <summary>Whether a window placed in this one is laid out from the declaration: its node holds what is in it.</summary>
	public bool LaysOut(string window) => _tree.Nodes.Any(node => node.IsElement && node.Kind.Name == "window"
		&& node.Name.Equals(window, StringComparison.OrdinalIgnoreCase) && node.Children.Count > 0);

	/// <summary>An element made for the declaration, kept, and told to tell this surface of its changes.</summary>
	public void Adopt(string window, string name, Control control)
	{
		var seat = new CUiSeat(control, window, name) { DeclaredSize = control.Size, Home = control.GetParent() };
		_seats.Add(seat);
		_seatByNode.Clear();
		_seatOf[control] = seat;
		if (control is CGuiObject element)
		{
			element.Surface = this;
		}
		control.VisibilityChanged += () =>
		{
			if (!_placing && IsInstanceValid(control))
			{
				Told(seat);
			}
		};
	}

	private bool _odd;

	/// <summary>The states of the window itself, no element of its own: a row's place in its list.</summary>
	private HashSet<string> OwnStates()
	{
		var states = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		if (_odd)
		{
			states.Add("odd");
		}
		return states;
	}

	/// <summary>Which row of its list the window is, from nought: the state <c>odd</c> (section 9.3).</summary>
	public void Row(int index)
	{
		_row = index;
		bool odd = index % 2 == 0;
		if (odd == _odd)
		{
			return;
		}
		_odd = odd;
		if (_rebuild || _layout is null)
		{
			return;                                         // taken as it is built
		}
		HashSet<string> states = OwnStates();
		if (LifeOf(_tree.Root.Id).States.Contains("hover"))
		{
			states.Add("hover");                            // told by the pointer (CUiSurfacePlates)
		}
		if (Aim(_tree.Root, states))
		{
			_client.Animator(this).Want(this);
		}
	}

	/// <summary>The window laid out, its elements placed and its list made, now: as it is made, before it is first shown.</summary>
	public void Lay()
	{
		// A window as high as it says, in a width it was given - a row - is laid out once it is first seen: a list of a
		// hundred and fifty shows ten. What holds it needs only its size.
		if (OwnHeight() is { } height && (_given ??= _client.LastGiven.TryGetValue(_type.Name, out double last) ? last : null) is { } width)
		{
			Size_(width, height);
			_rebuild = true;
			return;
		}
		_now = CUiAnimator.Now;
		Build(_now);
	}

	/// <summary>Whether its declaration says how wide it is, whatever holds it would give it.</summary>
	internal bool SaysWidth => _declared.Props.Has("width");

	/// <summary>
	/// The height a window with no place of its own declares as a figure of the look alone - a sum of tokens too; null for any
	/// other, and where one of its <c>when</c>s may give it another.
	/// </summary>
	private double? OwnHeight() => _window.LaidBy is null && _givenHeight is null && _declared.Props.Get("place") is null
		&& _declared.Props.Get("height") is { } height && !_declared.Props.Every("when").Any(when => when.Block?.Has("height") == true)
		? Look.SettledNumberOf(height) : null;

	/// <summary>The window as large as it will be laid out, before it is.</summary>
	private void Size_(double width, double height)
	{
		Placed = new CUiRect(Placed.X, Placed.Y, width, height);
		_window.DeclaredSize = new Vector2((float)width, (float)height);
		_window.OffsetRight = _window.OffsetLeft + (float)width;
		_window.OffsetBottom = _window.OffsetTop + (float)height;
	}

	/// <summary>The canvas and its pixels it was last laid out for: put in the tree again on the same, it is not laid out again.</summary>
	private (double W, double H, double Scale) _laidFor;
	private bool _repaint;

	public override void _EnterTree()
	{
		_painter ??= new CUiCanvasPainter(_client, GetCanvasItem());
		TellPainter();
		_client.Made(this);
		_inView = CUiViewHold.Holds(this);
		JoinDeck();
		FollowCamera();
		_client.KeepStandsBy(this, inTree: true);
		CUiRect canvas = Screen();
		_rebuild |= _list is null || _laidFor != (canvas.W, canvas.H, PixelScale());
		_repaint = true;
		if (_beside.Count > 0)
		{
			_follow = true;                                 // what it stands beside may have moved while this was nowhere to hear of it
			_factChanged |= _measuresOthers;
		}
		TellPlace();
		PlaceVeil();                                        // what holds it now, or as large as that has become meanwhile
		_client.Animator(this).Want(this);
		// Its way in plays as it is first put up shown; later, each time it is shown again. A row taken out of its list and
		// put back as the list lays out again does not come in again.
		if (!_entered)
		{
			_entered = true;
			if (_window.IsVisibleInTree() && !_window.MotionHeld)
			{
				Come();
			}
			if (_veil is not null)
			{
				Callable.From(AskPointerAgain).CallDeferred();
			}
		}
	}

	public override void _ExitTree()
	{
		_client.Gone(this);
		_client.SwayClock?.Drop(this);
		LeaveDeck();
		FollowVeilHost(null);
		_painter?.Free();
		_painter = null;
	}

	// ---- what the elements tell ------------------------------------------------------------------------------------

	/// <summary>An element changed: looked at after the screens have written, in the animator's turn.</summary>
	public void ElementChanged(CGuiObject element)
	{
		if (_seatOf.TryGetValue(element, out CUiSeat? seat))
		{
			Told(seat);
		}
	}

	private void Told(CUiSeat seat)
	{
		if (_told.Add(seat) && IsInsideTree())
		{
			_client.Animator(this).Want(this);
		}
	}

	/// <summary>
	/// The frame's work, in the animator's turn: whatever the elements told, compared; laid out again where words or what
	/// is shown changed; each node whose face is easing or whose value is changing painted where it has got to. Answers
	/// whether anything still moves.
	/// </summary>
	public bool Resolve(double now)
	{
		_now = now;
		if (!IsVisibleInTree())
		{
			return false;                                   // what it was told is kept until it is seen (_Notification)
		}
		if (_painter is { Alive: > 0 } swelling && !_grown && !_rebuild && !_factChanged && !_follow && !_repaint && _told.Count == 0
			&& _active.Count == 0 && _motion is null && _deck is null && _scrolls.Count == 0 && _views.Count == 0)
		{
			swelling.Swell(now);                            // at rest but for a light that swells: one figure set, nothing made
			return true;
		}
		_deck?.Settle();
		if (_stale)
		{
			TakeLook();
		}
		if (_factChanged && !_grown && _client.TreeOf(_declared, _conditions).Repeats.Count > 0 && _tree.IsPast(Entries))
		{
			_grown = true;                                  // another list of the page's data, or another it repeats over
		}
		if (_grown)
		{
			_grown = false;
			_told.Clear();
			Grow();
			if (!_rebuild)
			{
				TakeElements();
				Relayout(now, restyled: false);
			}
		}
		if (_rebuild)
		{
			_rebuild = false;
			_told.Clear();
			Build(now);
		}
		bool layout = _factChanged;
		_factChanged = false;
		bool aimed = false;
		foreach (CUiSeat seat in _told)
		{
			if (!IsInstanceValid(seat.Control))
			{
				continue;
			}
			if (_watched.TryGetValue(seat.Name, out bool pointer) && ReadOf(seat, pointer) is var read && read != seat.Read)
			{
				seat.Read = read;
				layout = true;
			}
			if (seat.Control is CGuiIcon or CGuiButton && ((CGuiObject)seat.Control).NaturalSize is var natural && natural != seat.Natural)
			{
				layout = true;                              // another picture, of another size
			}
			if (seat.Control is CGuiWindow { OwnSurface: { } put } && (put.LaidSize != seat.PutSize || !ReferenceEquals(put.OwnKeys, seat.PutKeys)))
			{
				layout = true;                              // a window put in this one laid out to another size
			}
			if (seat.Control is CGuiIcon or CGuiButton && NodeOf(seat) is { } pictured && ((seat.Control is CGuiIcon && pictured.Props.Has("as"))
				|| (_layout.Styles.GetValueOrDefault(pictured.Id)?.Layers.Any(layer => layer.Own) == true && _layout.Boxes.ContainsKey(pictured.Id))))
			{
				_active.Add(pictured.Id);                   // drawn from its frame or its fill: painted again
			}
			if (seat.Control is CGuiListBox { WantedHeight: { } wanted } && wanted != seat.Natural.Y)
			{
				seat.Natural = new Vector2(0f, wanted);
				layout = true;                              // its screen has it higher, or lower
			}
			string? words = WordsOf(seat.Control);
			if (words != seat.Words)
			{
				seat.Words = words;
				layout |= !Rewrite(seat, words);
				if (NodeOf(seat) is { } node && _life.TryGetValue(node.Id, out CUiNodeLife? life) && life.Change is { } change)
				{
					change.Write(_client.Drawn(words ?? ""), now, atOnce: !seat.Control.IsVisibleInTree());
					_active.Add(node.Id);
				}
			}
			bool shown = seat.Control.Visible || seat.HiddenByVariant;
			if (shown != seat.Shown)
			{
				seat.Shown = shown;
				layout = true;
			}
			HashSet<string>? states = null;
			if (NodeOf(seat) is { } stated && !stated.Props.Has("states_of"))
			{
				states = StatesNow(seat, stated);
				if (_plates.Contains(stated) && LifeOf(stated.Id).States.Contains("hover"))
				{
					states.Add("hover");                    // told by the pointer, not by the element (CUiSurfacePlates)
				}
				aimed |= Aim(stated, states);
			}
			if (_following.TryGetValue(seat.Name, out List<CUiTreeNode>? following))
			{
				foreach (CUiTreeNode follower in following)
				{
					if (SeatNamed(seat.Name, follower.Window) != seat)
					{
						continue;                           // another window's element of the name
					}
					aimed |= Aim(follower, new HashSet<string>(states ?? StatesNow(seat, NodeOf(seat)), StringComparer.OrdinalIgnoreCase));
				}
			}
		}
		_told.Clear();
		if (layout)
		{
			_follow = false;
			Relayout(now, restyled: false);
		}
		else if (_follow)
		{
			_follow = false;
			CUiRect placed = PlaceOf(Screen());
			if (Math.Abs(placed.W - Placed.W) > 0.01 || Math.Abs(placed.H - Placed.H) > 0.01)
			{
				Relayout(now, restyled: false);
			}
			else
			{
				PlaceWindow(placed);
			}
		}
		else if (aimed)
		{
			TakeHits();
		}
		if (_changedFacts.Count > 0)
		{
			foreach (CUiTreeNode node in _animated.Where(node => _layout.Boxes.ContainsKey(node.Id)))
			{
				foreach (string fact in _changedFacts)
				{
					PlayOwn(node, fact, now);
				}
				TurnHeld(node, now);
			}
			_changedFacts.Clear();
		}
		bool gliding = Glide(now) | GlideViews(now);
		foreach (int node in _active.ToList())
		{
			CUiNodeLife life = _life[node];
			if (life.Change?.Standing(now) is { } standing && life.Tween is null && life.Play is null)
			{
				if (standing == life.Standing && life.Change.Playing(now))
				{
					continue;                               // the same letters as last frame: nothing to paint
				}
				life.Standing = standing;
			}
			_drawer.Repaint(_list, node);
			bool fades = (life.Play is not null || life.Held is not null) && _tree.Nodes[node].Kind.Name is not ("view" or "group") && RepaintUnder(node);
			bool easing = life.Tween is { } tween && !tween.Done(now);
			bool changing = life.Change is { } change && change.Playing(now);
			bool playing = life.Play is { } play && now - play.Since < CUiAnimationPlay.Length(play.Spec);
			playing |= life.Held?.Any(held => held.Clock.Moving(now)) == true;
			bool cooling = life.Heat?.Any(now) == true;
			if (!easing && !changing && !playing && !cooling)
			{
				if (life.Play is { } played && !CUiAnimationPlay.Stays(played.Spec))
				{
					life.Play = null;                       // at its end it is as it is declared
				}
				_active.Remove(node);
				_drawer.Repaint(_list, node);
				if (fades)
				{
					RepaintUnder(node);
				}
			}
		}
		CarryElements();
		Paint();
		PoseViews();
		PoseGroups();
		bool moving = EaseInDeck(now) | Advance(now) | (_motion is not null && !_leaving);
		_painter?.Swell(now);
		return _active.Count > 0 || moving || gliding || _painter is { Alive: > 0 };
	}

	/// <summary>What stands in a node painted again: a node's own fade is in every colour under it. False where nothing does.</summary>
	private bool RepaintUnder(int node)
	{
		List<CUiTreeNode> children = _tree.Nodes[node].Children;
		foreach (CUiTreeNode child in children)
		{
			_drawer.Repaint(_list!, child.Id);
			RepaintUnder(child.Id);
		}
		return children.Count > 0;
	}

	private readonly HashSet<CUiSeat> _carried = new();

	/// <summary>
	/// The elements that stand in a node whose own animation moves or fades it go with it, as what the surface draws there
	/// does: a list, a flag, a key and where it is pressed.
	/// </summary>
	private void CarryElements()
	{
		if (_carried.Count == 0 && !_active.Any(node => _life[node].IsPosed(_now)))
		{
			return;
		}
		foreach (CUiSeat seat in _seats)
		{
			if (!IsInstanceValid(seat.Control) || NodeOf(seat) is not { } node)
			{
				continue;
			}
			var by = Vector2.Zero;
			double alpha = 1;
			bool moved = false;
			for (CUiTreeNode? at = node; at is not null && !IsLean(at); at = at.Parent)
			{
				if (at.Kind.Name != "view" && MotionOf(at.Id) is { } motion)
				{
					by += new Vector2((float)motion.Dx, (float)motion.Dy);
					alpha *= motion.Opacity;
					moved = true;
				}
			}
			if (!moved && !_carried.Contains(seat))
			{
				continue;
			}
			// On its way out, or gone: not in the pointer's way.
			seat.Control.MouseBehaviorRecursive = IsAway(node) ? Control.MouseBehaviorRecursiveEnum.Disabled : Control.MouseBehaviorRecursiveEnum.Inherited;
			seat.Control.Position += by - seat.CarriedBy;
			seat.CarriedBy = by;
			if (!seat.Bare)
			{
				seat.Control.Modulate = seat.Control.Modulate with { A = (float)Math.Clamp(alpha, 0, 1) };
			}
			// Its rail stands beside it and not in it: it comes and goes with it, or it is there before its list is.
			if (RailOf(seat.Control) is { } rail)
			{
				rail.Modulate = rail.Modulate with { A = (float)Math.Clamp(alpha, 0, 1) };
			}
			if (moved)
			{
				_carried.Add(seat);
			}
			else
			{
				_carried.Remove(seat);
			}
		}
	}

	/// <summary>
	/// Other words in a box of a fixed width and height (section 10.1's boundary): fitted to it again and drawn again by
	/// themselves, nothing else in the window laid out - a figure of the top bar, changing every hour. False where the
	/// window has to be.
	/// </summary>
	private bool Rewrite(CUiSeat seat, string? words)
	{
		if (string.IsNullOrEmpty(words) || !seat.Bare || NodeOf(seat) is not { } node || !_layout.Boxes.TryGetValue(node.Id, out CUiBox? box)
			|| node.EffectiveProps(_conditions).Has("text")  // the mod's words, bound: worked out in a layout
			|| box.Text is null || !CUiLayout.IsBoundary(box) || _options is null)
		{
			return false;
		}
		words = _client.Drawn(words);
		box.Text = box.TextStyle.Upper ? words.ToUpperInvariant() : words;
		CUiLayout.Relayout(box, _options);
		TakeCut(node.Id, box);
		LifeOf(node.Id);
		_active.Add(node.Id);
		return true;
	}

	private CUiLayoutOptions? _options;

	/// <summary>Where a part of the window by its name stands on the canvas; null where it is not there.</summary>
	internal CUiRect? PartRect(string part)
	{
		foreach (CUiTreeNode node in _tree.Nodes)
		{
			if (node.Answers(part) && _layout is not null && _layout.Boxes.TryGetValue(node.Id, out CUiBox? box) && _laidFor.Scale > 0)
			{
				return box.Rect with { X = box.Rect.X + Placed.X, Y = box.Rect.Y + Placed.Y };
			}
		}
		return null;
	}

	/// <summary>Whether the window leans with the in-game interface's plane (<c>tilt = with_hud</c>, section 15.3).</summary>
	public bool LeansWithHud => _declared.Props.Text("tilt") == "with_hud";

	/// <summary>What the window's styles draw of it, in its own coordinates: less than the window, where that is the screen.</summary>
	public Rect2 DrawnRect { get; private set; }

	private Rect2 Drawn()
	{
		CUiRect? drawn = null;
		foreach ((int id, CUiBox box) in _layout.Boxes)
		{
			if (box.Rect.W > 0 && _layout.Styles.GetValueOrDefault(id) is { Layers.Count: > 0 })
			{
				drawn = drawn is not { } all ? box.Rect : CUiRect.FromEdges(Math.Min(all.Left, box.Rect.Left), Math.Min(all.Top, box.Rect.Top),
					Math.Max(all.Right, box.Rect.Right), Math.Max(all.Bottom, box.Rect.Bottom));
			}
		}
		CUiRect rect = drawn ?? new CUiRect(0, 0, Placed.W, Placed.H);
		return new Rect2((float)rect.X, (float)rect.Y, (float)rect.W, (float)rect.H);
	}

	private void TakeHits() => _hits = CUiHits.Build(_tree, _root, HitStyles(), Look, ScrolledBy, ViewedBy, _sources, _declared.Props.Text("grip"));

	/// <summary>The nodes with an animation of their own.</summary>
	private readonly List<CUiTreeNode> _animated = new();

	/// <summary>Each node that came to be there - the window first laid out, or a variant that has it - begins its <c>on = shown</c>.</summary>
	private void PlayShown(double now)
	{
		foreach (CUiTreeNode node in _animated)
		{
			CUiNodeLife life = LifeOf(node.Id);
			// Laid out while it is hidden - a switch of look caught up with - it has not come: it does as it is seen (ShownAgain).
			bool there = _layout.Boxes.ContainsKey(node.Id) && (IsVisibleInTree() || !IsInsideTree());
			Hold(node, life);
			if (there && !life.There && !life.IsAway)
			{
				PlayOwn(node, "shown", now);
			}
			life.There = there;
		}
	}

	/// <summary>
	/// Seen again after it was hidden, or hidden: what a node plays as it is <c>shown</c> it plays each time its window is opened,
	/// begun in the frame it is, and nothing it ended at stays - but what is played out and back (<c>back = yes</c>), which is where
	/// what it is on has it: a node that is away is not shown, and does not come.
	/// </summary>
	private void ShownAgain()
	{
		bool seen = IsVisibleInTree();
		foreach (CUiTreeNode node in _animated)
		{
			CUiNodeLife life = LifeOf(node.Id);
			foreach (CUiHeldPlay held in life.Held ?? Array.Empty<CUiHeldPlay>())
			{
				bool holds = Holds(node, held);
				if (held.Clock.At(CUiAnimator.Now) != (holds ? held.Clock.Length : 0))
				{
					_repose = true;
				}
				held.Clock.Rest(holds);
			}
			if (!seen)
			{
				if (life.Play is { } played && CUiAnimationPlay.Stays(played.Spec))
				{
					life.Play = null;
					_repose = true;
				}
				life.There = false;
			}
			else if (!life.There && _layout.Boxes.ContainsKey(node.Id))
			{
				life.There = true;
				if (!life.IsAway)
				{
					PlayOwn(node, "shown", CUiAnimator.Now);
				}
				_client.Animator(this).Want(this);
			}
		}
		if (seen && _repose)
		{
			_repose = false;
			_rebuild = true;                                // whatever had gone is back where it is declared
			_client.Animator(this).Want(this);
		}
	}

	private bool _repose;

	/// <summary>The animations of a node that are played out and back (<c>back = yes</c>), read once, each resting where what it is on has it.</summary>
	private void Hold(CUiTreeNode node, CUiNodeLife life)
	{
		if (life.Held is not null)
		{
			return;
		}
		List<CUiHeldPlay> held = node.Props.Every("animate").Select(animation => CUiAnimationPlay.Read(animation, Look)).OfType<CUiAnimationPlay.Spec>()
			.Where(CUiAnimationPlay.GoesBack).Select(spec => new CUiHeldPlay(spec.Props.Text("on", "shown"), spec, Holds(node, spec.Props.Text("on", "shown")))).ToList();
		if (held.Count > 0)
		{
			life.Held = held;
			_active.Add(node.Id);
		}
	}

	/// <summary>Whether what such an animation is on holds now: a fact that is <c>yes</c>, or a state the node is in.</summary>
	private bool Holds(CUiTreeNode node, string on) =>
		string.Equals(FactOf(on), "yes", StringComparison.OrdinalIgnoreCase) || LifeOf(node.Id).States.Contains(on);

	private bool Holds(CUiTreeNode node, CUiHeldPlay held) => Holds(node, held.On);

	/// <summary>Each of those sent the way what it is on has it now, from where it stands.</summary>
	private void TurnHeld(CUiTreeNode node, double now)
	{
		if (!_life.TryGetValue(node.Id, out CUiNodeLife? life) || life.Held is null)
		{
			return;
		}
		foreach (CUiHeldPlay held in life.Held)
		{
			bool holds = Holds(node, held);
			if (holds == held.Clock.Out)
			{
				continue;
			}
			held.Clock.Turn(holds, now);
			_active.Add(node.Id);
			if (holds)
			{
				Sound(held.Spec);
			}
		}
	}

	/// <summary>
	/// Whether a node, or something it stands in, is on its way out by such an animation, or gone: neither the pointer nor the keyboard
	/// reaches it, and it makes no sound for them.
	/// </summary>
	private bool IsAway(CUiTreeNode node)
	{
		if (_animated.Count == 0)
		{
			return false;
		}
		for (CUiTreeNode? at = node; at is not null; at = at.Parent)
		{
			if (_life.TryGetValue(at.Id, out CUiNodeLife? life) && life.IsAway)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>A node's animation for what happened - <c>shown</c>, or a state it came into - begun, where it has one.</summary>
	private void PlayOwn(CUiTreeNode node, string on, double now)
	{
		foreach (CUiValue animation in node.Props.Every("animate"))
		{
			if (CUiAnimationPlay.Read(animation, Look) is not { } spec || !spec.Props.Text("on", "shown").Equals(on, StringComparison.OrdinalIgnoreCase)
				|| CUiAnimationPlay.GoesBack(spec))
			{
				continue;
			}
			if (node.IsElement && SeatOf(node) is { Bare: false } && spec.Props.Text("layer").Length == 0 && spec.Kind is "scale" or "turn")
			{
				_client.NotBuilt("animate own", "an element drawn by its own picture grown or turned: its style's layers are, the picture stands");
			}
			CUiNodeLife life = LifeOf(node.Id);
			if (CUiPulse.Of(spec, now, Look) is { Count: > 0 } pulses)
			{
				life.Pulses = pulses;
			}
			if (spec.Kind != "pulse")
			{
				life.Play = (spec with { Parts = spec.Parts.Where(part => part.Kind != "pulse").ToList() }, now);
			}
			_active.Add(node.Id);
			Sound(spec);
		}
	}

	// ---- its sounds -------------------------------------------------------------------------------------------------

	/// <summary>The sound an animation names, played as it begins.</summary>
	private void Sound(CUiAnimationPlay.Spec animation)
	{
		if (animation.Props.Get("sound") is not { } sound)
		{
			return;
		}
		Play(Look.SoundOf(sound), animation.Props.Get("volume") is { } volume ? (float)Look.NumberOf(volume) : 1f);
	}

	/// <summary>The mod's own files its animations and its keys play, read before any is first played.</summary>
	public void LoadSounds()
	{
		foreach (CUiProp prop in _declared.Props.All.Concat(_tree.Nodes.SelectMany(node => node.Props.All)))
		{
			foreach (CUiValue value in CUiValueWalk.Values(prop.Value))
			{
				if (value.Block?.Get("sound") is { Block: null } sound && Look.SoundOf(sound) is var file && IsFile(file))
				{
					_client.Context.Sounds?.LoadFile(file);
				}
			}
		}
		// And those of its styles, asked of them and not of a layout there may not be yet.
		foreach (CUiStyle style in _tree.Nodes.SelectMany(StyleChainOf).Distinct())
		{
			foreach (CUiProp heard in style.Props.Get("sound")?.Block?.All ?? CUiProps.Empty.All)
			{
				if (heard.Key != "volume" && Look.SoundOf(heard.Value) is var file && IsFile(file))
				{
					_client.Context.Sounds?.LoadFile(file);
				}
			}
		}
	}

	private static bool IsFile(string sound) => sound.Contains('/') || sound.Contains('.');

	// ---- a picture its screen gave an element ----------------------------------------------------------------------

	/// <summary>The picture an element's own screen gave it, by its node, for a layer that draws it (<c>source = own</c>).</summary>
	private Texture2D? OwnPicture(int node) => _tree.Nodes[node] is not { IsElement: true } element || SeatOf(element)?.Control is not { } control
		|| !IsInstanceValid(control) ? null : control switch { CGuiIcon icon => icon.OwnPicture, CGuiButton button => button.Picture
				?? (button.Country is { } country ? _client.Context.Shields.Flag(country) : null), _ => null };

	bool IUiPictures.TryGet(string sprite, out double width, out double height, out int frames)
	{
		if (CUiOwnPicture.FlagOf(sprite) is { } flagged)
		{
			Texture2D? flag = FlagOf(flagged);
			(width, height, frames) = (flag?.GetWidth() ?? 0, flag?.GetHeight() ?? 0, 1);
			return flag is not null;
		}
		if (CUiOwnPicture.NodeOf(sprite) is not { } node)
		{
			return _client.Pictures.TryGet(sprite, out width, out height, out frames);
		}
		Texture2D? own = OwnPicture(node);
		width = own?.GetWidth() ?? 0;
		height = own?.GetHeight() ?? 0;
		frames = SeatOf(_tree.Nodes[node])?.Control is CGuiButton { FrameCount: > 1 } button ? button.FrameCount : 1;
		return own is not null;
	}

	int IUiPictures.FrameOf(string sprite) => CUiOwnPicture.NodeOf(sprite) is { } node && SeatOf(_tree.Nodes[node])?.Control is CGuiButton { FrameCount: > 1 } button
		? button.Frame : 1;

	bool IUiPictures.IsMask(string sprite) => CUiOwnPicture.NodeOf(sprite) is null && CUiOwnPicture.FlagOf(sprite) is null && _client.Pictures.IsMask(sprite);

	/// <summary>A node's states changed: its face sent easing to the new one from where it stands. False where they did not.</summary>
	private bool Aim(CUiTreeNode node, HashSet<string> states)
	{
		CUiNodeLife life = LifeOf(node.Id);
		if (life.States.SetEquals(states))
		{
			return false;
		}
		HashSet<string> was = life.States;
		life.States = states;
		var sheet = new CUiStyleSheet(Look, _sources, _client.StyleChains);
		CUiComputedStyle target = sheet.Compute(node.EffectiveProps(_conditions, states).Text("style"), states, _conditions, node);
		_targets[node.Id] = target;
		if (life.Tween is null)
		{
			life.Tween = new CUiStyleTween(_layout.Styles.GetValueOrDefault(node.Id) ?? target);
		}
		life.Tween.Aim(target, states, _now);
		_active.Add(node.Id);
		if (node.Props.Has("animate"))
		{
			foreach (string state in states.Except(was, StringComparer.OrdinalIgnoreCase))
			{
				PlayOwn(node, state, _now);
			}
			TurnHeld(node, _now);
		}
		// Lit by the pointer or by the keyboard's choice, and lit no longer: a press takes the player somewhere, and what it leaves is not heard.
		bool lit = states.Contains("hover") || states.Contains("focus"), wasLit = was.Contains("hover") || was.Contains("focus");
		if (states.Contains("held"))
		{
			_heldAt = CUiAnimator.Now;
		}
		if (lit != wasLit && IsAway(node))
		{
			return true;                                    // on its way out: it is not heard
		}
		if (lit && !wasLit && target.Sounds.TryGetValue("hover", out string? sound))
		{
			Play(sound, Loudness(target));
		}
		else if (wasLit && !lit && CUiAnimator.Now - _heldAt > AfterPress && !_leaving && target.Sounds.TryGetValue("leave", out string? left))
		{
			Play(left, Loudness(target));
		}
		return true;
	}

	/// <summary>How long after a press a node lit no longer is not heard, in seconds.</summary>
	private const double AfterPress = 1.5;

	/// <summary>When something of the window was last held down.</summary>
	private double _heldAt = double.NegativeInfinity;

	/// <summary>Something of a leaning group's pressed, whoever's surface it is on.</summary>
	internal void Touched() => _heldAt = CUiAnimator.Now;

	/// <summary>How loud a style's sounds are, those that are the mod's own files.</summary>
	private static float Loudness(CUiComputedStyle style) => style.Sounds.TryGetValue("volume", out string? volume)
		&& float.TryParse(volume, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float loud) ? loud : 1f;

	private CUiNodeLife LifeOf(int node)
	{
		if (!_life.TryGetValue(node, out CUiNodeLife? life))
		{
			life = new CUiNodeLife();
			_life[node] = life;
		}
		return life;
	}

	private void Play(string sound, float volume = 1f)
	{
		if (IsFile(sound))
		{
			_client.Context.Sounds?.PlayFile(sound, volume);
			return;
		}
		_client.Context.Sounds?.Play(sound);
	}

	// ---- building, laying out, painting ----------------------------------------------------------------------------

	/// <summary>Hidden as the look changed, and nothing of it taken again since (<see cref="TakeLook"/>).</summary>
	private bool _stale;

	/// <summary>The tree taken again under the look - its variants, its styles - laid out and painted; nothing made or freed.</summary>
	public void Restyle()
	{
		if (IsInsideTree() && !IsVisibleInTree())
		{
			// Hidden: taken again as it is next seen, or in a frame soon that has the time (CUiAnimator.Later) - a switch holds the
			// frame for what is on the screen alone. A row's size is known without it, and its list goes by it.
			if (OwnHeight() is { } height && _given is { } width)
			{
				Size_(width, height);
			}
			_rebuild = true;
			if (!_stale)
			{
				_stale = true;
				_client.Animator(this).Later(this);
			}
			return;
		}
		TakeLook();
		Build(CUiAnimator.Now);
	}

	/// <summary>The tree under the look as it is now, and everything kept for the old one let go: to be laid out next.</summary>
	private void TakeLook()
	{
		_stale = false;
		KeepViews();
		KeepLeans();
		List<(CUiTreeNode Node, CUiNodeLife? Life)> played = _animated.Select(node => (node, _life.GetValueOrDefault(node.Id))).ToList();
		_tree = TreeNow();
		_grown = false;
		_seatByNode.Clear();
		Watch();
		DropRails();
		DropHolds();
		_spec = _spec is null ? null : CUiDeckSpec.Of(_declared.Props, Look);
		TakeVeil();
		_follow |= _deck is not null;
		_life.Clear();
		_active.Clear();
		_targets.Clear();
		GoOnPlaying(played);
	}

	/// <summary>
	/// What the window's nodes were playing goes on under another look, and what they had played is not played again: a node that
	/// was there has not come. Where the look has other nodes that move, those that were there are the first of each name.
	/// </summary>
	private void GoOnPlaying(List<(CUiTreeNode Node, CUiNodeLife? Life)> played)
	{
		foreach (CUiTreeNode node in _animated)
		{
			int at = played.FindIndex(was => was.Node.Kind == node.Kind && was.Node.Name == node.Name && was.Node.Window == node.Window && was.Node.Line == node.Line
				&& was.Node.Entry == node.Entry);
			if (at < 0)
			{
				continue;
			}
			CUiNodeLife? was = played[at].Life;
			played.RemoveAt(at);
			if (was is null)
			{
				continue;
			}
			CUiNodeLife life = LifeOf(node.Id);
			(life.There, life.Play, life.Pulses, life.Effect) = (was.There, was.Play, was.Pulses, was.Effect);
			Hold(node, life);
			foreach (CUiHeldPlay held in life.Held ?? Array.Empty<CUiHeldPlay>())
			{
				if (was.Held?.FirstOrDefault(other => other.On == held.On) is { } before)
				{
					held.GoOnFrom(before);
				}
			}
			if (life.Play is not null || life.Pulses is not null)
			{
				_active.Add(node.Id);
			}
		}
	}

	/// <summary>A hidden surface the look has changed for, not laid out since: laid out now. False where there is nothing to do.</summary>
	public bool CatchUp()
	{
		if (!_rebuild || !IsInsideTree() || IsVisibleInTree())
		{
			return false;                                   // done, gone, or the frame's own
		}
		if (_stale)
		{
			TakeLook();
		}
		_rebuild = false;
		_told.Clear();
		_now = CUiAnimator.Now;
		Build(_now);
		_repaint = true;
		return true;
	}

	/// <summary>
	/// The files read again: this window's new declaration taken where it builds the same elements; false where it keeps
	/// its old one - the new one fails, or places other elements, which the window is built with the next time its screen
	/// makes it.
	/// </summary>
	public bool TakeDeclaration(CUiSet set)
	{
		CUiWindow? fresh = _declared.IsMarker ? set.FindMarker(_type.Name) : set.FindWindow(_type.Name, _within);
		if (fresh is null)
		{
			CDiagnostics.Problem($"interface language: window {_type.Name} is kept as it was on screen: its declaration read again is not there or fails");
			return false;
		}
		CUiTree tree = CUiTreeBuilder.Build(set, fresh, _conditions, Problem, _client.Look);
		if (!tree.Elements.SetEquals(_tree.Elements))
		{
			CDiagnostics.Problem($"interface language: window {_type.Name} places other elements now: it is kept as it was, and is made "
				+ "from the new declaration the next time its screen makes it");
			return false;
		}
		_declared = fresh;
		return true;
	}

	private void Build(double now)
	{
		TakeElements();
		Relayout(now, restyled: true);
	}

	/// <summary>What each element holds now, taken: its words, whether it is shown, its states.</summary>
	private void TakeElements()
	{
		foreach (CUiSeat seat in _seats)
		{
			seat.Words = IsInstanceValid(seat.Control) ? WordsOf(seat.Control) : null;
			seat.Shown = !IsInstanceValid(seat.Control) || seat.Control.Visible || seat.HiddenByVariant;
			if (NodeOf(seat) is { } node)
			{
				LifeOf(node.Id).States = StatesOf(seat.Control);
			}
		}
		LifeOf(_tree.Root.Id).States = OwnStates();
		foreach ((string name, List<CUiTreeNode> followers) in _following)
		{
			foreach (CUiTreeNode follower in followers)
			{
				LifeOf(follower.Id).States = FollowedStates(name, follower);
			}
		}
	}

	private void Relayout(double now, bool restyled)
	{
		IReadOnlyDictionary<int, CUiComputedStyle>? before = restyled || _layout is null ? null : _layout.Styles;
		FindGround();
		CUiLook look = Look;
		double scale = PixelScale();
		var sheet = new CUiStyleSheet(look, _sources, _client.StyleChains);
		_layout = new CUiLayoutBuilder(sheet, _conditions)
		{
			Pictures = _client.Pictures,
			Words = WordsFor,
			Declared = DeclaredRect,
			Own = node => SeatOf(node)?.Control is CGuiWindow { OwnSurface: { } put } ? put.OwnKeys : null,
			StatesOf = node => _life.TryGetValue(node.Id, out CUiNodeLife? life) ? life.States : NoStates,
			Anchors = _anchors,
			Stripped = node => _life.TryGetValue(node.Id, out CUiNodeLife? life) && life.Pane?.Stripped == true,
			// A window its screen has not put in yet is not there.
			Shown = node => !node.IsElement || (SeatOf(node) is { } seat ? seat.Control.Visible || seat.HiddenByVariant || node.Props.Get("keeps_room")?.IsTrue == true
				: !PutsIn(node.Name, node.Window.Length == 0 ? null : node.Window)),
		};
		_root = _layout.Build(_tree);
		_targets.Clear();                                   // every face computed again in the states it is in
		if (_window.LaidBy is null && (_given ?? (_client.LastGiven.TryGetValue(_type.Name, out double last) ? last : null)) is { } given)
		{
			_given ??= given;
			_root.Width = CUiLength.Units(given);
			if (_givenHeight is { } tall)
			{
				_root.Height = CUiLength.Units(tall);
			}
		}
		CUiLayoutOptions options = _options = new CUiLayoutOptions(_client.Measure) { Scale = scale, LeastText = look.Number("least_text", 11) };
		CUiRect screen = Screen();
		_laidFor = (screen.W, screen.H, scale);
		bool sized = Under || FillsScreen || _givenHeight is not null || CUiWindowPlace.SizesHeight(_declared.Props.Get("place")?.Block);
		CUiRect placed = CUiWindowPlace.Lay(_root, options, screen, sized, () => PlaceOf(screen));
		foreach ((int id, CUiComputedStyle style) in _layout.Styles)
		{
			CUiNodeLife? life = _life.GetValueOrDefault(id);
			if (style.Change is not null)
			{
				life ??= LifeOf(id);
				if (life.Change is null || restyled)
				{
					bool first = life.Change is null && style.Change.Get("first")?.IsTrue == true;
					life.Change = new CUiValueChange(style.Change, look);
					life.Change.Write(first ? "" : TextOf(id) ?? "", now, atOnce: true);
					if (first && TextOf(id) is { Length: > 0 } begun)
					{
						life.Change.Write(begun, now);
						_active.Add(id);
					}
				}
				else if (_tree.Nodes[id] is { IsElement: false })
				{
					// A part's words or its share, bound to what changed: an element's are told by the element.
					life.Change.Write(TextOf(id) ?? "", now, atOnce: !IsVisibleInTree());
					if (life.Change.Playing(now))
					{
						_active.Add(id);
					}
				}
			}
			if (life is not null && restyled)
			{
				life.Tween = null;
			}
			// A face that a condition changed - a frame, a fact - eases as one a state changed does.
			if (before is not null && style.Transition != CUiMotionSpec.Instant && before.TryGetValue(id, out CUiComputedStyle? was) && !was.LooksAs(style))
			{
				life ??= LifeOf(id);
				life.Tween ??= new CUiStyleTween(was);
				life.Tween.Aim(style, life.States, now);
				_active.Add(id);
			}
		}
		TakeOwnKeys();
		_drawer = new CUiDrawListBuilder(_tree, _root, _layout.Styles, look)
		{
			Pictures = this,
			Views = _declared.IsMarker && _declared.Props.Has("views"),
			Sources = _sources,
			Conditions = _conditions,
			Slices = node => SeatOf(node)?.Control is CGuiIcon { Slices: { Count: > 0 } slices } pie
				? slices.Select(slice => (slice.Percent / (double)pie.WholeTurn, new CUiRgba(slice.Colour.R, slice.Colour.G, slice.Colour.B, slice.Colour.A))).ToList() : null,
			ChosenSlice = node => (SeatOf(node)?.Control as CGuiIcon)?.ChosenSlice ?? -1,
			Lines = node => (SeatOf(node)?.Control as CGuiIcon)?.Lines?.Select(line => ((IReadOnlyList<double>)line.Heights.Select(height => height / 100.0).ToList(),
				new CUiRgba(line.Colour.R, line.Colour.G, line.Colour.B, line.Colour.A))).ToList(),
			Unseen = node => node.IsElement && node.Props.Get("keeps_room")?.IsTrue == true && SeatOf(node) is { } kept && !Shows(kept),
			Measure = _client.Measure,
			Live = LiveStyle,
			Sweep = _ => _sweep,
			Moving = id => _active.Contains(id) && _life.TryGetValue(id, out CUiNodeLife? life) && life.Tween?.Moving(_now) == true,
			Scrolled = ScrolledBy,
			Viewed = ViewedBy,
			Motion = MotionOf,
			Changes = id => _life.TryGetValue(id, out CUiNodeLife? life) && life.Change is { } change ? change.Frame(_now) : null,
			Pulses = id => _life.GetValueOrDefault(id)?.Pulses,
			Heat = (id, lit, cool) =>
			{
				CUiBlockHeat heat = LifeOf(id).Heat ??= new CUiBlockHeat();
				heat.Take(lit, _now, cool);
				return block => heat.Of(block, _now);
			},
		};
		LayScrolls();
		LayViews();
		LayGroups();
		LayTables();
		LaySliders();
		PlayShown(now);
		_list = _drawer.Build();
		TakeCut();
		TakeHits();
		if (_hover >= 0 && !_hits!.Areas.Any(area => area.Node == _hover && area.Presses))
		{
			Callable.From(LeaveDead).CallDeferred();        // a key that can no longer be pressed is lit no longer
		}
		PlaceWindow(placed);
		PlaceElements();
		LetGoViews();
		LetGoLeans();
		PoseViews();
		PoseGroups();
		SwayElements();
		DrawnRect = Drawn();
		HookPlates();
		_client.TellRelaid(_type.Name);
		TellPainter();
		Paint();
	}

	private double _open = 1;

	/// <summary>How open the marker it draws is, of the two views it declares (section 11.7): one the near, nought the far; nothing laid out or painted for it.</summary>
	public double Open
	{
		get => _open;
		set
		{
			_open = value;
			if (_painter is not null)
			{
				_painter.Open = value;
			}
		}
	}

	/// <summary>
	/// The painter told what it asks the surface: at each layout, and as it is made again for a window taken out of the tree and
	/// put back - a row of a list that keeps its rows - which is not laid out again.
	/// </summary>
	private void TellPainter()
	{
		if (_painter is not null)
		{
			_painter.Open = _open;
			_painter.EdgesTogether = _declared.IsMarker;
			_painter.Pixel = 1 / PixelScale();
			_painter.OwnPicture = OwnPicture;
			_painter.Enlarged = Enlarged;
			_painter.FlagOf = FlagOf;
			_painter.PaneOf = node => _life.TryGetValue(node, out CUiNodeLife? life) ? life.Lean : null;
			_painter.SwayOf = SwayOf;
			_painter.ScenePose = ScenePose;
			_painter.EffectOf = effect => effect.Kind is not ("flak" or "tracers" or "horizon_flashes") ? null
				: LifeOf(effect.Node).Effect is { } going && going.Kind == effect.Kind ? going : LifeOf(effect.Node).Effect = new Effects.CUiLightsPlayer(effect);
			_painter.State = (node, state) => _life.TryGetValue(node, out CUiNodeLife? life) && life.Tween is { } tween
				? tween.State(state, _now) : life?.States.Contains(state) == true ? 1 : 0;
			_painter.Changed = node => _life.TryGetValue(node, out CUiNodeLife? life) && life.Change is { } change
				&& change.Frame(_now) is { Ended: false } frame ? (frame.Direction == EUiDirection.Down ? -1 : 1) * Math.Max(frame.FlashStrength, 0.0) : 0;
		}
	}

	/// <summary>What a node's own animation does to it now; null at rest.</summary>
	private CUiAnimFrame? MotionOf(int id)
	{
		if (!_life.TryGetValue(id, out CUiNodeLife? life) || (life.Play is null && life.Held is null) || !_layout.Boxes.TryGetValue(id, out CUiBox? box))
		{
			return null;
		}
		CUiAnimFrame? frame = life.Play is { } play ? CUiAnimationPlay.Sample(play.Spec, _now - play.Since, box.Rect, Look) : null;
		foreach (CUiHeldPlay held in life.Held ?? Array.Empty<CUiHeldPlay>())
		{
			frame = held.Over(frame, _now, box.Rect, Look);
		}
		return frame;
	}

	/// <summary>A node's face now: easing to the one its states give it, or settled in that one until the window is laid out again.</summary>
	private CUiComputedStyle? LiveStyle(int node) =>
		_active.Contains(node) && _life.TryGetValue(node, out CUiNodeLife? life) && life.Tween is { } tween ? tween.At(_now)
			: _targets.GetValueOrDefault(node);

	/// <summary>The faces the pointer is hit by: each node's at rest, a node whose state changed by the face it is going to.</summary>
	private IReadOnlyDictionary<int, CUiComputedStyle> HitStyles()
	{
		if (_targets.Count == 0)
		{
			return _layout.Styles;
		}
		var styles = new Dictionary<int, CUiComputedStyle>(_layout.Styles);
		foreach ((int id, CUiComputedStyle target) in _targets)
		{
			styles[id] = target;
		}
		return styles;
	}

	private void Paint()
	{
		if (_painter is null || _list is null || (!_list.Dirty && !_repaint))
		{
			return;
		}
		_repaint = false;
		_painter.Paint(CUiCanvasPlan.Build(_list.Commands));
		_list.Taken();
	}

	/// <summary>The window's rectangle in its parent: its <c>place</c>, else its host's corner and the size it lays out to.</summary>
	private CUiRect PlaceOf(CUiRect screen)
	{
		if (_window.LaidBy is not null || FillsScreen)
		{
			Host = new CUiRect(0, 0, screen.W, screen.H);
			return FillsScreen ? Host : new CUiRect(0, 0, _root.W, _root.H);
		}
		Host = HostRect(screen);
		CUiProps? place = _declared.Props.Get("place")?.Block;
		if (Under && _deck?.Top is { } top && top != this)
		{
			return _spec!.At(top.Placed, _depthTo);
		}
		// Where the last window of its name was dragged to, whatever its place says now: what it stood beside may have moved.
		if (_client.Remembered.TryGetValue(_declared.Props.Text("remember"), out (double X, double Y) left))
		{
			CUiRect undragged = CUiWindowPlace.Unkept(place, Look, _anchors, Host, (_root.W, _root.H));
			_dragged = (left.X - undragged.X, left.Y - undragged.Y);
		}
		return CUiWindowPlace.Rect(place, Look, _anchors, Host, (_root.W, _root.H), Dragged,
			Apart ? 0 : _spec?.Reserve(_deck?.Count ?? 1) ?? 0);
	}

	private Vector2? _host;

	/// <summary>Where its screen put it, whatever its file says: what its <c>place</c> measures from as <c>host</c>.</summary>
	public void PutHost(Vector2 position)
	{
		_host = position;
		_follow = true;
		Wanted();
	}

	/// <summary>Where the <c>.gui</c> declaration puts the window in a parent the size of the screen.</summary>
	private CUiRect HostRect(CUiRect screen)
	{
		if (_host is { } put)
		{
			return new CUiRect(put.X, put.Y, _type.Size.X, _type.Size.Y);
		}
		(float x, float y) = Interface.CGuiLayout.Anchor(_type.Orientation);
		return new CUiRect(x * screen.W + _type.Position.X, y * screen.H + _type.Position.Y, _type.Size.X, _type.Size.Y);
	}

	/// <summary>Whether it fills the screen, as its type says: not one laid out in another window's node, which is as large as that.</summary>
	private bool FillsScreen => _type.FullScreen && _given is null;

	/// <summary>The size it was last laid out to: what a window it was put in lays it out by.</summary>
	public Vector2 LaidSize => new((float)Placed.W, (float)Placed.H);

	/// <summary>
	/// Whether it stands where its own <c>place</c> says though the window that holds it is declared too (section 11.2): a list
	/// that comes up beside the row it was asked at. What holds it says only that it is there.
	/// </summary>
	public bool StandsByItself => _window.LaidBy is null && _declared.Props.Get("place") is not null;

	private CUiRect? _besideWhat;

	/// <summary>What its screen brought it up beside, on the canvas: the anchor <c>beside</c>; the screen's corner before it has.</summary>
	public CUiRect BesideWhat => _besideWhat ?? new CUiRect(0, 0, 0, 0);

	/// <summary>
	/// Its screen brings it up beside something of the interface - the key it was asked by (section 7, <c>beside</c>): where that
	/// stands in the window it is in, and that window where it is placed, whatever either is moving through now.
	/// </summary>
	public void StandBy(Control what)
	{
		CGuiWindow? outermost = null;
		for (Node? at = what; at is not null; at = at.GetParent())
		{
			if (at is CGuiWindow { OwnSurface.StandsByItself: true } window)
			{
				outermost = window;
			}
		}
		Transform2D within = outermost is null ? what.GetGlobalTransform()
			: outermost.GetGlobalTransform().AffineInverse() * what.GetGlobalTransform();
		Vector2 from = outermost?.OwnSurface is { } holder ? new Vector2((float)holder.Placed.X, (float)holder.Placed.Y) : Vector2.Zero;
		Vector2 start = within * Vector2.Zero + from, end = within * what.Size + from;
		_besideWhat = new CUiRect(start.X, start.Y, end.X - start.X, end.Y - start.Y);
		_stood = false;                                     // brought up there, not on its way from where it was last
		_follow = true;
		_factChanged = true;
		Wanted();
	}

	/// <summary>Where the window that holds it stands, for one that stands by itself in it: its own place is on the canvas.</summary>
	private Vector2 Within()
	{
		return _window.GetParent() is CGuiWindow { OwnSurface: { } holder } ? new Vector2((float)holder.Placed.X, (float)holder.Placed.Y) : Vector2.Zero;
	}

	/// <summary>
	/// What others measure it by told where it stands: its own name, and the one it is known as while it is up (section 7) - seen,
	/// that is: the panel of one unit is laid out behind the panel of several, and is not the one the others stand beside.
	/// </summary>
	private void TellPlace()
	{
		if (!StandsByItself || !_window.Visible || Placed.W <= 0)
		{
			return;
		}
		var rect = new Rect2((float)Placed.X, (float)Placed.Y, (float)Placed.W, (float)Placed.H);
		_client.Context.TellDrawnAt(_type.Name, rect);
		if (!_leaving && _window.IsVisibleInTree() && _declared.Props.Text("known_as") is { Length: > 0 } known)
		{
			_client.Context.TellDrawnAt(known, rect);
		}
	}

	private void PlaceWindow(CUiRect rect)
	{
		bool resized = rect.W != Placed.W || rect.H != Placed.H;
		bool elsewhere = rect != Placed;
		SetOff(Placed, rect);
		_stood = _window.Visible && IsInsideTree();
		Placed = rect;
		if (elsewhere && _deck?.Top == this)
		{
			_deck.TopMoved();
		}
		if (resized)
		{
			_window.TellSurface();
		}
		TellPlace();
		_window.DeclaredSize = new Vector2((float)rect.W, (float)rect.H);
		if (FillsScreen || _window.LaidBy is not null)
		{
			PlaceVeil();
			return;
		}
		if (_declared.Props.Get("place") is null)
		{
			// Where its file and its screen put it, as large as it lays out to - moved by its motion still, which stays in it.
			_window.OffsetRight = _window.OffsetLeft + (float)rect.W;
			_window.OffsetBottom = _window.OffsetTop + (float)rect.H;
			PlaceVeil();
			return;
		}
		// Its place, moved by where its motion has it.
		Vector2 off = _motionDelta - Within();
		_window.AnchorLeft = _window.AnchorTop = _window.AnchorRight = _window.AnchorBottom = 0f;
		_window.OffsetLeft = (float)rect.X + off.X;
		_window.OffsetTop = (float)rect.Y + off.Y;
		_window.OffsetRight = (float)rect.Right + off.X;
		_window.OffsetBottom = (float)rect.Bottom + off.Y;
		if (_shift != Vector2.Zero)
		{
			Pose();                                         // drawn on from where it was, this frame
		}
		PlaceVeil();
	}

	/// <summary>
	/// Every element where layout puts it, in the coordinates of the window that holds it; one the variant on screen does
	/// not place hidden, and shown again when it does. Drawn by its style (<c>draw = face</c>) it is made bare - built and
	/// pressed, its picture and its words not drawn - and a button takes the pointer where its hit area is.
	/// </summary>
	private void PlaceElements()
	{
		_placing = true;
		foreach (CUiSeat seat in _seats)
		{
			if (!IsInstanceValid(seat.Control))
			{
				continue;
			}
			CUiTreeNode? node = NodeOf(seat);
			if (node is null || !_layout.Boxes.TryGetValue(node.Id, out CUiBox? box))
			{
				// Not placed by the variant on screen, or hidden by its screen: the first hidden by the surface.
				if ((node is null || !IsThere(node)) && seat.Control.Visible)
				{
					seat.HiddenByVariant = true;
					seat.Control.Visible = false;
				}
				continue;
			}
			if (seat.HiddenByVariant)
			{
				seat.HiddenByVariant = false;
				seat.Control.Visible = true;
			}
			CUiRect rect = box.Rect;
			seat.Rect = rect;
			seat.CarriedBy = seat.SwayedBy = Vector2.Zero;
			Control control = seat.Control;
			if (control is CGuiWindow { OwnSurface: { StandsByItself: true } alone })
			{
				seat.PutSize = alone.LaidSize;
				seat.PutKeys = alone.OwnKeys;
				continue;
			}
			(Control into, Vector2 origin) = StandsIn(node, control);
			if (control.GetParent() != into && control.GetParent() is not null)
			{
				control.Reparent(into, false);
			}
			control.AnchorLeft = control.AnchorTop = control.AnchorRight = control.AnchorBottom = 0f;
			if (control is CGuiTextBox text)
			{
				text.LaidOutWidth = (float)rect.W;
				text.CentresLine = text.GuiType is CGuiTextBoxType { IsEdit: true };
			}
			control.OffsetLeft = (float)rect.X - origin.X;
			control.OffsetTop = (float)rect.Y - origin.Y;
			control.OffsetRight = (float)rect.Right - origin.X;
			control.OffsetBottom = (float)rect.Bottom - origin.Y;
			CUiProps props = node.EffectiveProps(_conditions);
			Vector2 fitted = Vector2.One;
			if (control is CGuiIcon own)
			{
				seat.Natural = own.NaturalSize;
				fitted = Fit(own, props, rect);
			}
			else if (control is CGuiButton pressed && !seat.Bare)
			{
				seat.Natural = pressed.NaturalSize;
				Fit(pressed, props, rect);
			}
			if (control is CGuiListBox list)
			{
				PlaceList(list, props, new Rect2(control.OffsetLeft, control.OffsetTop, (float)rect.W, (float)rect.H));
			}
			else if (control is CGuiOverlappingBox box_)
			{
				box_.Down = props.Text("axis") == "down";
				PlaceBox(box_, props, new Rect2(control.OffsetLeft, control.OffsetTop, (float)rect.W, (float)rect.H));
				if (props.Has("from"))
				{
					box_.Format = props.Text("from") switch
					{
						"right" => EGuiTextFormat.Right, "centre" => EGuiTextFormat.Centre, _ => EGuiTextFormat.Left,
					};
				}
			}
			else if (control is CGuiWindow { OwnSurface: { } put })
			{
				// What this window was laid out by: given its width it may come out another height, and tells that - laid out again by it then.
				seat.PutSize = put.LaidSize;
				seat.PutKeys = put.OwnKeys;
				// As wide as it asked to be, it is left to ask again: given that, it could never come narrower.
				bool sized = props.Has("width") || props.Has("height");
				if (!sized && seat.Sized)
				{
					put.AskAgain();
				}
				// On whole pixels a width is up to one off what was asked, in a small window a unit and a third: that is no width given.
				else if (put._given is not null || sized || Math.Abs(rect.W - put.LaidSize.X) > 1.01 / Math.Max(0.01, PixelScale()))
				{
					put.Give(rect.W, props.Has("height") ? rect.H : null);
				}
				seat.Sized = sized;
				control.Position += put._motionDelta;       // coming or going meanwhile, it goes on from where it is
			}
			else if (control is CGuiTextBox { Editor: not null } edit && props.Text("style").Length > 0)
			{
				edit.DrawsPicture = false;                  // its style draws what lies behind the line typed
				if (props.Text("typed_in") is { Length: > 0 } named && _client.Context.Fonts.Find(named) is { } font && !ReferenceEquals(font, edit.Font))
				{
					edit.ChangeFont(font);
				}
				// What is typed is in the .gui font's own colour, but where the style says one: a theme whose fields are light.
				Color? ink = _layout.Styles.GetValueOrDefault(node.Id) is { } typed && (typed.From.ContainsKey("text.colour") || typed.From.ContainsKey("text.as"))
					? new Color((float)typed.Text.Colour.R, (float)typed.Text.Colour.G, (float)typed.Text.Colour.B, (float)typed.Text.Colour.A) : null;
				if (ink != seat.Ink)
				{
					edit.Colour = seat.Ink = ink;
				}
			}
			if (control is CGuiScrollbar bar)
			{
				if (props.Text("style").Length > 0)
				{
					CUiSliderFace? face = null;
					foreach (Node child in bar.GetChildren())
					{
						face ??= child as CUiSliderFace;
					}
					if (face is null)
					{
						face = new CUiSliderFace(_client, bar);
						bar.AddChild(face);
					}
					face.Ground = GroundOf(node);
					face.Style(props);
				}
			}
			else if (!seat.Bare && props.Text("draw", props.Text("style").Length > 0 || props.Has("as") && props.Text("as") != "flag" ? "face" : "own") == "face"
				&& control is not CGuiWindow and not CGuiListBox)
			{
				seat.Bare = true;
				control.Modulate = new Color(1f, 1f, 1f, 0f);
				CGuiObject.MarkBare(control);
				(control as CGuiButton)?.TurnShield();      // upright: what turned it is not drawn
				(control as CGuiIcon)?.StandUpright();
			}
			if (control is CGuiIcon ring)
			{
				ring.ClosesRing = props.Text("as") == "ring";
			}
			if (control is CGuiIcon flag && props.Text("as") == "flag")
			{
				flag.PlainFlag = true;
				flag.StandUpright();
				if (props.Text("material") is { Length: > 0 } cloth)
				{
					(double w, double h, double pixel) = (rect.W, rect.H, 1 / PixelScale());
					flag.FlagShown = (picture, shown) => _client.Materials.Apply(picture, cloth, shown, w, h, pixel);
				}
			}
			if (control is CGuiObject element)
			{
				int id = node.Id;
				Vector2 at = new Vector2(control.OffsetLeft, control.OffsetTop) + origin;
				CUiTreeNode stands = node;
				if (element.Declared is null && (Gives(node, "tooltip") || Gives(node, "off_tooltip")))
				{
					element.Declared = () => WordsOn(seat);
				}
				element.HitShape = point => HitBy(id, DrawnAt(stands, point * fitted + at));
			}
		}
		_placing = false;
	}

	/// <summary>Whether the variant on screen has a node: it and everything it stands in.</summary>
	private bool IsThere(CUiTreeNode node)
	{
		for (CUiTreeNode? at = node; at is not null; at = at.Parent)
		{
			if (!at.IsPlacedNow(_conditions))
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// An icon drawn by its own picture fitted to the box layout gives it (section 10.3): <c>contain</c> as large as fits,
	/// in the middle, its ratio kept; <c>none</c> its own size there, <c>scale_down</c> whichever of the two is smaller; <c>stretch</c> filling it - scaled as a whole, whatever it draws. As its files have it
	/// where no <c>fit</c> is given. Answers the scale.
	/// </summary>
	private Vector2 Fit(CGuiIcon icon, CUiProps props, CUiRect rect)
	{
		string fit = props.Text("fit", "as_declared");
		Vector2 natural = icon.NaturalSize;
		if (icon.PlainFlag || props.Text("as").Length > 0 || fit == "as_declared" || natural.X <= 0f || natural.Y <= 0f)
		{
			icon.Scale = Vector2.One;
			return Vector2.One;
		}
		if (fit == "cover")
		{
			_client.NotBuilt("icon cover", "an icon's own picture fitted `cover`: it is fitted `contain`");
		}
		// A picture its files turn in its place - the end screen's shield, a quarter round - takes the room it does as it is turned.
		Rect2 turned = new Transform2D(icon.Rotation, Vector2.Zero) * new Rect2(Vector2.Zero, natural);
		var scale = new Vector2((float)rect.W / turned.Size.X, (float)rect.H / turned.Size.Y);
		if (fit != "stretch" || icon.Rotation != 0f)
		{
			float contain = Math.Min(scale.X, scale.Y);
			scale = Vector2.One * (fit switch { "none" => 1f, "scale_down" => Math.Min(1f, contain), _ => contain });
		}
		Vector2 drawn = turned.Size * scale;
		icon.OffsetLeft += ((float)rect.W - drawn.X) / 2f - turned.Position.X * scale.X;
		icon.OffsetTop += ((float)rect.H - drawn.Y) / 2f - turned.Position.Y * scale.Y;
		icon.OffsetRight = icon.OffsetLeft + natural.X;
		icon.OffsetBottom = icon.OffsetTop + natural.Y;
		icon.PivotOffset = Vector2.Zero;
		icon.Scale = scale;
		return scale;
	}

	/// <summary>
	/// A button drawn by its own picture, which fills it: with <c>fit = contain</c> as large as fits in the box in the
	/// picture's own ratio, in the middle - a round flag stays round - and otherwise the whole box.
	/// </summary>
	private static void Fit(CGuiButton button, CUiProps props, CUiRect rect)
	{
		Vector2 natural = button.NaturalSize;
		if (props.Text("fit") != "contain" || natural.X <= 0f || natural.Y <= 0f)
		{
			return;
		}
		Vector2 drawn = natural * Math.Min((float)rect.W / natural.X, (float)rect.H / natural.Y);
		button.OffsetLeft += ((float)rect.W - drawn.X) / 2f;
		button.OffsetTop += ((float)rect.H - drawn.Y) / 2f;
		button.OffsetRight = button.OffsetLeft + drawn.X;
		button.OffsetBottom = button.OffsetTop + drawn.Y;
	}

	private readonly Dictionary<CGuiListBox, CUiRail> _rails = new();

	/// <summary>
	/// A list where layout puts it (section 16): with <c>scroll = glide</c> moved by the pixel, and with a <c>rail</c> a strip
	/// at its right kept free of its rows for it, the list's own bar let go; its declared rows as wide as what is left.
	/// </summary>
	private void PlaceList(CGuiListBox list, CUiProps props, Rect2 room)
	{
		// The height it was laid out by: what it wants later is compared with this one, not with what it wanted under another look.
		if (list.WantedHeight is { } laid && _seatOf.TryGetValue(list, out CUiSeat? its))
		{
			its.Natural = new Vector2(0f, laid);
		}
		list.ShowGround(props.Text("draw", props.Text("style").Length > 0 ? "face" : "own") != "face");
		string scroll = props.Text("scroll", "rows");
		bool glides = scroll == "glide";
		if (scroll == "none")
		{
			list.DropBar();
			list.AsHighAsItsRows = true;
		}
		if (props.Has("pin"))
		{
			list.ScrollFrom(props.Text("pin"));             // the rows over the first of that window stay
		}
		else if (props.Get("uneven")?.IsTrue == true)
		{
			list.ScrollFrom("");                            // every one scrolls, by its own height
		}
		list.Space(props.Get("gap") is { } between ? (float)Look.NumberOf(between) : 0f,
			props.Get("border") is { } border ? (float)Look.NumberOf(border) : null);
		CUiValue? rail = props.Get("rail");
		float strip = 0f;
		if (glides)
		{
			list.Glides = true;
		}
		if (glides && rail is not null)
		{
			CUiRailRoom written = CUiRailRoom.Of(rail, Look);
			float width = (float)written.Width;
			strip = (float)written.Strip;
			if (!_rails.TryGetValue(list, out CUiRail? made))
			{
				list.DropBar();
				made = new CUiRail(_client, list);
				_rails[list] = made;
				ShownWith(made, list);
				// Beside the list, in the window it stands in - one inside this window goes and comes with its rails.
				(list.GetParent() ?? _window).AddChild(made);
				if (_seatOf.TryGetValue(list, out CUiSeat? listed) && NodeOf(listed) is { } railed)
				{
					UnderLaterWindows(made, railed);
				}
			}
			made.Ground = _seatOf.TryGetValue(list, out CUiSeat? on) && NodeOf(on) is { } stood ? GroundOf(stood) : _ground;
			made.Style(written.Track, written.Thumb);
			made.Stand(new Rect2(room.End.X - width, room.Position.Y, width, room.Size.Y));
			made.Visible = list.Visible;
			made.First = () => Settled(list);
			made.Follow();
		}
		else if (rail is not null)
		{
			_client.NotBuilt("rail", "a rail for a list scrolled by the row: with `scroll = glide` alone");
		}
		// Rows side by side share the width, the gap between them; a list scrolled by the row, or with rows that stay, has one.
		int across = glides && !props.Has("pin") && props.Get("across") is { } beside
			? Math.Max(1, (int)Look.NumberOf(beside)) : 1;
		if (strip > 0f)
		{
			bool before = list.ScrollsBesideRail;
			CUiStrip kept = new(!_strips.TryGetValue(list, out CUiStrip? was) || was.Kept, () => list.Count > 0, () => list.Scrolls, Widen);
			_strips[list] = kept;
			kept.Lay();
			if (list.ScrollsBesideRail != before && _seatOf.TryGetValue(list, out CUiSeat? asked) && _watched.ContainsKey(asked.Name))
			{
				Told(asked);                                // laid out by what it was: looked at again once this layout is done
			}
			return;
		}
		Widen(false);

		void Widen(bool kept)
		{
			float beside = kept ? strip : 0f;
			list.ScrollsBesideRail = kept;
			list.OffsetRight = list.OffsetLeft + room.Size.X - beside;
			list.Resize(new Vector2(room.Size.X - beside, room.Size.Y));
			list.StayWider = props.Has("pin") ? beside : 0f;
			list.Across = across;
			list.RowWidth = Mathf.Floor((room.Size.X - beside - 2f * list.Border - (across - 1) * list.Gap) / across);
			list.Relayout();                                // cut to its new height, which its offsets may have set already
		}
	}

	/// <summary>The strips of the lists and the boxes with a rail: each kept free only while there is more than shows (<see cref="CUiStrip"/>).</summary>
	private readonly Dictionary<Control, CUiStrip> _strips = new();

	/// <summary>
	/// A list's strip kept or let go as its rows came or went, before its rail is drawn; whatever stands in the window by whether
	/// it scrolls - the head over its columns - laid out again.
	/// </summary>
	private void Settled(Control beside)
	{
		if (IsInstanceValid(beside) && _strips.TryGetValue(beside, out CUiStrip? strip) && strip.Settle() && _seatOf.TryGetValue(beside, out CUiSeat? seat)
			&& _watched.ContainsKey(seat.Name))
		{
			Told(seat);
		}
	}

	/// <summary>A rail hidden and shown with what it stands beside: its screen hides a list without a layout after it.</summary>
	private static void ShownWith(CUiRail rail, Control beside)
	{
		beside.VisibilityChanged += () =>
		{
			if (IsInstanceValid(rail) && IsInstanceValid(beside) && rail.Visible != beside.Visible)
			{
				rail.Visible = beside.Visible;
			}
		};
	}

	private readonly Dictionary<CGuiOverlappingBox, CUiRail> _boxRails = new();

	/// <summary>
	/// A box where layout puts it (section 10.3): with <c>scroll = glide</c> its elements whole beside one another and moved along
	/// it, and with a <c>rail</c> a strip at its foot - at its right where it runs down - kept free for it.
	/// </summary>
	private void PlaceBox(CGuiOverlappingBox box, CUiProps props, Rect2 room)
	{
		bool glides = props.Text("scroll") == "glide";
		box.Gap = glides && props.Get("gap") is { } gap ? (float)Look.NumberOf(gap) : 0f;
		box.Glides = glides;
		CUiProps? keys = glides ? props.Get("rail")?.Block : null;
		if (_boxRails.TryGetValue(box, out CUiRail? made) && (keys is null || made.Across == box.Down))
		{
			made.LetGo();                                   // it has none under this look, or runs the other way
			_boxRails.Remove(box);
			made = null;
		}
		if (keys is null)
		{
			return;
		}
		CUiRailRoom rail = CUiRailRoom.Of(props.Get("rail")!, Look);
		(float width, float strip) = ((float)rail.Width, (float)rail.Strip);
		if (made is null)
		{
			_boxRails[box] = made = new CUiRail(_client, box) { Across = !box.Down };
			ShownWith(made, box);
			(box.GetParent() ?? _window).AddChild(made);
			if (_seatOf.TryGetValue(box, out CUiSeat? listed) && NodeOf(listed) is { } railed)
			{
				UnderLaterWindows(made, railed);
			}
		}
		made.Ground = _seatOf.TryGetValue(box, out CUiSeat? on) && NodeOf(on) is { } stood ? GroundOf(stood) : _ground;
		made.Style(rail.Track, rail.Thumb);
		if (box.Down)
		{
			var kept = new CUiStrip(!_strips.TryGetValue(box, out CUiStrip? was) || was.Kept, () => box.Count > 0, () => box.Scrolls,
				beside => box.OffsetRight = box.OffsetLeft + room.Size.X - (beside ? strip : 0f));
			_strips[box] = kept;
			kept.Lay();
			made.First = () => Settled(box);
			made.Stand(new Rect2(room.End.X - width, room.Position.Y, width, room.Size.Y));
		}
		else
		{
			box.OffsetBottom = box.OffsetTop + room.Size.Y - strip;
			made.Stand(new Rect2(room.Position.X, room.End.Y - width, room.Size.X, width));
		}
		made.Visible = box.Visible;
		made.Follow();
	}

	/// <summary>The rail beside a list or a box of this window's; null where it has none.</summary>
	private CUiRail? RailOf(Control element) => element switch
	{
		CGuiListBox list => _rails.GetValueOrDefault(list),
		CGuiOverlappingBox box => _boxRails.GetValueOrDefault(box),
		_ => null,
	};

	/// <summary>The middles of the <c>key</c>s of a name that can be pressed now, in the order they are drawn: what a script aims at (<c>CClickAims</c>).</summary>
	public IEnumerable<Vector2> KeysNamed(string name)
	{
		foreach (CUiHitArea area in _hits?.Areas ?? Array.Empty<CUiHitArea>())
		{
			if (area.Presses && area.Outline.Count > 0 && _tree.Nodes[area.Node] is { IsElement: false } node && node.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
			{
				yield return new Vector2((area.Outline.Min(point => point.X) + area.Outline.Max(point => point.X)) / 2f,
					(area.Outline.Min(point => point.Y) + area.Outline.Max(point => point.Y)) / 2f);
			}
		}
	}

	/// <summary>Whether a point of the window is in a node's hit area.</summary>
	private bool HitBy(int node, Vector2 point)
	{
		foreach (CUiHitArea area in _hits?.Areas ?? Array.Empty<CUiHitArea>())
		{
			if (area.Node == node)
			{
				return CUiPolygon.Contains(area.Outline, point.X, point.Y);
			}
		}
		return false;
	}

	/// <summary>
	/// Where the surface itself takes the pointer: over a <c>key</c> of the mod's, or a plate that swallows it - never over an
	/// element, which takes it itself, and nowhere else, so the map is clicked through the rest of the window.
	/// </summary>
	public override bool _HasPoint(Vector2 point) => TakesAt(-1, point);

	/// <summary>The same on a <c>lean</c> group's flat plane (<see cref="CUiLeanFace"/>); -1 is the window's own.</summary>
	internal bool TakesAt(int group, Vector2 point)
	{
		if (_hits is null || Buried)
		{
			return false;
		}
		for (int i = _hits.Areas.Count - 1; i >= 0; i--)
		{
			CUiHitArea area = _hits.Areas[i];
			if (area.Group != group || _tree.Nodes[area.Node].IsElement || IsAway(_tree.Nodes[area.Node]) || (_declared.IsMarker && !area.Presses) || !CUiPolygon.Contains(area.Outline, point.X, point.Y))
			{
				continue;                                   // of a marker its keys alone: the map is pressed through its plate
			}
			return true;
		}
		return false;
	}

	public override void _GuiInput(InputEvent @event) => Input_(@event, -1, this);

	/// <summary>The pointer over a part of the mod's, on the window itself or on a <c>lean</c> group's flat plane.</summary>
	/// <param name="over">What the event came to, which takes it.</param>
	internal void Input_(InputEvent @event, int group, Control over)
	{
		switch (@event)
		{
			case InputEventMouseMotion motion when _gripped:
				DragBy(motion.GlobalPosition - _gripAt);
				_gripAt = motion.GlobalPosition;
				over.AcceptEvent();
				break;
			case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheel:
				if (Wheel(wheel.Position, wheel.ButtonIndex == MouseButton.WheelUp ? -1 : 1, group) || !CUiScrollHold.Holds(this))
				{
					over.AcceptEvent();                          // else it goes up to the scroll this window stands in
				}
				break;
			case InputEventMouseMotion motion:
				Hover(PartAt(motion.Position, group));
				AskPlates();
				break;
			case InputEventMouseButton { ButtonIndex: MouseButton.Left } button:
				int at = PartAt(button.Position, group);
				_gripped = button.Pressed && at < 0 && group < 0 && GripsAt(button.Position);
				_gripAt = button.GlobalPosition;
				if (_gripped)
				{
					_deck?.Over(this);
				}
				if (button.Pressed && at >= 0)
				{
					_held = at;
					Stand(at);
				}
				else if (!button.Pressed && _held >= 0)
				{
					int was = _held;
					_held = -1;
					Stand(was);
					if (was == at)
					{
						Press(was);
					}
				}
				over.AcceptEvent();
				break;
		}
	}

	/// <summary>The pointer has left the surface, or a plane of its.</summary>
	internal void PointerGone()
	{
		Hover(-1);
		AskPlates();
	}

	public override void _Notification(int what)
	{
		if (what == NotificationMouseExit)
		{
			PointerGone();
		}
		else if (what == NotificationVisibilityChanged && _animated.Count > 0 && IsInsideTree() && _layout is not null)
		{
			ShownAgain();
		}
		if (what == NotificationVisibilityChanged && (_rebuild || _repaint || _factChanged || _follow || _grown || _told.Count > 0 || _painter is { Alive: > 0 })
			&& IsInsideTree() && IsVisibleInTree())
		{
			_client.Animator(this).Want(this);
		}
	}

	/// <summary>The mod's own pressable part under a point - a <c>key</c> or a <c>field</c> - or -1.</summary>
	private int PartAt(Vector2 point, int group)
	{
		CUiHitArea? area = _hits?.Within(group, point.X, point.Y);
		return area is { Presses: true } && !_tree.Nodes[area.Node].IsElement && !IsAway(_tree.Nodes[area.Node]) ? area.Node : -1;
	}

	private void LeaveDead()
	{
		if (IsInstanceValid(this) && _hover >= 0 && _hits?.Areas.Any(area => area.Node == _hover && area.Presses) == false)
		{
			Hover(-1);
		}
	}

	private void Hover(int node)
	{
		if (node == _hover)
		{
			return;
		}
		int was = _hover;
		_hover = node;
		if (was >= 0)
		{
			Stand(was);
			Publish(_tree.Nodes[was].Props.Get("point")?.Block, _tree.Nodes[was], taken: false);
		}
		if (node >= 0)
		{
			Stand(node);
			Publish(_tree.Nodes[node].Props.Get("point")?.Block, _tree.Nodes[node]);
		}
		Paint();
	}

	/// <summary>What a node's <c>tooltip</c> says now, in the mod's words; nothing where it has none.</summary>
	private string TipOf(CUiTreeNode node, string key = "tooltip")
	{
		string words = node.EffectiveProps(_conditions).Text(key);
		string text = words.Contains('[') ? CUiBindingEval.Text(words, _sources.Within(node.Window), Look) : words;
		return text.Length > 0 ? _client.Context.Localisation.Localise(text) : "";
	}

	/// <summary>What the part under the pointer says in a tooltip, and where it stands on the screen; null where it says nothing.</summary>
	public (string Text, Vector2 At)? Tip
	{
		get
		{
			if (_hover < 0 || _hover >= _tree.Nodes.Count || !_layout.Boxes.TryGetValue(_hover, out CUiBox? box)
				|| TipOf(_tree.Nodes[_hover]) is not { Length: > 0 } words)
			{
				return null;
			}
			var corner = new Vector2((float)box.Rect.X, (float)box.Rect.Y);
			return (words, LeanOver(_tree.Nodes[_hover]) is { } plane ? CUiLeanPane.Seen(plane.Face, corner) : CUiLeanPane.Seen(this, corner));
		}
	}

	/// <summary>A part's states as the pointer has them: <c>hover</c>, <c>held</c>.</summary>
	private void Stand(int node)
	{
		var states = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		if (node == _hover)
		{
			states.Add("hover");
		}
		if (node == _held)
		{
			states.Add("held");
		}
		Walked(node, states);
		if (Aim(_tree.Nodes[node], states) | AimFollowers(_tree.Nodes[node], states))
		{
			TakeHits();
			_client.Animator(this).Want(this);
		}
	}

	/// <summary>A part pressed: its style's press sound, then what its <c>press</c> or <c>on_press</c> does (section 13.5).</summary>
	private void Press(int node)
	{
		CUiTreeNode part = _tree.Nodes[node];
		if (_targets.GetValueOrDefault(node) is { } style && style.Sounds.TryGetValue("press", out string? sound))
		{
			Play(sound, Loudness(style));
		}
		CUiProps props = part.EffectiveProps(_conditions);
		if ((props.Get("press") ?? props.Get("on_press")) is { } action)
		{
			Act(action, part);
		}
	}

	// ---- what the elements hold --------------------------------------------------------------------------------------

	private readonly Dictionary<int, CUiSeat?> _seatByNode = new();

	private CUiSeat? SeatOf(CUiTreeNode node)
	{
		if (!_seatByNode.TryGetValue(node.Id, out CUiSeat? seat))
		{
			seat = SeatFor(node);
			_seatByNode[node.Id] = seat;
		}
		return seat;
	}

	private CUiSeat? SeatFor(CUiTreeNode node)
	{
		foreach (CUiSeat seat in _seats)
		{
			if (seat.Name.Equals(node.Name, StringComparison.OrdinalIgnoreCase)
				&& seat.Window.Equals(node.Window.Length == 0 ? _type.Name : node.Window, StringComparison.OrdinalIgnoreCase))
			{
				return seat;
			}
		}
		return null;
	}

	/// <summary>
	/// The element of a name, as a window asks for it: its own before the surface's window's, and that before one of another
	/// window put in it - the intelligence screen's two panels both hold a <c>value_active_spies</c>.
	/// </summary>
	private CUiSeat? SeatNamed(string name, string window = "")
	{
		CUiSeat? found = null;
		foreach (CUiSeat seat in _seats)
		{
			if (!seat.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}
			if (seat.Window.Equals(window.Length > 0 ? window : _type.Name, StringComparison.OrdinalIgnoreCase))
			{
				return seat;
			}
			if (found is null || (!found.Window.Equals(_type.Name, StringComparison.OrdinalIgnoreCase) && seat.Window.Equals(_type.Name, StringComparison.OrdinalIgnoreCase)))
			{
				found = seat;
			}
		}
		return found;
	}

	private CUiTreeNode? NodeOf(CUiSeat seat)
	{
		if (!ReferenceEquals(seat.InTree, _tree))
		{
			seat.InTree = _tree;
			seat.Node = NodeFor(seat);
		}
		return seat.Node;
	}

	private CUiTreeNode? NodeFor(CUiSeat seat)
	{
		foreach (CUiTreeNode node in _tree.Nodes)
		{
			if (node.IsElement && node.Name.Equals(seat.Name, StringComparison.OrdinalIgnoreCase)
				&& (node.Window.Length == 0 ? _type.Name : node.Window).Equals(seat.Window, StringComparison.OrdinalIgnoreCase))
			{
				return node;
			}
		}
		return null;
	}

	/// <summary>What a node writes: an element's words as its screen wrote them; a part's, and an element's given a <c>text</c>, in the mod's words, bound.</summary>
	private string? WordsFor(CUiTreeNode node) => WrittenIn(node) is { } words ? _client.Drawn(words) : null;

	private string? WrittenIn(CUiTreeNode node)
	{
		if (node.IsElement && !(node.Kind.Name is "button" or "checkbox" or "text" && node.EffectiveProps(_conditions).Has("text")))
		{
			return SeatOf(node) is { } seat && IsInstanceValid(seat.Control) ? WordsOf(seat.Control) : null;
		}
		CUiValue? text = node.EffectiveProps(_conditions).Get("text");
		if (text is null)
		{
			return null;
		}
		string words = text.Form == EUiValueForm.Binding || text.Text.Contains('[')
			? CUiBindingEval.Text(text.Text, _sources.Within(node.Window), Look)
			: text.Text;
		return node.EffectiveProps(_conditions).Get("verbatim")?.IsTrue == true ? words : _client.Context.Localisation.Localise(words);
	}

	/// <summary>What a node's <c>change</c> runs through: its words, or a meter's share as a figure.</summary>
	private string? TextOf(int node) => _tree.Nodes[node] is not { } tree ? null : tree.Kind.Name != "meter" ? WordsFor(tree)
		: tree.EffectiveProps(_conditions).Get("value") is { Form: EUiValueForm.Binding } bound
			? CUiBindingEval.Text(bound.Text, _sources.Within(tree.Window), Look) : null;

	private static string? WordsOf(Control control) => control switch
	{
		CGuiTextBox text => text.Text,
		CGuiButton button => button.CaptionText,
		_ => null,
	};

	/// <summary>Where an element's <c>.gui</c> declaration puts it: a <c>free</c> child that says no place of its own.</summary>
	private CUiRect? DeclaredRect(CUiTreeNode node)
	{
		if (SeatOf(node) is not { } seat || seat.Control is not CGuiObject element || element.GuiType is not { } type)
		{
			return null;
		}
		Vector2 size = element is CGuiWindow { OwnSurface: { } put } ? put.LaidSize
			: element is CGuiTextBox { Text.Length: > 0 } written ? new Vector2(seat.DeclaredSize.X, written.DrawnHeight)
			: element is CGuiIcon { NaturalSize: { X: > 0f } natural } ? natural
			: element is CGuiListBox { WantedHeight: { } wanted } ? new Vector2(seat.DeclaredSize.X, wanted) : seat.DeclaredSize;
		return new CUiRect(type.Position.X, type.Position.Y, size.X, size.Y);
	}

	/// <summary>The states an element is in, as its screen and the pointer have it (section 9.3).</summary>
	public static HashSet<string> StatesOf(Control control)
	{
		var states = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		Add("urgent", control is CGuiObject { Urgent: true });
		switch (control)
		{
			case CGuiButton button:
				Add("hover", button.Hovered);
				Add("held", button.Held);
				Add("disabled", button.Disabled || button.IsGreyed);
				Add("chosen", button.Chosen);
				Add("checked", button.IsCheckbox && button.Checked);
				break;
			case CGuiTextBox text:
				Add("disabled", text.IsGreyed);
				Add("empty", text.Text.Length == 0);
				break;
			case CGuiScrollbar bar:
				Add("hover", bar.Pointed != EScrollbarPart.None || bar.Held);
				Add("held", bar.HeldPart != EScrollbarPart.None);
				Add("disabled", bar.Locked || bar.IsGreyed);
				break;
			case CGuiListBox list:
				Add("disabled", list.IsGreyed);
				Add("empty", list.Count == 0);
				Add("scrolls", list.ScrollsBesideRail);
				break;
			case CGuiIcon icon:
				Add("disabled", icon.IsGreyed || icon.Look == EButtonLook.Disabled);
				break;
			case CGuiObject element:
				Add("disabled", element.IsGreyed);
				break;
		}
		return states;

		void Add(string state, bool on)
		{
			if (on)
			{
				states.Add(state);
			}
		}
	}

	/// <summary>A named element's states, for a condition; none where the window has no such element.</summary>
	public IReadOnlySet<string> StatesOf(string element, string window = "") =>
		SeatNamed(element, window) is { } seat && IsInstanceValid(seat.Control) ? StatesNow(seat, NodeOf(seat)) : NoStates;

	public int FrameOf(string element, string window = "") => FrameOf(SeatNamed(element, window)?.Control);

	private static int FrameOf(Control? control) => control switch
	{
		CGuiButton button => button.Frame,
		CGuiIcon icon => icon.Frame,
		_ => 0,
	};

	/// <summary>Whether the window has an element and its screen shows it, whether or not the variant on screen places it.</summary>
	public bool Shows(string element, string window = "") => SeatNamed(element, window) is { } seat && Shows(seat);

	/// <summary>A window on its way out is still drawn and no longer shown: what asks changes as it begins to go.</summary>
	private static bool Shows(CUiSeat seat) => IsInstanceValid(seat.Control)
		&& (seat.HiddenByVariant || (seat.Control is CGuiWindow window ? window.IsUp : seat.Control.Visible));

	/// <summary>The flag of the country an element shows (<c>flag_of</c>); null where it shows none.</summary>
	private Texture2D? FlagOf((string Element, string Window) asked) => SeatNamed(asked.Element, asked.Window)?.Control switch
	{
		CGuiButton { Country: { } country } => _client.Context.Shields.Flag(country),
		CGuiIcon { Country: { } country } => _client.Context.Shields.Flag(country),
		_ => null,
	};

	public int RowsOf(string element, string window = "") => SeatNamed(element, window)?.Control is CGuiListBox list ? list.Count : 0;

	/// <summary>What the engine wrote into a named element, for a binding (section 13.3); null where the path leads nowhere.</summary>
	public string? ElementValue(string name, string field, string window = "") =>
		SeatNamed(name, window) is { } seat && IsInstanceValid(seat.Control) ? ValueOf(seat, field) : null;

	/// <summary>The ground a node stands on, the window's where the node's own tree says none.</summary>
	private string GroundOf(CUiTreeNode node) => node.Ground.Length > 0 ? node.Ground : _ground;

	/// <summary>The colour of the first escape in a text, as the theme draws its letter (<c>colour.code_X</c>); nothing where it has none.</summary>
	private string CodeColour(string? words)
	{
		int at = words?.IndexOf(CColouredText.Escape) ?? -1;
		return at >= 0 && at + 1 < words!.Length && Look.Has("colour", "code_" + words[at + 1]) ? Look.Colour("code_" + words[at + 1]).ToString() : "";
	}

	private string? ValueOf(CUiSeat seat, string field)
	{
		Control control = seat.Control;
		return field switch
		{
			"text" => WordsOf(control),
			"plain" => WordsOf(control) is { } words ? CColouredText.Strip(words) : null,
			"frame" => FrameOf(control).ToString(System.Globalization.CultureInfo.InvariantCulture),
			"rows" => (control is CGuiListBox rows ? rows.Count : 0).ToString(System.Globalization.CultureInfo.InvariantCulture),
			"value" => control switch
			{
				CGuiIcon { Progress: { } progress } => (progress / 100.0).ToString(System.Globalization.CultureInfo.InvariantCulture),
				CGuiIcon { FrameCount: > 1 } icon => (icon.Frame / (double)icon.FrameCount).ToString(System.Globalization.CultureInfo.InvariantCulture),
				CGuiListBox list => list.ScrollShare.ToString(System.Globalization.CultureInfo.InvariantCulture),
				CGuiScrollbar bar => bar.Share.ToString(System.Globalization.CultureInfo.InvariantCulture),
				_ => null,
			},
			// Its tint, or a bar's own colour; a text's, the first its words are given; nothing while its screen hides it.
			"colour" => control is CGuiTextBox written ? Shows(seat) ? CodeColour(written.Text) : ""
				: control is CGuiIcon tinted ? !Shows(seat) ? "" : (tinted.BarColour ?? tinted.Tinted) is { } colour ? "#" + colour.ToHtml(false) : "" : null,
			"country" => control switch
			{
				CGuiButton { Country: { } country } => country.Tag.ToString(),
				CGuiIcon { Country: { } country } => country.Tag.ToString(),
				_ => null,
			},
			_ => null,
		};
	}
}
