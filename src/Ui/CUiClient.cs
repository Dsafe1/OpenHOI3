using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Content;
using OpenHOI3.Content.Gui;
using OpenHOI3.Content.Settings;
using OpenHOI3.Content.Ui;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Ui.Tokens;
using OpenHOI3.Interface.Ui.Tree;
using OpenHOI3.Ui.Materials;

namespace OpenHOI3.Ui;

/// <summary>
/// A game's interface language on the client (<c>docs/mechanics/uilanguage.md</c>, sections 5, 18 and 20.4): the
/// declarations every layer's <c>.ui</c> files make, read once in an enhanced game alongside the <c>.gui</c> files; the
/// look resolved for the theme and the density chosen and the canvas's width; what answers layout from Godot - the
/// typefaces, the measure of words, the pictures - and the materials; the one animator; and every surface made, so that
/// **a switch of theme or density, or the files read again, restyles them in place**: no element freed or made, the
/// screens holding what they held. Made only where some layer has the folder; with none, the client is not made and
/// every window is built as it always was.
/// </summary>
public sealed class CUiClient
{
	private readonly CDirectorySettings _directories;
	private readonly CGuiContext _context;
	private readonly List<CUiSurface> _surfaces = new();
	private readonly HashSet<string> _notBuilt = new(StringComparer.Ordinal);
	private readonly Dictionary<string, string> _chosen = new(StringComparer.OrdinalIgnoreCase);
	private double _canvasWidth = 1920;

	/// <summary>How many of the screen's pixels a unit of the canvas is, as last heard with its width.</summary>
	private double _scale = 1;

	/// <summary>How wide the canvas was last seen to be: what a window not yet put up is built for.</summary>
	public double CanvasWidth => _canvasWidth;

	private CUiAnimator? _animator;
	private CEscapeKey? _escape;
	private CUiInspector? _inspector;

	/// <summary>The window whose size is followed, while there is a surface to lay out by it.</summary>
	private Window? _root;

	private CUiClient(CDirectorySettings directories, CGuiContext context, CUiSet set)
	{
		_directories = directories;
		_context = context;
		Set = set;
		Faces = new CUiTypefaces(context.Fonts, directories);
		Measure = new CUiGodotMeasure(Faces);
		Pictures = new CUiGodotPictures(context.Sprites, context.Textures, sprite => Set.Masks.Contains(sprite));
		Look = CUiLook.Resolve(set, _chosen, _canvasWidth, still: Still, scale: _scale);
		Materials = new CUiMaterialBank(() => Set, () => Look, directories, Pictures);
	}

	/// <summary>
	/// The interface language of an enhanced game whose layers have <c>interface/openhoi/ui/</c>, read and checked against
	/// the <c>.gui</c> declarations and the older means of the same windows; null where there is nothing to read.
	/// </summary>
	public static CUiClient? Load(CDirectorySettings directories, CGuiContext context)
	{
		var clock = System.Diagnostics.Stopwatch.StartNew();
		CUiSet set = CUiEarly.Take(directories, context.Types) ?? CUiLoader.Load(directories, context.Types);
		CUiCanvasScale.Take(set);
		if (set.IsEmpty)
		{
			return null;
		}
		CUiOlderMeans.Check(set, context.WindowMotions, CDiagnostics.Problem);
		GD.Print($"Interface language: {set.Files.Count} files, {set.Windows.Count} windows, {set.Styles.Count} styles, "
			+ $"{set.Themes.Count} themes read in {clock.ElapsedMilliseconds} ms.");
		var client = new CUiClient(directories, context, set);
		CEnhancedSettings own = CEnhancedSettingsFile.Read(CEnhancedSettingsFile.DefaultPath(directories), _ => { });
		client.Choose(own.UiTheme, own.UiDensity);
		client.BeginFields();
		return client;
	}

	/// <summary>
	/// The interface language of what is drawn before a game's own is read: the set read already (<see cref="CUiEarly"/>), under
	/// the player's theme and density.
	/// </summary>
	internal static CUiClient Early(CDirectorySettings directories, CGuiContext context, CUiSet set)
	{
		var client = new CUiClient(directories, context, set) { _inspected = false };
		client.TakeChoice();
		return client;
	}

