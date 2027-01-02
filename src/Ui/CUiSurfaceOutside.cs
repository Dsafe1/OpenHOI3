using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Content.Ui;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Ui.Bindings;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Ui;

/// <summary>Of a declared window's surface (<see cref="CUiSurface"/>), what the window depends on outside its own elements: the width what holds it gives, the facts and the page's data, the elements and the windows its conditions, bindings and place name.</summary>
public partial class CUiSurface
{
	private double? _given;
	private double? _givenHeight;
	private double _givenLost;
	private bool _factChanged;
	private bool _follow;

	/// <summary>The elements a condition's <c>of</c> or a binding reads, and whether one asks where the pointer is.</summary>
	private readonly Dictionary<string, bool> _watched = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>
	/// Of the watched, those that some node's bound <c>text</c> says, with the nodes that say it: where nothing else reads the element
	/// (<see cref="_readOtherwise"/>) those words alone are written again (<see cref="Say"/>) - the date of the top bar, each hour.
	/// </summary>
	private readonly Dictionary<string, List<CUiTreeNode>> _saying = new(StringComparer.OrdinalIgnoreCase);
	private readonly HashSet<string> _readOtherwise = new(StringComparer.OrdinalIgnoreCase);
	private readonly HashSet<string> _beside = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>The nodes whose face follows an element's states (<c>states_of</c>, section 9.4), by that element's name.</summary>
	private readonly Dictionary<string, List<CUiTreeNode>> _following = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>
	/// The width what holds the window gives it (section 11.2): a list its rows, a declared window one its screen put in it.
	/// The width last given a window of the name is what the next one is first laid out in, so a row is laid out once.
	/// </summary>
	/// <param name="tall">The height too, where what it stands in says one: laid out that high, whatever it holds.</param>
	/// <param name="lost">What the rounding to pixels took of the width: its words are broken as at the width before it (<see cref="CUiLayout.Run"/>).</param>
	public void Give(double width, double? tall = null, double lost = 0)
	{
		if (_given is { } known && Math.Abs(known - width) < 0.01 && Math.Abs(_givenLost - lost) < 1e-6 && Math.Abs((_givenHeight ?? -1) - (tall ?? -1)) < 0.01)
		{
			return;
		}
		_given = width;
		_givenHeight = tall;
		_givenLost = lost;
		_client.LastGiven[_type.Name] = (width, lost);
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

	private double _givenLeast;

	/// <summary>How high a row of a list that shares its height would be for what it holds alone; nought for any other.</summary>
	public double Needed { get; private set; }

	/// <summary>That is another: the other rows of its line are to be as high.</summary>
	public event Action? NeedChanged;

	/// <summary>The least height the list it is a row of gives it (section 10.3, <c>share</c>): it is higher where what it holds is; nought for none.</summary>
	public void GiveLeast(double least)
	{
		if (Math.Abs(_givenLeast - least) < 0.01)
		{
			return;
		}
		_givenLeast = least;
		if (_layout is null)
		{
			return;                                         // laid out so the first time
		}
		if (_stale)
		{
			_rebuild = true;
			return;
		}
		Relayout(CUiAnimator.Now, restyled: false);
	}

	/// <summary>The heights it was laid out to in the widths it was given, the two last ones: a row of a panel made wide and put back goes between them.</summary>
	private readonly List<(double Width, double Height)> _heights = new();

	/// <summary>
	/// Whether it is a row given another width by a panel made as large as the page, and not laid out in it yet: seen or not, it may
	/// be left to the next frame where this one has laid out enough (<see cref="CUiAnimator"/>).
	/// </summary>
	internal bool MayWait { get; private set; }

	/// <summary>
	/// The width given a row of a panel made as large as the page or put back, which is laid out in it in the animator's turn where it
	/// is seen, and else as it next is, or in a frame that has the time: until then as high as it came out in that width before, or as it is.
	/// </summary>
	/// <param name="sure">Only where that height is known: a row that is seen, or one over those that are, moves the others by it.</param>
	/// <param name="wait">Whether it may be left to the next frame though it is seen (<see cref="MayWait"/>).</param>
	/// <returns>False where it is to be laid out now.</returns>
	public bool GiveLater(double width, bool sure, bool wait)
	{
		int known = _heights.FindIndex(laid => Math.Abs(laid.Width - width) < 0.01);
		if (_layout is null || !IsInsideTree() || (sure && known < 0))
		{
			return false;
		}
		if (_given is { } now && Math.Abs(now - width) < 0.01 && _givenHeight is null)
		{
			return true;
		}
		_given = width;
		_givenHeight = null;
		_givenLost = 0;
		_client.LastGiven[_type.Name] = (width, 0);
		Size_(width, known < 0 ? Placed.H : _heights[known].Height);
		_rebuild = true;
		MayWait = wait;
		_client.Animator(this).Want(this);                  // passed over there while it is out of sight
		_client.Animator(this).Later(this);
		return true;
	}

	/// <summary>Let off the width it was given: as wide as what it holds again, where a density places it as it comes and another in a column.</summary>
	private void AskAgain()
	{
		_given = _givenHeight = null;
		_givenLost = 0;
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
		_saying.Clear();
		_readOtherwise.Clear();
		_beside.Clear();
		_measuresOthers = false;
		AsksWhatIsOpen = false;
		_following.Clear();
		_scrolls.Clear();
		_tables.Clear();
		_sliders.Clear();
		_fields.Clear();
		_views.Clear();
		_groups.Clear();
		_wides.Clear();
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
			if (node.Kind.Name == "field")
			{
				_fields.Add(node);
			}
			if (node.Kind.Name == "view")
			{
				_views.Add(node);
			}
			if (node.Kind.Name == "group" && node.Props.Text("effect") is "lean" or "sway" or "with_scene")
			{
				_groups.Add(node);
			}
			if (CUiWide.Widens(node))
			{
				_wides.Add(node);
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
				WatchBound(style.Props, null);                  // a layer's frame or colour, asked of an element
			}
			foreach (CUiProp prop in node.Props.All)
			{
				if (prop.Key == "flag_of")
				{
					WatchFor(prop.Value.Text);
				}
				if (prop.Value.Text.Contains(':') && Beside(prop.Value.Text))
				{
					_measuresOthers = true;
				}
			}
			WatchBound(node.Props, node);
		}
		FindPlates();
		HearKeys();
		foreach (CUiProp prop in _declared.Props.Get("place")?.Block?.All ?? CUiProps.Empty.All)
		{
			Beside(prop.Value.Text);
		}
		if (_besideHolder is not null)
		{
			_beside.Add(_besideHolder);                     // the window that holds what it was brought up beside
		}
		_client.KeepStandsBy(this, IsInsideTree());
	}

