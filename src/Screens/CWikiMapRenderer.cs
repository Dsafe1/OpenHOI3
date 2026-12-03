using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Godot;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Wiki.Maps;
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

	private Shader? _shader;
	private readonly ConditionalWeakTable<CWikiMapScene, CWikiMapRaster> _rasters = new();
	private readonly Dictionary<CWikiMapMoment, IWikiMapPicture> _pictures = new();

	/// <summary>The frame a picture was last drawn anew on: one a frame, so that three maps shown at once do not stall one frame.</summary>
	private ulong _drewOn = ulong.MaxValue;

	public override void _Ready() => Name = "WikiMaps";

	/// <summary>
	/// The picture of a moment of a scene in a mode at a size, drawn anew where anything it shows has changed - or, while
	/// the game runs hours or another picture was drawn anew this frame, the last one drawn as it stands; null where none
	/// has been drawn yet.
	/// </summary>
	public IWikiMapPicture? Draw(CWikiMapScene scene, CWikiMapMoment moment, EWikiMapMode mode, Vector2I size, bool busy)
	{
		if (Map is not { } map || scene.View.Width <= 0 || scene.View.Height <= 0)
		{
			return null;
		}
		ulong now = Engine.GetProcessFrames();
		if (_pictures.TryGetValue(moment, out IWikiMapPicture? picture) && !picture.Alive)
		{
			// Its surface given back - a game left - so made anew through the one there is now.
			picture.Free();
			_pictures.Remove(moment);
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
			_pictures[moment] = picture;
		}
		picture.LastShown = now;
		if (!busy && _drewOn != now && picture.Owes(moment, mode, size))
		{
			picture.Show(scene, moment, mode, size);
			if (picture.Drawn)
			{
				_drewOn = now;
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
		foreach ((CWikiMapMoment moment, IWikiMapPicture picture) in _pictures.Where(c => now - c.Value.LastShown > KeptFrames).ToList())
		{
			picture.Free();
			_pictures.Remove(moment);
		}
	}

	public override void _ExitTree()
	{
		foreach (IWikiMapPicture picture in _pictures.Values)
		{
			picture.Free();
		}
		_pictures.Clear();
	}
}