	/// <summary>The theme and the density as the player's settings have them now.</summary>
	internal void TakeChoice()
	{
		CEnhancedSettings own = CEnhancedSettingsFile.Read(CEnhancedSettingsFile.DefaultPath(_directories), _ => { });
		if (own.UiTheme != ChosenTheme || own.UiDensity != ChosenDensity)
		{
			Choose(own.UiTheme, own.UiDensity);
		}
		TakeMotion();
	}

	/// <summary>Whether the inspector and the watch on the files are this client's: the game's own, not the loading screen's.</summary>
	private bool _inspected = true;

	public CUiSet Set { get; private set; }

	public CUiLook Look { get; private set; }

	public CUiTypefaces Faces { get; }

	public CUiGodotMeasure Measure { get; }

	public CUiGodotPictures Pictures { get; }

	public CUiMaterialBank Materials { get; }

	public CGuiContext Context => _context;

	/// <summary>What a veil takes what lies under it towards: the theme's <c>colour.veil</c>, black where it gives none.</summary>
	public Color VeilColour => Look.Has("colour", "veil") && Look.Colour("veil") is var into ? new Color((float)into.R, (float)into.G, (float)into.B) : Colors.Black;

	/// <summary>The original's colours for a colour escape, for words kept in them (<c>codes = keep</c>).</summary>
	public CFontColourTable Colours => _context.Fonts.SharedColours;

	private readonly Dictionary<CUiWindow, CUiTree> _trees = new();

	/// <summary>Every style's chain under the look chosen, found once.</summary>
	internal Dictionary<string, List<CUiStyle>> StyleChains { get; } = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>
	/// A declaration's tree under the look chosen: built once for every window made from it - a list's hundred rows - where
	/// nothing but the look and the canvas says which of its patches hold.
	/// </summary>
	internal CUiTree TreeOf(CUiWindow declared, CUiWindowConditions conditions)
	{
		if (_trees.TryGetValue(declared, out CUiTree? known))
		{
			return known;
		}
		CUiTree tree = CUiTreeBuilder.Build(Set, declared, conditions, CDiagnostics.Problem, Look, entries: Interface.Ui.Bindings.CUiEntries.None);
		if (Set.Patches.All(patch => patch.When is null || Interface.Ui.Conditions.CUiConditionEval.SettledAtBuild(patch.When.Conditions)))
		{
			_trees[declared] = tree;
		}
		return tree;
	}

	/// <summary>The look is another, or the files were read again: everything kept under it let go.</summary>
	private void ForgetLook()
	{
		_trees.Clear();
		StyleChains.Clear();
	}

	private Interface.Text.CDayFirst? _dates;

	/// <summary>Words as they are drawn: the dates in them the day first where the theme has them so (section 8.2), the game's own words otherwise.</summary>
	public string Drawn(string words) => !Look.DayFirst ? words
		: (_dates ??= new Interface.Text.CDayFirst(_context.Localisation.Localise)).Written(words);

	/// <summary>Where the minimap rests, handed in by the game's session: the anchor <c>minimap</c>; null with no game.</summary>
	public Func<Rect2?>? Minimap { get; set; }

	private readonly Dictionary<string, CUiDeck> _decks = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>The deck of a name (<c>docs/mechanics/uilanguage.md</c>, section 11.8), made the first time a window names it.</summary>
	internal CUiDeck DeckOf(string name)
	{
		if (!_decks.TryGetValue(name, out CUiDeck? deck))
		{
			_decks[name] = deck = new CUiDeck();
		}
		return deck;
	}

	/// <summary>Where the last window of each <c>remember</c> was dragged to, on the canvas (<c>docs/mechanics/uilanguage.md</c>, section 11.3).</summary>
	internal Dictionary<string, (double X, double Y)> Remembered { get; } = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>The width last given a window of a name by what holds it (<see cref="CUiSurface.Give"/>).</summary>
	internal Dictionary<string, (double Width, double Lost)> LastGiven { get; } = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>Every surface made and not yet let go, the first made first.</summary>
	public IReadOnlyList<CUiSurface> Surfaces => _surfaces;

	/// <summary>The declaration a window is built from, for a parent where one is given for it alone; null where none.</summary>
	public CUiWindow? FindWindow(string window, string? within) => Set.FindWindow(window, within, Look.Themes);

	/// <summary>Another country screen or page is open, or none: every window that asks is laid out again.</summary>
	public void TellWhatIsOpen()
	{
		foreach (CUiSurface surface in _surfaces)
		{
			if (surface.AsksWhatIsOpen)
			{
				surface.FactChanged();
			}
		}
	}