	/// <summary>Whether it stands beside another window, or measures from one: the few that are told of every window laid out or moved.</summary>
	internal bool StandsBy => _beside.Count > 0;

	/// <summary>Whether it is among the ones the client keeps for that, and for their words (<see cref="CUiClient.WithWords"/>): the client's to set.</summary>
	internal bool KeptByStanding { get; set; }

	internal bool KeptByWords { get; set; }

	/// <summary>The elements a style's or a node's keys are bound to, found once for as long as the files' reading stands.</summary>
	private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<CUiProps, Tuple<HashSet<string>, HashSet<string>>> ElementsBound = new();

	/// <summary>The elements that keys are bound to, however deep in blocks they stand, watched for another value.</summary>
	/// <param name="says">The node whose <c>text</c> among them is its words; null for a style's keys.</param>
	private void WatchBound(CUiProps props, CUiTreeNode? says)
	{
		(HashSet<string> said, HashSet<string> otherwise) = ElementsBound.GetValue(props, static of => Tuple.Create(
			BoundIn(of, static key => key == "text"), BoundIn(of, static key => key != "text")));
		foreach (string element in otherwise)
		{
			WatchFor(element);
		}
		foreach (string element in said)
		{
			_watched.TryAdd(element, false);
			if (says is null)
			{
				_readOtherwise.Add(element);
				continue;
			}
			if (!_saying.TryGetValue(element, out List<CUiTreeNode>? nodes))
			{
				_saying[element] = nodes = new List<CUiTreeNode>();
			}
			nodes.Add(says);
		}
	}

	/// <summary>An element watched for more than the words some node says of it.</summary>
	private void WatchFor(string element)
	{
		_watched.TryAdd(element, false);
		_readOtherwise.Add(element);
	}

	/// <summary>
	/// The words of every node that says a watched element, bound, written again by themselves (<see cref="Rewrite(CUiTreeNode, string)"/>). False
	/// where the element is read for anything else, or one of them is not as large whatever it says: the window is to be laid out.
	/// </summary>
	private bool Say(string element)
	{
		if (_readOtherwise.Contains(element) || !_saying.TryGetValue(element, out List<CUiTreeNode>? nodes))
		{
			return false;
		}
		foreach (CUiTreeNode node in nodes)
		{
			if (_life.TryGetValue(node.Id, out CUiNodeLife? life) && life.Change is not null || WordsFor(node) is not { } words || !Rewrite(node, words))
			{
				return false;
			}
		}
		return true;
	}

	private static HashSet<string> BoundIn(CUiProps props, Func<string, bool> of)
	{
		var bound = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (CUiProp prop in props.All.Where(prop => of(prop.Key)))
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
				bound.UnionWith(BoundIn(block, static _ => true));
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
			WatchFor(shows);
		}
		if (conditions.Text("of") is { Length: > 0 } of)
		{
			_watched[of] = _watched.GetValueOrDefault(of) || conditions.Text("state") is "hover" or "held";
			_readOtherwise.Add(of);
		}
		else if (own.IsElement && (conditions.Has("frame") || conditions.Has("rows") || conditions.Has("rows_over")))
		{
			WatchFor(own.Name);               // its states are its style's own to follow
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
}
