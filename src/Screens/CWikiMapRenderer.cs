using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Godot;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Wiki.Video;
using OpenHOI3.Map;

namespace OpenHOI3.Screens;

/// <summary>
/// The Wiki window's map renderer (<c>docs/mechanics/wiki.md</c>, section 5a): a moment of a scene, any page's, drawn
/// off-screen at its block's size on the screen in the mode chosen - through the map's own surface where the install has
/// one (<see cref="CWikiMapMirror"/>), else flat over the province ids (<see cref="CWikiMapCanvas"/>) - a picture a moment
/// shown, let go once it has not been shown for a while. Nothing in it is a pocket's or any other page's: a scene's fills
/// and borders go through the colouring, its overlays through <see cref="CWikiMapOverlay"/>. It reads the scene, the map
/// and the surface, never the game, and still draws only while no hours run, keeping the last picture while they do; one
/// picture is drawn anew a frame.
/// </summary>
public sealed partial class CWikiMapRenderer : Node
{
	private const string ShaderPath = "res://src/Screens/WikiMap.gdshader";

	/// <summary>Frames a picture is kept without being shown: ten seconds or so.</summary>
	private const ulong KeptFrames = 600;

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

	/// <summary>Each picture's overlays, drawn into its view with it.</summary>
	private readonly Dictionary<IWikiMapPicture, CWikiMapOverlay> _overlays = new();

	private Shader? _shader;
	private readonly ConditionalWeakTable<CWikiMapScene, CWikiMapRaster> _rasters = new();
	private readonly Dictionary<object, IWikiMapPicture> _pictures = new();

	/// <summary>The frame a picture was last drawn anew on: one a frame, so that three maps shown at once do not stall one frame.</summary>
	private ulong _drewOn = ulong.MaxValue;

	public override void _Ready()
	{
		Name = "WikiMaps";
		_log = OS.GetCmdlineUserArgs().Any(argument => argument.StartsWith("--perf=", System.StringComparison.Ordinal));
	}

	/// <summary>Whether each picture drawn and let go is written to the log, with how long it took: under <c>--perf=</c>.</summary>
	private bool _log;