	/// <summary>The surfaces in the tree that stand beside another window or measure from one, in the order they came.</summary>
	private readonly List<CUiSurface> _standing = new();

	/// <summary>
	/// A window laid out again, or drawn elsewhere, by its name: what stands beside it or a part of it is placed again. The few that
	/// do are told, and not every surface there is: three thousand of them each heard of every window a page laid out.
	/// </summary>
	internal void TellRelaid(string window)
	{
		for (int index = 0; index < _standing.Count; index++)
		{
			_standing[index].OtherMoved(window);
		}
	}

	/// <summary>A surface put in the tree, or read again there: kept among those told where it stands by another; gone from it, let go.</summary>
	internal void KeepStandsBy(CUiSurface surface, bool inTree)
	{
		bool keep = inTree && surface.StandsBy && !surface.Unseen;
		if (keep == surface.KeptByStanding)
		{
			return;
		}
		surface.KeptByStanding = keep;
		if (!keep)
		{
			_standing.Remove(surface);
			if (_standing.Count == 0)
			{
				_context.DrawnAtChanged -= TellRelaid;
			}
			return;
		}
		if (_standing.Count == 0)
		{
			_context.DrawnAtChanged += TellRelaid;
		}
		_standing.Add(surface);
	}

	/// <summary>Where a named part of a declared window on the screen stands, on the canvas; null where there is none.</summary>
	internal Interface.Ui.CUiRect? PartOf(string window, string part)
	{
		foreach (CUiSurface surface in _surfaces)
		{
			if (surface.WindowName.Equals(window, StringComparison.OrdinalIgnoreCase) && surface.PartRect(part) is { } rect)
			{
				return rect;
			}
		}
		return null;
	}

	/// <summary>Another look is in force, every surface seen restyled: for what takes a colour of the theme's and is no surface.</summary>
	public event Action? LookChanged;

	/// <summary>The theme and the density chosen, empty for the default.</summary>
	public string ChosenTheme => _chosen.GetValueOrDefault("theme", "");

	public string ChosenDensity => _chosen.GetValueOrDefault("density", "");

	/// <summary>The one animator, made in the tree the first time a surface wants it.</summary>
	public CUiAnimator Animator(Node inTree)
	{
		if (_animator is null || !GodotObject.IsInstanceValid(_animator))
		{
			_animator = new CUiAnimator { Name = "UiAnimator" };
			inTree.GetTree().Root.CallDeferred(Node.MethodName.AddChild, _animator);
			_escape = new CEscapeKey { Name = "EscapeKey" };
			inTree.GetTree().Root.CallDeferred(Node.MethodName.AddChild, _escape);
			if (_inspected)
			{
				_inspector = new CUiInspector(this) { Name = "UiInspector" };
				inTree.GetTree().Root.CallDeferred(Node.MethodName.AddChild, _inspector);
			}
			// A window resized or the interface's scale moved: the width's conditions and the density taken again (18).
			if (_root is null)
			{
				_root = inTree.GetTree().Root;
				_root.SizeChanged += RootResized;
			}
			if (_inspected && CSession.UserArguments().Contains("--uiwatch"))
			{
				CUiWatch.Start(this, _directories);
			}
		}
		return _animator;
	}

	private void RootResized() => CanvasResized(_root!.GetVisibleRect().Size.X, _root.GetFinalTransform().Scale.X);

	/// <summary>
	/// What it holds of the program let go once its last surface has left the tree: the nodes under the root and the root's
	/// handler, which would keep it and all it read alive after the game it was made for, and restyle it at every resize. A
	/// surface that comes later has them made again.
	/// </summary>
	private void Rest()
	{
		if (_surfaces.Count > 0 || _unseen > 0)
		{
			return;                                         // one was only moved from one place in the tree to another
		}
		foreach (Node? node in new Node?[] { _animator, _escape, _inspector, SwayClock })
		{
			if (node is not null && GodotObject.IsInstanceValid(node))
			{
				node.QueueFree();
			}
		}
		_animator = null;
		_escape = null;
		_inspector = null;
		SwayClock = null;
		if (_root is not null && GodotObject.IsInstanceValid(_root))
		{
			_root.SizeChanged -= RootResized;
		}
		_root = null;
	}

	/// <summary>What tells the windows with a <c>lean</c> or a <c>sway</c> group how the map's camera moves; null before there was one.</summary>
	public CUiSwayClock? SwayClock { get; private set; }

