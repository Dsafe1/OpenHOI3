using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Map;

namespace OpenHOI3.Screens;

/// <summary>
/// One moment of a Wiki map scene drawn through the map's own surface (<c>docs/mechanics/wiki.md</c>, section 5a): an
/// off-screen view of the surface (<see cref="CMapMirror"/>) aimed at the scene's view at its block's size - the land, its
/// beaches, rivers and borders, the sea and its surf drawn as the game's map draws them at that height - its provinces
/// coloured by the mode as the scene gives them, never the game's. Its framing is fixed: the scene's view filling the
/// block's height, its middle in the block's.
/// </summary>
public sealed class CWikiMapMirror : IWikiMapPicture
{
	/// <summary>
	/// The sea's colour in the lookups, as the political map gives a province nobody owns - 0x99 in every byte, alpha too
	/// (<c>CPoliticalMapColours.Unowned</c>) - whatever the mode: the water's own shader draws the sea.
	/// </summary>
	private const uint SeaColour = 0x99999999;

	private readonly CMapMirror _mirror;
	private readonly CMap _map;
	private readonly CWikiMapView _view;
	private Vector2I _size;
	private (CWikiMapMoment? Moment, EWikiMapMode Mode) _paintedOf;

	public CWikiMapMirror(CMapMirror mirror, CMap map, CWikiMapView view)
	{
		_mirror = mirror;
		_map = map;
		_view = view;
	}

	public Rect2 Visible { get; private set; }

	public ulong LastShown { get; set; }

	public bool Drawn { get; private set; }

	public bool Alive => _mirror.Alive;

	public Texture2D Texture => _mirror.Texture;

	public Node Canvas => _mirror.Viewport;

	public bool Owes(CWikiMapMoment moment, EWikiMapMode mode, Vector2I size) =>
		!Drawn || _size != Clamp(size) || _paintedOf != (moment, mode);

	private static Vector2I Clamp(Vector2I size) => new(Math.Max(1, size.X), Math.Max(1, size.Y));

	/// <summary>
	/// A new size aims the view again - the scene's view filling the block's height, or its width where that is the less, its
	/// middle in the middle; a new moment or mode paints its colours, and a new moment its land borders, which are the same
	/// in every mode. Any of them draws it again on the next frame. Nothing is done before the surface's copy of the
	/// borders' corners is ready.
	/// </summary>
	public void Show(CWikiMapScene scene, CWikiMapMoment moment, EWikiMapMode mode, Vector2I size)
	{
		if (!Owes(moment, mode, size) || !_mirror.Ready)
		{
			return;
		}
		size = Clamp(size);
		// A view stripped once drawn takes its meshes again: aimed as at a new size.
		if (_size != size || _mirror.Stripped)
		{
			_size = size;
			float zoom = MathF.Min((float)size.X / _view.Width, (float)size.Y / _view.Height);
			// The view's middle on the 2D map, whose rows count down from the north.
			var centre = new System.Numerics.Vector2(_view.X + _view.Width / 2f, _map.Height - _view.Y - _view.Height / 2f);
			_mirror.Aim(centre, zoom, size);
			Vector2 shown = new Vector2(size.X, size.Y) / zoom;
			Visible = new Rect2((new Vector2(_view.Width, _view.Height) - shown) / 2, shown);
		}
		if (_paintedOf != (moment, mode))
		{
			CWikiMapColouring colouring = CWikiMapColouring.Of(scene, moment, mode);
			Paint(colouring);
			if (_paintedOf.Moment != moment)
			{
				Border(colouring);
			}
			_paintedOf = (moment, mode);
		}
		_mirror.Render();
		Drawn = true;
	}

	/// <summary>The mode's colours into the view's lookups: each land province its colour in the mode, alpha full, the sea the political map's.</summary>
	private void Paint(CWikiMapColouring colouring)
	{
		int count = _map.ProvinceCount;
		var colours = new uint[count];
		for (int id = 1; id < count; id++)
		{
			(byte r, byte g, byte b) = colouring.Colour(id);
			colours[id] = _map.IsSea(id) ? SeaColour : 0xFF000000u | (uint)r << 16 | (uint)g << 8 | b;
		}
		_mirror.Paint(id => id > 0 && id < count ? colours[id] : SeaColour);
	}

	/// <summary>
	/// The moment's lines into the view's land borders: a country's line where the colouring draws a strong one and a
	/// province's elsewhere; the holders, for the borders' junctions, told apart by shade and holder together, so that a
	/// junction is a country's where the lines into it are.
	/// </summary>
	private void Border(CWikiMapColouring colouring)
	{
		var groups = new Dictionary<(CWikiMapShade, string), int>();
		var everyGroup = new Dictionary<(CWikiMapShade, string), int>();
		int count = _map.ProvinceCount;
		var holders = new int[count];
		var alike = new int[count];
		for (int id = 0; id < count; id++)
		{
			var key = (colouring.Shade(id), colouring.Holder(id));
			if (!everyGroup.TryGetValue(key, out int every))
			{
				everyGroup[key] = every = everyGroup.Count + 1;
			}
			alike[id] = every;
			if (id == 0 || _map.IsSea(id))
			{
				continue;
			}
			if (!groups.TryGetValue(key, out int group))
			{
				groups[key] = group = groups.Count + 1;
			}
			holders[id] = group;
		}
		// The lines hang only on which provinces are alike in shade and holder and on the pairs stressed: a day on which
		// neither changed - most days of a film - keeps the border lookup it has, and the corners are not worked out again.
		if (_bordered is { } last && last.Colouring.LinesAsIn(colouring) && last.Alike.AsSpan().SequenceEqual(alike))
		{
			return;
		}
		_bordered = (colouring, alike);
		_mirror.Border((a, b) => colouring.Line(a, b) != 2, id => id > 0 && id < count ? holders[id] : 0);
	}

	/// <summary>The colouring the land borders were last worked out for, and which provinces were alike in shade and holder in it.</summary>
	private (CWikiMapColouring Colouring, int[] Alike)? _bordered;

	/// <summary>Its meshes and materials let go once its picture stands (<see cref="CMapMirror.Strip"/>); its lookups and picture kept.</summary>
	public void Strip() => _mirror.Strip();

	/// <summary>
	/// Its picture and depth, four bytes a pixel each; its three lookups, 1.5 MB; and while it holds them, its meshes'
	/// materials, some 16 KB each with their instances.
	/// </summary>
	public long Bytes => (long)_size.X * _size.Y * 8 + (2L * CMapMirror.LookupSize * CMapMirror.LookupSize + (long)CMapMirror.BorderLookupSize * CMapMirror.BorderLookupSize) * 4
		+ _mirror.MeshCount * 16L * 1024;

	public void Free() => _mirror.Free();
}