	/// <summary>
	/// The picture of a moment of a scene in a mode at a size, drawn anew where anything it shows has changed - or, while
	/// the game runs hours or another picture was drawn anew this frame, the last one drawn as it stands; null where none
	/// has been drawn yet. A picture is kept for each moment, or for each <paramref name="key"/> where one is given: a
	/// slider's one picture, which shows the moment chosen, drawn anew at each step - not one a moment of hundreds.
	/// </summary>
	public IWikiMapPicture? Draw(CWikiMapScene scene, CWikiMapMoment moment, EWikiMapMode mode, Vector2I size, bool busy, object? key = null)
	{
		if (Map is not { } map || scene.View.Width <= 0 || scene.View.Height <= 0)
		{
			return null;
		}
		ulong now = Engine.GetProcessFrames();
		if (_pictures.TryGetValue(key ??= moment, out IWikiMapPicture? picture) && !picture.Alive)
		{
			// Its surface given back - a game left - so made anew through the one there is now.
			Free(picture);
			_pictures.Remove(key);
			picture = null;
		}
		if (picture is null)
		{
			if (busy || _drewOn == now)
			{
				_waitedOn = now;
				return null;
			}
			if (Surface() is { } surface)
			{
				picture = new CWikiMapMirror(surface.Mirror(this), map, scene.View);
			}
			else
			{
				_shader ??= GD.Load<Shader>(ShaderPath);
				CWikiMapRaster raster = _rasters.GetValue(scene, s => CWikiMapRaster.Of(map.ProvinceAt, s.View));
				picture = new CWikiMapCanvas(this, _shader, raster);
			}
			_pictures[key] = picture;
		}
		picture.LastShown = now;
		if (!busy && _drewOn != now && picture.Owes(moment, mode, size))
		{
			long started = System.Diagnostics.Stopwatch.GetTimestamp();
			picture.Show(scene, moment, mode, size);
			if (picture.Drawn)
			{
				_drewOn = now;
				// The factions' look of a video, over the land and under the overlays.
				Wash(picture, scene, moment, mode, new Vector2(size.X, size.Y));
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
					GD.Print($"Wiki map: drawn in {System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds:0.0} ms (at {Time.GetTicksMsec()} ms), "
						+ $"view {scene.View.Width}x{scene.View.Height}, picture {size.X}x{size.Y}, {mode}; {_pictures.Count} pictures kept");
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

	public override void _Process(double delta)
	{
		ulong now = Engine.GetProcessFrames();
		foreach ((object key, IWikiMapPicture picture) in _pictures.Where(c => now - c.Value.LastShown > KeptFrames).ToList())
		{
			Free(picture);
			_pictures.Remove(key);
			if (_log)
			{
				GD.Print($"Wiki map: let go (at {Time.GetTicksMsec()} ms); {_pictures.Count} pictures kept");
			}
		}
	}

	public override void _ExitTree()
	{
		foreach (IWikiMapPicture picture in _pictures.Values)
		{
			Free(picture);
		}
		_pictures.Clear();
	}

	/// <summary>The page of the marker under a point of a picture, in its pixels from its top left corner; none where none is.</summary>
	public Interface.Wiki.CWikiAddress? LinkAt(IWikiMapPicture picture, Vector2 point) =>
		_overlays.TryGetValue(picture, out CWikiMapOverlay? overlay) ? overlay.LinkAt(point) : null;

	/// <summary>Lets a picture go, and its overlays with its view.</summary>
	private void Free(IWikiMapPicture picture)
	{
		_overlays.Remove(picture);
		_washes.Remove(picture);
		picture.Free();
	}

	/// <summary>Each picture's wash and lines, where it has been drawn in the factions' mode.</summary>
	private readonly Dictionary<IWikiMapPicture, (CWikiVideoWash Wash, CWikiVideoFronts Lines)> _washes = new();

	private readonly ConditionalWeakTable<CWikiMapScene, CWikiVideoEdges> _edges = new();

	/// <summary>
	/// A picture through the map's surface drawn in the factions' mode is drawn as a video of the war is
	/// (<c>wiki.md</c>, section 5a; <c>video.md</c>, section 4): each side's colour laid nearly solid over the far map's paper,
	/// which would leave it half lost (<see cref="CWikiVideoWash"/>), and the front and the countries' borders drawn over it,
	/// as the far map draws no land borders (<see cref="CWikiVideoFronts"/>). In any other mode, or drawn flat, neither.
	/// </summary>
	private void Wash(IWikiMapPicture picture, CWikiMapScene scene, CWikiMapMoment moment, EWikiMapMode mode, Vector2 size)
	{
		bool washed = mode == EWikiMapMode.Factions && picture is CWikiMapMirror && Map is not null;
		if (!_washes.TryGetValue(picture, out var made))
		{
			if (!washed)
			{
				return;
			}
			CMap map = Map!;
			CWikiMapRaster raster = _rasters.GetValue(scene, s => CWikiMapRaster.Of(map.ProvinceAt, s.View));
			made = (new CWikiVideoWash(raster, map.IsSea), new CWikiVideoFronts(_edges.GetValue(scene, _ => CWikiVideoEdges.Of(raster))));
			picture.Canvas.AddChild(made.Wash);
			picture.Canvas.AddChild(made.Lines);
			_washes[picture] = made;
		}
		made.Wash.Visible = made.Lines.Visible = washed;
		if (washed)
		{
			CWikiMapColouring colouring = CWikiMapColouring.Of(scene, moment, mode);
			made.Wash.Show(colouring, picture.Visible, size);
			made.Lines.Show(colouring, picture.Visible, size);
		}
	}
}
