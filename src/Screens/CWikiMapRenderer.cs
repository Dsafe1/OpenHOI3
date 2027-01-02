using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Wiki.Video;
using OpenHOI3.Map;

namespace OpenHOI3.Screens;

/// <summary>
/// The Wiki window's map renderer (<c>docs/mechanics/wiki.md</c>, section 5a): a moment of a scene, any page's, drawn
/// off-screen at its block's size on the screen in the mode chosen - through the map's own surface where the install has
/// one (<see cref="CWikiMapMirror"/>), else flat over the province ids (<see cref="CWikiMapCanvas"/>) - a picture a moment
/// shown. A picture is kept for as long as the page it is on is shown, in sight or not, and stripped once drawn of what it
/// drew with; let go as its page is left, a page in another tab keeping its pictures within <see cref="KeptBytes"/>. Nothing
/// in it is a pocket's or any other page's: a scene's fills and borders go through the colouring, its overlays through
/// <see cref="CWikiMapOverlay"/>. It reads the scene, the map and the surface, never the game, and still draws only while
/// no hours run, keeping the last picture while they do; one picture is drawn anew a frame.
/// </summary>
public sealed partial class CWikiMapRenderer : Node
{
	private const string ShaderPath = "res://src/Screens/WikiMap.gdshader";

	/// <summary>How long a picture of no page's - a card's - is kept without being shown, in ms of real time.</summary>
	private const ulong LooseMs = 10_000;

	/// <summary>
	/// How long after it was last drawn a picture is stripped of its meshes and materials, in ms of real time: long enough
	/// for the view to have drawn; and a slider's or a switch's, which a reader steps through, long enough for a caption to
	/// be read before the next step - taking a world's meshes again costs a tenth to a fifth of a second.
	/// </summary>
	private const ulong StripAfterMs = 2_000, SteppedStripAfterMs = 20_000;

	/// <summary>
	/// How much the pictures of the pages in other tabs may hold, the most lately shown kept first: 256 MB, a view's raster
	/// and edges counted once with the first of them to show it.
	/// </summary>
	public const long KeptBytes = 256L * 1024 * 1024;

	/// <summary>The map the scenes are of: its provinces, which never change.</summary>
	public CMap? Map { get; set; }

	/// <summary>The map's surface, where the install has one and the game's map view holds it; null draws the scenes flat.</summary>
	public System.Func<CMapSurface?> Surface { get; set; } = () => null;

	/// <summary>The counter the map draws its units with, and the interface its pictures are in: what the overlays' counters are drawn as.</summary>
	public System.Func<(CCounterKind Kind, Gui.CGuiContext Gui)?> Counters { get; set; } = () => null;

	/// <summary>A sprite of the interface's by name, for a counter drawn plainly where the map has none to draw it as.</summary>
	public System.Func<string, Texture2D?> Picture { get; set; } = _ => null;

	/// <summary>The window's scale, which the overlays' counters and words are sized by.</summary>
	public float Em { get; set; } = 1f;

	/// <summary>A picture kept: the page it is on, the view it shows, and when it was last shown and drawn, in ms.</summary>
	private sealed class Kept
	{
		public required IWikiMapPicture Picture { get; init; }
		public required CWikiMapView View { get; init; }
		public object? Owner { get; set; }
		public ulong ShownMs { get; set; }
		public ulong DrawnMs { get; set; }
		public bool Stripped { get; set; }

		/// <summary>Whether it is stepped through - a slider's or a switch's one picture, kept by its scene.</summary>
		public bool Stepped { get; init; }
	}

	/// <summary>Each picture's overlays, drawn into its view with it.</summary>
	private readonly Dictionary<IWikiMapPicture, CWikiMapOverlay> _overlays = new();

	private Shader? _shader;
	private readonly Dictionary<object, Kept> _pictures = new();

	/// <summary>
	/// Each view's province raster and the edges between its provinces, cut once a view - a war's infobox and its fronts
	/// share one - on a thread of their own, from the map alone; let go once no picture shows the view.
	/// </summary>
	private readonly Dictionary<CWikiMapView, Task<CWikiMapRaster>> _rasters = new();
	private readonly Dictionary<CWikiMapView, Task<CWikiVideoEdges>> _edges = new();

	/// <summary>The page the window shows, and those its tabs hold: what the pictures are kept by (<see cref="Keep"/>).</summary>
	private object? _shownPage;
	private readonly HashSet<object> _openPages = new(ReferenceEqualityComparer.Instance);

	/// <summary>The frame a picture was last drawn anew on: one a frame, so that three maps shown at once do not stall one frame.</summary>
	private ulong _drewOn = ulong.MaxValue;