	/// <summary>It, made in the tree the first time a surface wants it.</summary>
	public CUiSwayClock SwayClockIn(Node inTree)
	{
		if (SwayClock is null || !GodotObject.IsInstanceValid(SwayClock))
		{
			SwayClock = new CUiSwayClock { Name = "UiSwayClock" };
			inTree.GetTree().Root.CallDeferred(Node.MethodName.AddChild, SwayClock);
		}
		return SwayClock;
	}

	internal void Made(CUiSurface surface)
	{
		if (surface.Unseen)
		{
			_unseen++;
			return;                                         // no window of the screen's: nothing there is measured from it, or lies under it
		}
		_surfaces.Add(surface);
		KeepWords(surface);
		double width = surface.CanvasWidth();
		double scale = surface.IsInsideTree() ? surface.PixelScale() : _scale;
		if (Math.Abs(width - _canvasWidth) > 0.5 || (scale != _scale && Look.TurnsAt(_scale, scale)))
		{
			_scale = scale;
			// The canvas is known once a window is in the tree: what was made for another width - this window too, its patches
			// taken before it was put up - is taken again.
			_canvasWidth = width;
			Restyle();
		}
	}

	/// <summary>How many surfaces there are that nobody sees (<see cref="CUiUnseenView"/>).</summary>
	private int _unseen;

	internal void Gone(CUiSurface surface)
	{
		if (surface.Unseen)
		{
			_unseen--;
			return;                                         // what it was advanced by stays for the next of them, and goes with the screen's own windows
		}
		_surfaces.Remove(surface);
		KeepStandsBy(surface, inTree: false);
		if (surface.KeptByWords)
		{
			surface.KeptByWords = false;
			_worded.Remove(surface);
		}
		if (_surfaces.Count == 0)
		{
			Callable.From(Rest).CallDeferred();
		}
	}

	private readonly List<CUiSurface> _worded = new();

	/// <summary>The surfaces with words drawn cut or parts with a tooltip, the last to come last: the few the tooltips look through (<see cref="CTooltipUnder"/>).</summary>
	internal IReadOnlyList<CUiSurface> WithWords => _worded;

	/// <summary>A surface laid out, or put back in the tree: kept among those where it has any.</summary>
	internal void KeepWords(CUiSurface surface)
	{
		bool keep = surface.HasWords && surface.IsInsideTree() && !surface.Unseen;
		if (keep == surface.KeptByWords)
		{
			return;
		}
		surface.KeptByWords = keep;
		if (keep)
		{
			_worded.Add(surface);
		}
		else
		{
			_worded.Remove(surface);
		}
	}

	/// <summary>
	/// Another theme or density, live (section 18): the tokens resolved again and every surface restyled in place - its
	/// tree's variants taken again, laid out, painted. Null leaves an axis as it is; empty takes its default.
	/// </summary>
	public void Choose(string? theme, string? density)
	{
		if (theme is not null)
		{
			Set_(_chosen, "theme", theme);
		}
		if (density is not null)
		{
			Set_(_chosen, "density", density);
		}
		Restyle();

		static void Set_(Dictionary<string, string> chosen, string axis, string name)
		{
			if (name.Length == 0)
			{
				chosen.Remove(axis);
			}
			else
			{
				chosen[axis] = name;
			}
		}
	}

	/// <summary>Who plays, by tag: a theme may have another in its place for a nation (section 8.2). Empty in the front end.</summary>
	private string _nation = "";

	/// <summary>The nation played, as a game is entered: the look is taken again only where the theme has one for it, or had one for the last.</summary>
	public void TakeNation(string tag)
	{
		if (tag == _nation)
		{
			return;
		}
		_nation = tag;
		if (CUiLook.Resolve(Set, _chosen, _canvasWidth, _ => { }, tag, scale: _scale).Theme != Look.Theme)
		{
			Restyle();
		}
	}

	/// <summary>
	/// A script's <c>look:</c>: <c>compact</c>, a density; <c>theme=military</c>, a theme; <c>nation=SOV</c>, the look as
	/// that nation has it; several in one, a comma between, for one switch.
	/// </summary>
	public void ChooseByStep(string look)
	{
		string? theme = null, density = null;
		foreach (string part in look.Split(','))
		{
			if (part.StartsWith("theme=", StringComparison.Ordinal))
			{
				theme = part["theme=".Length..];
			}
			else if (part.StartsWith("nation=", StringComparison.Ordinal))
			{
				_nation = part["nation=".Length..];
			}
			else
			{
				density = part;
			}
		}
		Choose(theme, density);
	}

