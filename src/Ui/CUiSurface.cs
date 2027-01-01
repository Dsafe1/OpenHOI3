using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Content;
using OpenHOI3.Content.Gui;
using OpenHOI3.Content.Ui;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Decks;
using OpenHOI3.Interface.Ui.Draw;
using OpenHOI3.Interface.Ui.Hits;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Motion;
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
		var begun = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (CUiProp fact in client.Set.Variants(declared).Prepend(declared).SelectMany(any => any.Props.Get("facts")?.Block?.All ?? CUiProps.Empty.All))
		{
			if (begun.Add(fact.Key))
			{
				Begin(fact);
			}
		}
		_changedFacts.Clear();                              // what a fact begins with is no change of it: nothing plays, and sounds, for that
		TakeVeil();
		window.VisibilityChanged += WindowShownOrHidden;
		window.ChildEnteredTree += PutIn;
		Watch();
	}

	/// <summary>The facts of the window's that nobody has said anything of since a declaration began them (section 13.4), and what with.</summary>
	private readonly Dictionary<string, string> _begun = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>A fact is published, whatever it had: it is its screen's or a key's now, and no longer the declaration's to begin.</summary>
	internal void FactSaid(string name) => _begun.Remove(name);

	private void Begin(CUiProp fact)
	{
		string text = FactText(fact.Value, null);
		_window.Publish(fact.Key, text);
		_begun[fact.Key] = text;
		_changedFacts.Remove(fact.Key);                     // no change of it: nothing plays for it
	}

	/// <summary>The window's declaration is another theme's own now: a fact it begins otherwise takes that, where nobody has said it since.</summary>
	private void BeginFactsAgain()
	{
		foreach (CUiProp fact in _declared.Props.Get("facts")?.Block?.All ?? CUiProps.Empty.All)
		{
			if (_begun.TryGetValue(fact.Key, out string? was) && was != FactText(fact.Value, null))
			{
				Begin(fact);
			}
		}
	}

	/// <summary>Whether the declaration places an element of a window's by that name, in any variant.</summary>
	public bool Places(string element) => _tree.Elements.Contains(element);

	/// <summary>
	/// Whether the window's declaration under the look chosen now lays that window out in it: a theme's own may be another arrangement
	/// (section 8.4), and a density's patch too, which its screen goes by. Asked of the tree that look gives, so that a window a template
	/// or a patch places counts; this surface's own may still be the look's before.
	/// </summary>
	public bool HasNow(string window)
	{
		if (!ReferenceEquals(Look, _askedUnder))
		{
			(_askedUnder, _asked) = (Look, _client.TreeOf(_client.FindWindow(_type.Name, _within) ?? _declared, _conditions));
		}
		return _asked!.HasWindow(window);
	}

	private CUiLook? _askedUnder;
	private CUiTree? _asked;

	/// <summary>
	/// Its screen wants an element hidden: said also of one the variant on screen leaves out and has hidden already, which would come
	/// back with a look that places it, whatever its screen wished meanwhile.
	/// </summary>
	public void HiddenByScreen(Control element)
	{
		if (_seatOf.TryGetValue(element, out CUiSeat? seat))
		{
			seat.HiddenByVariant = false;
		}
	}

	/// <summary>Whether an element takes no pointer under the look now (<c>hit = none</c>): what lies under it answers there.</summary>
	public bool LetsPointerBy(Control element) => _seatOf.TryGetValue(element, out CUiSeat? seat)
		&& NodeOf(seat)?.EffectiveProps(_conditions).Text("hit") == "none";

	/// <summary>Whether the declaration has a <c>place</c> of that name, where its screen puts what it makes (section 11.4).</summary>
	public bool IsPlace(string name) => _tree.Places.Contains(name);

	/// <summary>Whether a window placed in this one is laid out from the declaration: its node holds what is in it.</summary>
	public bool LaysOut(string window) => _tree.LaidInside.Contains(window) || _tree.Nodes.Any(node => node.IsElement && node.Kind.Name == "window"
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
		if (OwnHeight() is { } height && (_given ??= _client.LastGiven.TryGetValue(_type.Name, out (double Width, double Lost) last) ? last.Width : null) is { } width)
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
	private double? OwnHeight() => _window.LaidBy is not null || _givenHeight is not null || _givenLeast > 0 ? null
		: _declared.IsMarker ? Look.OwnHeightOf(_declared) : Look.OwnHeightOf(_type.Name, _within);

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

	/// <summary>Whether it is only drawn once where nobody sees it (<see cref="CUiUnseenView"/>), and is no window of the screen's.</summary>
	internal bool Unseen { get; private set; }

	public override void _EnterTree()
	{
		_painter ??= new CUiCanvasPainter(_client, GetCanvasItem());
		TellPainter();
		Unseen = CUiUnseenView.Holds(this);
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
			&& _active.Count == 0 && (_way is null || _layout?.Wide is { Covers: true }) && _motion is null && _deck is null && _scrolls.Count == 0 && _views.Count == 0)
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
			_factChanged = false;                           // laid out by the facts as they are; one a slider tells as it is laid out lays it out again
			Build(now);
		}
		bool layout = _factChanged;
		_factChanged = false;
		bool aimed = false;
		foreach (CUiSeat seat in _told)
		{
			if (!IsInstanceValid(seat.Control) || IsHidden(seat))
			{
				continue;                                   // under a wide panel: looked at as it is seen again
			}
			if (_watched.TryGetValue(seat.Name, out bool pointer) && ReadOf(seat, pointer) is var read && read != seat.Read)
			{
				seat.Read = read;
				layout |= !Say(seat.Name);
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
			if (seat.Control is CGuiOverlappingBox { Fits: true } fitting && fitting.WholeWidth != seat.Natural.X)
			{
				seat.Natural = new Vector2(fitting.WholeWidth, 0f);
				layout = true;                              // as wide as what it holds, which is another thing now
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
		bool widening = StepWide(now);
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
		return _active.Count > 0 || moving || widening || gliding || _painter is { Alive: > 0 };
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
		if (NodeOf(seat) is not { } node)
		{
			return false;
		}
		if (node.EffectiveProps(_conditions).Has("text"))
		{
			// The mod's words stand there, bound: where they say the element's they are written as that is seen to have changed (Say).
			return _saying.ContainsKey(seat.Name) && (!_life.TryGetValue(node.Id, out CUiNodeLife? life) || life.Change is null);
		}
		return !string.IsNullOrEmpty(words) && seat.Bare && Rewrite(node, _client.Drawn(words));
	}

	/// <summary>A node's words, as they are drawn, put in its box alone; false where the box is not as large whatever they are.</summary>
	private bool Rewrite(CUiTreeNode node, string words)
	{
		if (words.Length == 0 || !_layout.Boxes.TryGetValue(node.Id, out CUiBox? box) || box.Text is null || _options is null || !Holds(node, box, true) || !Holds(node, box, false))
		{
			return false;
		}
		box.Text = box.TextStyle.Upper ? words.ToUpperInvariant() : words;
		CUiLayout.Within(box, _options);
		TakeCut(node.Id, box);
		LifeOf(node.Id);
		_active.Add(node.Id);
		return true;
	}

	/// <summary>
	/// Whether a box is as wide, or as high, whatever stands in it: fixed so, or filling across its parent where that is so - a line of
	/// words in a column of a fixed width.
	/// </summary>
	private bool Holds(CUiTreeNode node, CUiBox box, bool across) => (across ? box.Width : box.Height) is var length && (length.IsFixed
		|| length.Kind == EUiLength.Fill && node.Parent is { } parent && _layout.Boxes.TryGetValue(parent.Id, out CUiBox? around)
			&& around.Kind == (across ? EUiBoxKind.Column : EUiBoxKind.Row) && around.Children.Contains(box) && Holds(parent, around, across));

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
			_heldAt = CUiAnimator.Wall;
		}
		if (lit != wasLit && IsAway(node))
		{
			return true;                                    // on its way out: it is not heard
		}
		if (lit && !wasLit && target.Sounds.TryGetValue("hover", out string? sound))
		{
			Play(sound, Loudness(target));
		}
		else if (wasLit && !lit && CUiAnimator.Wall - _heldAt > AfterPress && !_leaving && target.Sounds.TryGetValue("leave", out string? left))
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
	internal void Touched() => _heldAt = CUiAnimator.Wall;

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
		// A theme that has the window whole for itself has other nodes, and what they play as they come is begun by the build: with
		// nothing else moving, no frame would be asked for and they stood at its first pose, unseen.
		if (_active.Count > 0)
		{
			_client.Animator(this).Want(this);
		}
	}

	/// <summary>The tree under the look as it is now, and everything kept for the old one let go: to be laid out next.</summary>
	private void TakeLook()
	{
		_stale = false;
		KeepViews();
		KeepLeans();
		if ((_declared.IsMarker ? _client.Set.FindMarker(_type.Name, _client.Look.Themes) : _client.FindWindow(_type.Name, _within)) is { } theirs)
		{
			bool another = !ReferenceEquals(_declared, theirs);
			_declared = theirs;                             // a theme may have the window, or the marker, whole for itself (section 8.4)
			if (another)
			{
				BeginFactsAgain();
			}
		}
		List<(CUiTreeNode Node, CUiNodeLife? Life)> played = _animated.Select(node => (node, _life.GetValueOrDefault(node.Id))).ToList();
		CUiTree was = _tree;
		_tree = TreeNow();
		HashSet<string>? hovered = _life.GetValueOrDefault(_hover)?.States, held = _life.GetValueOrDefault(_held)?.States;
		PointAgain(was);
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
		if (_hover >= 0 && hovered is not null)
		{
			LifeOf(_hover).States = hovered;                // lit as it was, the pointer still over it
		}
		if (_held >= 0 && held is not null)
		{
			LifeOf(_held).States = held;
		}
		GoOnPlaying(played);
	}

	/// <summary>
	/// What the window's nodes were playing goes on under another look, and what they had played is not played again: a node that
	/// was there has not come. Where the look has other nodes that move, those that were there are the first of each name.
	/// </summary>
	private void GoOnPlaying(List<(CUiTreeNode Node, CUiNodeLife? Life)> played)
	{
		bool turned = _still != Look.Still;
		_still = Look.Still;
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
			if (turned)
			{
				TurnStill(node, life);
			}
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

	/// <summary>Whether nothing moved under the look its nodes' lives were taken under (section 14.2).</summary>
	private bool _still;

	/// <summary>
	/// The player has said that nothing moves, or that it does again, with the window up: what a node was playing is at its end,
	/// what swells stands lit or swells again, and a loop without end is let go or begun.
	/// </summary>
	private void TurnStill(CUiTreeNode node, CUiNodeLife life)
	{
		if (Look.Still && life.Play is { } play)
		{
			life.Play = CUiAnimationPlay.Stilled(play.Spec) is { } ended ? (ended, play.Since) : null;
		}
		foreach (CUiValue animation in node.Props.Every("animate"))
		{
			if (CUiAnimationPlay.Read(animation, Look) is not { } spec)
			{
				continue;
			}
			IReadOnlyList<CUiPulse> pulses = CUiPulse.Of(spec, _now, Look);
			if (life.Pulses is { } swelling && pulses.Count > 0 && pulses.Select(pulse => pulse.Layer).SequenceEqual(swelling.Select(pulse => pulse.Layer)))
			{
				life.Pulses = pulses;
			}
			if (life.There && spec.Loop < 0 && spec.Kind != "pulse" && spec.Props.Text("on", "shown") == "shown")
			{
				life.Play = (spec, _now);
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
		CUiWindow? fresh = _declared.IsMarker ? set.FindMarker(_type.Name, _client.Look.Themes) : set.FindWindow(_type.Name, _within, _client.Look.Themes);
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
		MayWait = false;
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
			if (_watched.TryGetValue(seat.Name, out bool pointer) && IsInstanceValid(seat.Control))
			{
				seat.Read = ReadOf(seat, pointer);          // what the window is laid out by from here on: a change is told from this, not from what it was before
			}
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
		CUiWide? wide = TakeWide(now);
		_layout = new CUiLayoutBuilder(sheet, _conditions)
		{
			Wide = wide,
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
		if (_window.LaidBy is null && _given is null && _client.LastGiven.TryGetValue(_type.Name, out (double Width, double Lost) last))
		{
			(_given, _givenLost) = last;
		}
		if (_window.LaidBy is null && _given is { } given)
		{
			_root.Width = CUiLength.Units(given);
			if (_givenHeight is { } tall)
			{
				_root.Height = CUiLength.Units(tall);
			}
		}
		_root.LeastHeight = Math.Max(_root.LeastHeight, _givenLeast);
		_root.HoldsItsFills = _givenLeast > 0;
		CUiLayoutOptions options = _options = new CUiLayoutOptions(_client.Measure) { Scale = scale, LeastText = look.Number("least_text", 11) };
		CUiRect screen = Screen();
		_laidFor = (screen.W, screen.H, scale);
		bool sized = Under || FillsScreen || _givenHeight is not null || CUiWindowPlace.SizesHeight(_declared.Props.Get("place")?.Block);
		CUiRect placed = CUiWindowPlace.Lay(_root, options, screen, sized, () => PlaceOf(screen), _window.LaidBy is null && _given is not null ? _givenLost : 0);
		_layout.PlaceWide(_root, options);
		double needed = _givenLeast > 0 ? _root.NeededHeight : 0;
		bool needs = Math.Abs(needed - Needed) > 0.01;
		Needed = needed;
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
			Growing = GrowingTo,
			Under = PlateUnder,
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
		LayFields();
		PlayShown(now);
		_list = _drawer.Build();
		TakeCut();
		TakeHits();
		if (_hover >= 0 && !_hits!.Areas.Any(area => area.Node == _hover && area.Presses))
		{
			Callable.From(LeaveDead).CallDeferred();        // a key that can no longer be pressed is lit no longer
		}
		if (_given is { } laidIn && _givenHeight is null)
		{
			_heights.RemoveAll(laid => Math.Abs(laid.Width - laidIn) < 0.01);
			_heights.Add((laidIn, placed.H));
			if (_heights.Count > 2)
			{
				_heights.RemoveAt(0);
			}
		}
		PlaceWindow(placed);
		PlaceElements();
		LayWide();
		LetGoViews();
		LetGoLeans();
		PoseViews();
		PoseGroups();
		SwayElements();
		DrawnRect = Drawn();
		HookPlates();
		_client.TellRelaid(_type.Name);
		if (needs)
		{
			NeedChanged?.Invoke();
		}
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
			_painter.PlateOf = node => _tree.Nodes[node] is var panel && _panes.TryGetValue(KeyOf(panel), out CUiWidePane? pane) ? pane.Face : null;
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
		CUiAnimFrame? frame = null;
		if (life.Play is { } play)
		{
			if (!ReferenceEquals(life.Posed.Spec, play.Spec) || life.Posed.Since != play.Since || life.Posed.Now != _now || life.Posed.Place != box.Rect)
			{
				life.Posed = (play.Spec, play.Since, _now, box.Rect, CUiAnimationPlay.Sample(play.Spec, _now - play.Since, box.Rect, Look));
			}
			frame = life.Posed.Frame;
		}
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
		_painter.Paint(_list);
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
	private Control? _besideIt;
	private string? _besideHolder;

	/// <summary>
	/// What its screen brought it up beside, on the canvas: the anchor <c>beside</c>; the screen's corner before it has. Where that
	/// stands now - another density or theme has it elsewhere -, and where it last stood once it is gone or put away.
	/// </summary>
	public CUiRect BesideWhat
	{
		get
		{
			if (_besideIt is { } what && IsInstanceValid(what) && what.IsVisibleInTree())
			{
				_besideWhat = Measured(what, out _);
			}
			return _besideWhat ?? new CUiRect(0, 0, 0, 0);
		}
	}

	/// <summary>
	/// Its screen brings it up beside something of the interface - the key it was asked by (section 7, <c>beside</c>): where that
	/// stands in the window it is in, and that window where it is placed, whatever either is moving through now.
	/// </summary>
	public void StandBy(Control what)
	{
		_besideIt = what;
		_besideWhat = Measured(what, out CGuiWindow? holder);
		_besideHolder = holder?.OwnSurface?.WindowName;
		if (_besideHolder is not null && _beside.Add(_besideHolder))
		{
			_client.KeepStandsBy(this, IsInsideTree());
		}
		_stood = false;                                     // brought up there, not on its way from where it was last
		_follow = true;
		_factChanged = true;
		Wanted();
	}

	private static CUiRect Measured(Control what, out CGuiWindow? outermost)
	{
		outermost = null;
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
		return new CUiRect(start.X, start.Y, end.X - start.X, end.Y - start.Y);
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

	/// <summary>Where its file and its screen had the window before a declaration gave it a <c>place</c>; null while none has.</summary>
	private (Vector4 Anchors, Vector2 Corner)? _hadPlace;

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
			if (_window.Surface is null && _hadPlace is { } own)
			{
				// The theme before gave it a place: back where its file and its screen had it.
				(_window.AnchorLeft, _window.AnchorTop, _window.AnchorRight, _window.AnchorBottom) = (own.Anchors.X, own.Anchors.Y, own.Anchors.Z, own.Anchors.W);
				(_window.OffsetLeft, _window.OffsetTop) = (own.Corner.X, own.Corner.Y);
			}
			_hadPlace = null;
			// Where its file and its screen put it, as large as it lays out to - moved by its motion still, which stays in it.
			_window.OffsetRight = _window.OffsetLeft + (float)rect.W;
			_window.OffsetBottom = _window.OffsetTop + (float)rect.H;
			PlaceVeil();
			return;
		}
		// Its place, moved by where its motion has it.
		Vector2 off = _motionDelta - Within();
		_hadPlace ??= (new Vector4(_window.AnchorLeft, _window.AnchorTop, _window.AnchorRight, _window.AnchorBottom), new Vector2(_window.OffsetLeft, _window.OffsetTop));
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
}