	public override void _Ready()
	{
		Name = "WikiMaps";
		_log = OS.GetCmdlineUserArgs().Any(argument => argument.StartsWith("--perf=", System.StringComparison.Ordinal));
	}

	/// <summary>Whether each picture drawn and let go is written to the log, with how long it took: under <c>--perf=</c>.</summary>
	private bool _log;

	/// <summary>When a picture was last stripped and how long it took, for the log: the frame after it frees its nodes.</summary>
	private ulong _strippedAt;
	private double _stripTook;

	/// <summary>
	/// The pages the window holds, told each frame: the one shown, whose pictures are all kept, in sight or not - none while
	/// the window is shut - and those of its tabs, whose pictures are kept within <see cref="KeptBytes"/>. A picture of any
	/// other page is let go.
	/// </summary>
	public void Keep(object? shown, IEnumerable<object?> open)
	{
		_shownPage = shown;
		_openPages.Clear();
		foreach (object? page in open)
		{
			if (page is not null)
			{
				_openPages.Add(page);
			}
		}
	}

	/// <summary>
	/// The picture of a moment of a scene in a mode at a size, drawn anew where anything it shows has changed - or, while
	/// the game runs hours or another picture was drawn anew this frame, the last one drawn as it stands; null where none
	/// has been drawn yet. A picture is kept for each moment, or for each <paramref name="key"/> where one is given: a
	/// slider's one picture, which shows the moment chosen, drawn anew at each step - not one a moment of hundreds. It is
	/// kept with <paramref name="owner"/>, the page it is on (<see cref="Keep"/>); one of no page is let go when it has not
	/// been shown for a while.
	/// </summary>
	public IWikiMapPicture? Draw(CWikiMapScene scene, CWikiMapMoment moment, EWikiMapMode mode, Vector2I size, bool busy, object? key = null,
		object? owner = null)
	{
		if (Map is not { } map || scene.View.Width <= 0 || scene.View.Height <= 0)
		{
			return null;
		}
		ulong now = Engine.GetProcessFrames();
		ulong ms = Time.GetTicksMsec();
		if (_pictures.TryGetValue(key ??= moment, out Kept? kept) && !kept.Picture.Alive)
		{
			// Its surface given back - a game left - so made anew through the one there is now.
			Free(kept.Picture);
			_pictures.Remove(key);
			kept = null;
		}
		if (kept is null)
		{
			if (busy || _drewOn == now)
			{
				_waitedOn = now;
				return null;
			}
			IWikiMapPicture made;
			if (Surface() is { } surface)
			{
				made = new CWikiMapMirror(surface.Mirror(this), map, scene.View);
			}
			else if (Raster(scene.View) is { IsCompleted: true } raster)
			{
				if (!raster.IsCompletedSuccessfully)
				{
					return null;
				}
				_shader ??= GD.Load<Shader>(ShaderPath);
				made = new CWikiMapCanvas(this, _shader, raster.Result);
			}
			else
			{
				// Its raster still being cut beside the frames.
				_waitedOn = now;
				return null;
			}
			_pictures[key] = kept = new Kept { Picture = made, View = scene.View, Stepped = key is CWikiMapScene };
		}
		IWikiMapPicture picture = kept.Picture;
		kept.Owner = owner ?? kept.Owner;
		kept.ShownMs = ms;
		picture.LastShown = now;
		if (!busy && _drewOn != now && picture.Owes(moment, mode, size))
		{
			// The factions' wash waits for the view's raster and edges, cut beside the frames.
			bool washed = Washed(picture, mode);
			if (washed && !(Raster(scene.View).IsCompleted && Edges(scene.View).IsCompleted))
			{
				_waitedOn = now;
			}
			else
			{
				long started = Stopwatch.GetTimestamp();
				picture.Show(scene, moment, mode, size);
				if (picture.Drawn)
				{
					_drewOn = now;
					kept.DrawnMs = ms;
					kept.Stripped = false;
					// The factions' look of a video, over the land and under the overlays.
					Wash(kept, scene, moment, mode, size);
					// Its overlays, into its view, drawn with it.
					if (!_overlays.TryGetValue(picture, out CWikiMapOverlay? overlay))
					{
						overlay = new CWikiMapOverlay { Counters = Counters, Picture = Picture };
						picture.Canvas.AddChild(overlay);
						_overlays[picture] = overlay;
					}
					picture.Canvas.MoveChild(overlay, -1);
					overlay.Show(scene, moment, picture.Visible, new Vector2(size.X, size.Y), Em);
					if (_log)
					{
						GD.Print($"Wiki map: drawn in {Stopwatch.GetElapsedTime(started).TotalMilliseconds:0.0} ms (at {Time.GetTicksMsec()} ms), "
							+ $"view {scene.View.Width}x{scene.View.Height}, picture {size.X}x{size.Y}, {mode}; {_pictures.Count} pictures kept");
					}
				}
			}
		}
		if (_drewOn == now || !picture.Drawn || picture.Owes(moment, mode, size))
		{
			_waitedOn = now;
		}
		return picture.Drawn ? picture : null;
	}