	/// <summary>The canvas changed its shape: a density chosen by width, or a width condition, may now be another.</summary>
	public void CanvasResized(double width, double scale)
	{
		if (Math.Abs(width - _canvasWidth) <= 0.5 && !Look.TurnsAt(_scale, scale))
		{
			_scale = scale;
			return;
		}
		_scale = scale;
		_canvasWidth = width;
		Restyle();
	}

	/// <summary>Whether the player wants nothing to move (section 14.2).</summary>
	private static bool Still => !CInterfaceMotion.Animations;

	/// <summary>The player has said whether anything moves: every surface taken under the look so, where that is another than now.</summary>
	public void TakeMotion()
	{
		if (Look.Still != Still)
		{
			Restyle();
		}
	}

	private void Restyle()
	{
		var clock = System.Diagnostics.Stopwatch.StartNew();
		Look = CUiLook.Resolve(Set, _chosen, _canvasWidth, nation: _nation, still: Still, scale: _scale);
		Materials.TakeLook();
		ForgetLook();
		int seen = 0;
		foreach (CUiSurface surface in _surfaces.ToList())
		{
			seen += surface.IsVisibleInTree() ? 1 : 0;
			surface.Restyle();
		}
		LookChanged?.Invoke();
		GD.Print($"Interface language: theme '{Look.Theme}', density '{Look.Density}' - {_surfaces.Count} surfaces restyled in "
			+ $"{clock.ElapsedMilliseconds} ms, {seen} of them seen.");
	}

	/// <summary>
	/// The files read again - what <c>--uiwatch</c> does as one is saved (section 20.4) - by the live switch's steps. A
	/// window whose new declaration fails keeps what is on screen; one whose set of elements changed keeps its old
	/// declaration and is built from the new one the next time its screen makes it, as is said.
	/// </summary>
	public void Reload()
	{
		var clock = System.Diagnostics.Stopwatch.StartNew();
		CUiSet set = CUiLoader.Load(_directories, _context.Types);
		CUiCanvasScale.Take(set);
		CUiOlderMeans.Check(set, _context.WindowMotions, CDiagnostics.Problem);
		Set = set;
		_notBuilt.Clear();
		_drawnOnce.Clear();
		Materials.Forget();
		Pictures.Forget();
		Look = CUiLook.Resolve(Set, _chosen, _canvasWidth, nation: _nation, still: Still, scale: _scale);
		ForgetLook();
		int kept = 0;
		foreach (CUiSurface surface in _surfaces.ToList())
		{
			if (!surface.TakeDeclaration(set))
			{
				kept++;
			}
		}
		foreach (CUiSurface surface in _surfaces.ToList())
		{
			surface.Restyle();
		}
		LookChanged?.Invoke();
		GD.Print($"Interface language: read again in {clock.ElapsedMilliseconds} ms - {_surfaces.Count} surfaces restyled"
			+ (kept > 0 ? $", {kept} kept as they were" : "") + ".");
	}

	/// <summary>What has been drawn once, by what it was drawn under, for the run: a window drawn again under the same look has all it needs.</summary>
	private readonly Dictionary<CUiUnseenUnder, HashSet<string>> _drawnOnce = new();
	private (CUiLook? Look, Vector2 Canvas, double Scale) _underFor;
	private CUiUnseenUnder? _underNow;

	/// <summary>What a window drawn now is drawn under, on the program's window as it is.</summary>
	internal CUiUnseenUnder UnseenUnder(Window root)
	{
		(CUiLook Look, Vector2 Canvas, double Scale) now = (Look, root.GetVisibleRect().Size, root.GetFinalTransform().Scale.X);
		if (_underNow is null || now != _underFor)
		{
			_underFor = now;
			_underNow = new CUiUnseenUnder(string.Join(" ", Look.Themes), Look.Density, Look.Still, Mathf.RoundToInt(now.Canvas.X), Mathf.RoundToInt(now.Canvas.Y),
				Math.Round(now.Scale, 4));
		}
		return _underNow;
	}

