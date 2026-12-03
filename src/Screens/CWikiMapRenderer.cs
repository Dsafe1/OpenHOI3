using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Godot;
using OpenHOI3.Interface.Wiki.Maps;

namespace OpenHOI3.Screens;

/// <summary>
/// The Wiki window's map renderer (<c>docs/mechanics/wiki.md</c>, section 5a): a moment of a scene, any page's, drawn by
/// the GPU at its block's size on the screen in the mode chosen (<see cref="CWikiMapCanvas"/>), a canvas a moment shown,
/// let go once it has not been shown for a while. Nothing in it is a pocket's or any other page's: a scene's fills and
/// borders go through the colouring, its overlays through <see cref="CWikiMapOverlay"/>. It reads the scene and the map,
/// never the game, and still draws only while no hours run, keeping the last picture while they do.
/// </summary>
public sealed partial class CWikiMapRenderer : Node
{
	private const string ShaderPath = "res://src/Screens/WikiMap.gdshader";

	/// <summary>Frames a canvas is kept without being shown: ten seconds or so.</summary>
	private const ulong KeptFrames = 600;

	/// <summary>The province at a map pixel, y counting north: the map's, which never changes.</summary>
	public System.Func<int, int, int> ProvinceAt { get; set; } = (_, _) => 0;
	private Shader? _shader;
	private readonly ConditionalWeakTable<CWikiMapScene, CWikiMapRaster> _rasters = new();
	private readonly Dictionary<CWikiMapMoment, CWikiMapCanvas> _canvases = new();

	public override void _Ready() => Name = "WikiMaps";

	/// <summary>
	/// The picture of a moment of a scene in a mode at a size, drawn anew where anything it shows has changed - or, while
	/// the game runs hours, the last one drawn as it stands; null where none has been drawn yet.
	/// </summary>
	public CWikiMapCanvas? Draw(CWikiMapScene scene, CWikiMapMoment moment, EWikiMapMode mode, Vector2I size, bool busy)
	{
		if (!_canvases.TryGetValue(moment, out CWikiMapCanvas? canvas))
		{
			if (busy || scene.View.Width <= 0 || scene.View.Height <= 0)
			{
				return null;
			}
			_shader ??= GD.Load<Shader>(ShaderPath);
			CWikiMapRaster raster = _rasters.GetValue(scene, s => CWikiMapRaster.Of(ProvinceAt, s.View));
			canvas = new CWikiMapCanvas(this, _shader, raster);
			_canvases[moment] = canvas;
		}
		canvas.LastShown = Engine.GetProcessFrames();
		if (!busy)
		{
			canvas.Show(scene, moment, mode, size);
			canvas.Render();
		}
		return canvas.Drawn ? canvas : null;
	}

	/// <summary>Zooms every map drawn about its centre, as Ctrl and the wheel would: the developer's <c>--wikitry=mapzoom:3</c>.</summary>
	public void ZoomAll(float factor)
	{
		foreach (CWikiMapCanvas canvas in _canvases.Values)
		{
			canvas.ZoomAt(new Vector2(0.5f, 0.5f), factor);
		}
	}

	public override void _Process(double delta)
	{
		ulong now = Engine.GetProcessFrames();
		foreach ((CWikiMapMoment moment, CWikiMapCanvas canvas) in _canvases.Where(c => now - c.Value.LastShown > KeptFrames).ToList())
		{
			canvas.Free();
			_canvases.Remove(moment);
		}
	}
}