	/// <summary>The frame a picture shown was last still to be drawn, or drawn anew.</summary>
	private ulong _waitedOn = ulong.MaxValue;

	/// <summary>
	/// Whether a picture shown in the last frames was still to be drawn, or was drawn anew and not yet on the screen: a
	/// picture of the window waits (<c>--screenshot=</c>).
	/// </summary>
	public bool Waits => _waitedOn != ulong.MaxValue && Engine.GetProcessFrames() - _waitedOn <= 2;

	/// <summary>
	/// Each frame: a picture drawn a while ago stripped of what it drew with, its picture kept; a picture let go whose page
	/// is no longer the window's or any tab's, or past the bytes the other tabs' may hold, or of no page and unseen for a
	/// while; and a view's raster let go once no picture shows it.
	/// </summary>
	public override void _Process(double delta)
	{
		ulong ms = Time.GetTicksMsec();
		if (_strippedAt > 0 && _log)
		{
			GD.Print($"Wiki map: stripped in {_stripTook:0.0} ms, the frame after it {ms - _strippedAt} ms");
			_strippedAt = 0;
		}
		if (_pictures.Count == 0 && _rasters.Count == 0)
		{
			return;                                         // nothing kept, as in a game whose Wiki shows no map
		}
		foreach (Kept kept in _pictures.Values)
		{
			if (!kept.Stripped && kept.Picture.Drawn && ms - kept.DrawnMs > (kept.Stepped ? SteppedStripAfterMs : StripAfterMs))
			{
				long started = Stopwatch.GetTimestamp();
				kept.Picture.Strip();
				if (_washes.TryGetValue(kept.Picture, out var made))
				{
					made.Wash.Release();
				}
				kept.Stripped = true;
				_stripTook = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
				_strippedAt = ms;
			}
		}
		var others = new List<(object Key, Kept Kept)>();
		var gone = new List<object>();
		foreach ((object key, Kept kept) in _pictures)
		{
			if (kept.Owner is null)
			{
				if (ms - kept.ShownMs > LooseMs)
				{
					gone.Add(key);
				}
			}
			else if (ReferenceEquals(kept.Owner, _shownPage))
			{
				continue;
			}
			else if (_openPages.Contains(kept.Owner))
			{
				others.Add((key, kept));
			}
			else
			{
				gone.Add(key);
			}
		}
		// The other tabs' pictures within the bound, each view's raster and edges counted with the first of them to show it -
		// once, however many share it - and not at all where the page shown or a loose picture keeps the view anyway.
		var counted = _pictures.Values.Where(kept => kept.Owner is null || ReferenceEquals(kept.Owner, _shownPage)).Select(kept => kept.View).ToHashSet();
		long held = 0;
		foreach ((object key, Kept kept) in others.OrderByDescending(other => other.Kept.ShownMs))
		{
			held += kept.Picture.Bytes + (counted.Add(kept.View) ? ViewBytes(kept.View) : 0);
			if (held > KeptBytes)
			{
				gone.Add(key);
			}
		}
		var goneViews = gone.Select(key => _pictures[key].View).ToHashSet();
		foreach (object key in gone)
		{
			Free(_pictures[key].Picture);
			_pictures.Remove(key);
			if (_log)
			{
				GD.Print($"Wiki map: let go (at {ms} ms); {_pictures.Count} pictures kept");
			}
		}
		// A view's raster and edges let go once no picture shows it: at once as its last picture goes, and a while after it
		// was last asked for where no picture of it was ever made.
		var shows = _pictures.Values.Select(kept => kept.View).ToHashSet();
		foreach (CWikiMapView view in _rasters.Keys.Where(view => !shows.Contains(view)
			&& (goneViews.Contains(view) || !_rasterAsked.TryGetValue(view, out ulong asked) || ms - asked > LooseMs)).ToList())
		{
			_rasters.Remove(view);
			_edges.Remove(view);
			_rasterAsked.Remove(view);
		}
	}

	/// <summary>When each view's raster was last asked for, in ms: one asked for and never drawn is let go a while after.</summary>
	private readonly Dictionary<CWikiMapView, ulong> _rasterAsked = new();