	/// <summary>
	/// Every declared window of the files' top level, and every marker, that has not been drawn once under this look. One a mod declares
	/// <c>prepare = never</c>, a window of the front end's, is left out.
	/// </summary>
	internal List<CUiUnseen> StillUnseen(CUiUnseenUnder under)
	{
		HashSet<string>? drawn = _drawnOnce.GetValueOrDefault(under);
		return Set.Windows.Values.Where(declared => declared.Within.Length == 0 && declared.Props.Text("prepare") != "never" && _context.Types.FindWindow(declared.Window) is not null)
			.Select(declared => new CUiUnseen(declared.Window, IsMarker: false))
			.Concat(Set.Markers.Values.Where(marker => !marker.Failed).Select(marker => new CUiUnseen(marker.Name, IsMarker: true)))
			.Where(what => drawn?.Contains(what.Name) != true).ToList();
	}

	/// <summary>One of them made, and not put up; null where nothing can be made of it, which was reported.</summary>
	internal Node? MakeUnseen(CUiUnseen what) => what.IsMarker ? CUiMarkerSeat.Make(_context, what.Name) : CGuiWindow.Create(_context, what.Name);

	/// <summary>It put up in a place where it is drawn and nobody sees it, and the sounds it may play read.</summary>
	internal static void PutUnseen(CUiUnseen what, Node made, Node place)
	{
		if (made is CUiMarkerSeat seat)
		{
			seat.Seen = true;
			place.AddChild(seat);
			seat.Stand(new Vector2(200f, 200f), 1f);
			return;
		}
		var window = (CGuiWindow)made;
		window.MotionHeld = true;                           // no way in: drawn at once, not from nothing
		place.AddChild(window);
		window.OwnSurface?.LoadSounds();
	}

	/// <summary>It has been drawn, under this look.</summary>
	internal void NoteDrawn(CUiUnseen what, CUiUnseenUnder under)
	{
		if (!_drawnOnce.TryGetValue(under, out HashSet<string>? drawn))
		{
			_drawnOnce[under] = drawn = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		}
		drawn.Add(what.Name);
	}

	/// <summary>
	/// One of every declared window of the files' top level made and shown in a place behind the loading screen, to be drawn
	/// there and freed: a material's shader is compiled, a typeface and a picture read, as a window is first drawn, which
	/// held the frame it first opened in - 25 ms for the leader window. **A few at a time**, each lot answered by how many there have
	/// been, for the caller to draw and free before the next: the three hundred of BlackICE's at once took 155 MB, and left as
	/// much of that as nothing else fitted into. What was drawn already under the look there is - before the main menu came
	/// up (<see cref="CUiUnseenAhead"/>), or as an earlier game of the run was entered - is not drawn again.
	/// </summary>
	public IEnumerable<int> ShowUnseen(Node place)
	{
		int shown = 0;
		BeginFields();
		foreach (string picture in Look.Prepared)
		{
			Pictures.Find(picture);
		}
		CUiUnseenUnder under = UnseenUnder(place.GetTree().Root);
		var lot = new List<CUiUnseen>();
		foreach (CUiUnseen what in StillUnseen(under))
		{
			if (MakeUnseen(what) is { } made)
			{
				PutUnseen(what, made, place);
				shown++;
			}
			lot.Add(what);
			if (lot.Count == UnseenAtATime)
			{
				yield return shown;
				lot.ForEach(drawn => NoteDrawn(drawn, under));
				lot.Clear();
			}
		}
		if (lot.Count > 0)
		{
			yield return shown;
			lot.ForEach(drawn => NoteDrawn(drawn, under));
		}
		Faces.FieldsMade();
	}

	/// <summary>What a view enlarges, the letters of the look's typefaces as distance fields, made before a page of it is first opened.</summary>
	private void BeginFields()
	{
		if (Set.EveryWindow.SelectMany(window => window.Nodes()).Concat(Set.Templates.Values.SelectMany(template => CUiNode.WalkAll(template.Content))).Any(node => node.Kind.Name == "view"))
		{
			Faces.BeginFields(Look.FontFiles());
		}
	}

	/// <summary>How many windows are drawn unseen before they are freed (<see cref="ShowUnseen"/>).</summary>
	private const int UnseenAtATime = 24;

	/// <summary>Something a file asks that is not built yet, said once for the run.</summary>
	public void NotBuilt(string key, string message)
	{
		if (_notBuilt.Add(key))
		{
			CDiagnostics.Warn("interface language: not built: " + message);
		}
	}
}