	/// <summary>What a view's raster and edges hold, those of them cut: counted once a view against <see cref="KeptBytes"/>.</summary>
	private long ViewBytes(CWikiMapView view) =>
		(_rasters.TryGetValue(view, out Task<CWikiMapRaster>? raster) && raster.IsCompletedSuccessfully ? raster.Result.Bytes : 0)
		+ (_edges.TryGetValue(view, out Task<CWikiVideoEdges>? edges) && edges.IsCompletedSuccessfully ? edges.Result.Bytes : 0);

	public override void _ExitTree()
	{
		foreach (Kept kept in _pictures.Values)
		{
			Free(kept.Picture);
		}
		_pictures.Clear();
		_rasters.Clear();
		_edges.Clear();
		_rasterAsked.Clear();
	}

	/// <summary>The page of the marker under a point of a picture, in its pixels from its top left corner; none where none is.</summary>
	public CWikiAddress? LinkAt(IWikiMapPicture picture, Vector2 point) =>
		_overlays.TryGetValue(picture, out CWikiMapOverlay? overlay) ? overlay.LinkAt(point) : null;

	/// <summary>Lets a picture go, and its overlays with its view.</summary>
	private void Free(IWikiMapPicture picture)
	{
		_overlays.Remove(picture);
		_washes.Remove(picture);
		picture.Free();
	}

	/// <summary>
	/// A view's province raster, cut on a thread of its own the first time it is asked for - the map's provinces never
	/// change, and nothing of the game is read - and shared by every picture of the view.
	/// </summary>
	private Task<CWikiMapRaster> Raster(CWikiMapView view)
	{
		_rasterAsked[view] = Time.GetTicksMsec();
		if (!_rasters.TryGetValue(view, out Task<CWikiMapRaster>? raster))
		{
			CMap map = Map!;
			bool log = _log;
			raster = Task.Run(() =>
			{
				long started = Stopwatch.GetTimestamp();
				CWikiMapRaster cut = CWikiMapRaster.Of(map.ProvinceAt, view);
				if (log)
				{
					GD.Print($"Wiki map: raster of {view.Width}x{view.Height} cut beside the frames in {Stopwatch.GetElapsedTime(started).TotalMilliseconds:0} ms");
				}
				return cut;
			});
			_rasters[view] = raster;
		}
		return raster;
	}

	/// <summary>The edges between a view's provinces, worked out from its raster on a thread of their own.</summary>
	private Task<CWikiVideoEdges> Edges(CWikiMapView view)
	{
		if (!_edges.TryGetValue(view, out Task<CWikiVideoEdges>? edges))
		{
			edges = Raster(view).ContinueWith(raster => CWikiVideoEdges.Of(raster.Result), TaskScheduler.Default);
			_edges[view] = edges;
		}
		return edges;
	}

	/// <summary>Each picture's wash and lines, where it has been drawn in the factions' mode.</summary>
	private readonly Dictionary<IWikiMapPicture, (CWikiMapWash Wash, CWikiVideoFronts Lines)> _washes = new();

	/// <summary>Whether a picture in a mode is given the factions' wash: one through the map's surface, in the factions' mode.</summary>
	private bool Washed(IWikiMapPicture picture, EWikiMapMode mode) => mode == EWikiMapMode.Factions && picture is CWikiMapMirror && Map is not null;

	/// <summary>
	/// A picture through the map's surface drawn in the factions' mode is drawn as a video of the war is
	/// (<c>wiki.md</c>, section 5a; <c>video.md</c>, section 4): each side's colour laid nearly solid over the far map's paper,
	/// which would leave it half lost (<see cref="CWikiMapWash"/>, at the picture's size), and the front and the countries'
	/// borders drawn over it, as the far map draws no land borders (<see cref="CWikiVideoFronts"/>). In any other mode, or
	/// drawn flat, neither.
	/// </summary>
	private void Wash(Kept kept, CWikiMapScene scene, CWikiMapMoment moment, EWikiMapMode mode, Vector2I size)
	{
		IWikiMapPicture picture = kept.Picture;
		bool washed = Washed(picture, mode);
		if (!_washes.TryGetValue(picture, out var made))
		{
			if (!washed || !Raster(kept.View).IsCompletedSuccessfully || !Edges(kept.View).IsCompletedSuccessfully)
			{
				return;
			}
			made = (new CWikiMapWash(Raster(kept.View).Result, Map!.IsSea), new CWikiVideoFronts(Edges(kept.View).Result));
			picture.Canvas.AddChild(made.Wash);
			picture.Canvas.AddChild(made.Lines);
			_washes[picture] = made;
		}
		made.Wash.Visible = made.Lines.Visible = washed;
		if (washed)
		{
			CWikiMapColouring colouring = CWikiMapColouring.Of(scene, moment, mode);
			made.Wash.Show(colouring, picture.Visible, size);
			made.Lines.Show(colouring, picture.Visible, new Vector2(size.X, size.Y));
		}
	}
}
