using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Content.Gui;
using OpenHOI3.Content.Map;
using OpenHOI3.Gfx;
using OpenHOI3.Interface.Map;
using OpenHOI3.Sim;

namespace OpenHOI3.Map;

/// <summary>
/// The near map's province names (<c>docs/mechanics/mapdraw.md</c>, section 4; <c>reversing/findings/FINDINGS-farmap.md</c>,
/// B.7): below camera height 100, in every mode, each province's name in the font called <c>tahoma_60</c>, laid out by
/// <see cref="CProvinceNameLayout"/> on its text position. A name is shown only while it holds one of the 1000 slots: each
/// tile in view, in the tiles' order, gives its provinces' names a free slot, and they fade in over 1.5 seconds; a tile that
/// leaves the view frees its names' slots, so they fade in again when it comes back [exe]. Every province has a name, land
/// and sea, one positions.txt gives no text position at the centre of its bounding box.
/// </summary>
public partial class CProvinceNames : Node2D
{
	public const string FontName = "tahoma_60";

	/// <summary>Names are drawn and their fade runs only under this height [exe].</summary>
	private const float NameHeight = 100f;

	/// <summary>The view's tiles are kept up to date under this height, the original's highest less 30 [exe].</summary>
	private const float TileHeight = 970f;

	private const int Slots = 1000;

	/// <summary>Alpha a second, so 1.5 seconds to full [exe].</summary>
	private const double FadeRate = 170.0;

	private CMap _map = null!;
	private CGameState _state = null!;
	private CGuiFonts _fonts = null!;
	private int _columns;

	/// <summary>Each tile's provinces, by id.</summary>
	private List<int>[] _tileProvinces = Array.Empty<List<int>>();

	/// <summary>The provinces holding a slot: when they took it and their letters, laid out as they took it.</summary>
	private readonly Dictionary<int, (double Start, List<CMapNameLetter> Letters)> _held = new();

	private HashSet<int> _visible = new();
	private bool _shown;

	/// <summary>
	/// The seconds the names take to fade in or out as a whole as the camera crosses <see cref="NameHeight"/> - the mod's
	/// map look's <c>layer_fade</c>; nought, the original's, shows and hides them at once. *Ours*.
	/// </summary>
	public float FadeSeconds { get; set; }

	/// <summary>The one colour the names are written in, the mod's map look's <c>province_name_colour</c>; null for the font's own. *Ours*.</summary>
	public Color? Ink
	{
		get => _ink;
		set
		{
			if (_ink != value)
			{
				_ink = value;
				QueueRedraw();
			}
		}
	}

	private Color? _ink;

	/// <summary>How much of the layer shows: one under the height, nought above, eased between over <see cref="FadeSeconds"/>.</summary>
	private float _layerAlpha;
	private double _clock;
	private (CGuiFont Font, CFontDescriptor Descriptor, Color Ink)? _font;
	private bool _fontLooked;

	/// <summary>The colour of the names on the land the map look's lamp is wholly on - a mod's <c>province_name_colour_lit</c>; null for the font's own everywhere. *Ours*.</summary>
	public Color? LitInk
	{
		set
		{
			if (_litInk != value)
			{
				_litInk = value;
				QueueRedraw();
			}
		}
	}

	private Color? _litInk;

	/// <summary>The colour of the sea provinces' names, the mod's map look's <c>province_name_colour_sea</c>; null for <see cref="Ink"/> there too. *Ours*.</summary>
	public Color? SeaInk
	{
		set
		{
			if (_seaInk != value)
			{
				_seaInk = value;
				QueueRedraw();
			}
		}
	}

	private Color? _seaInk;

	/// <summary>The thin edge round those names, the look's <c>province_name_edge_sea</c>; null for none. *Ours*.</summary>
	public Color? SeaEdge
	{
		set
		{
			if (_seaEdge != value)
			{
				_seaEdge = value;
				QueueRedraw();
			}
		}
	}

	private Color? _seaEdge;

	/// <summary>How thick that edge is, a share of the letters' size.</summary>
	private const float EdgeShare = 0.16f;

	/// <summary>Whether each province lies wholly in the lamp's light, as the map's colours were last made.</summary>
	private bool[] _lit = Array.Empty<bool>();

	/// <summary>The least light, of 255, that is the whole of it: an ally's land has less.</summary>
	private const byte WhollyLit = 250;

	/// <summary>The light of each province as the map's colours were made with; null where all is lit alike.</summary>
	public void TakeLight(byte[]? light)
	{
		if (_litInk is null || light is null)
		{
			return;
		}
		if (_lit.Length != light.Length)
		{
			_lit = new bool[light.Length];
		}
		bool changed = false;
		for (int province = 0; province < light.Length; province++)
		{
			bool lit = light[province] >= WhollyLit;
			changed |= lit != _lit[province];
			_lit[province] = lit;
		}
		if (changed)
		{
			QueueRedraw();
		}
	}

	/// <summary>Has to be called before the node enters the tree.</summary>
	public void Setup(CMap map, CGameState state, CGuiFonts fonts)
	{
		_map = map;
		_state = state;
		_fonts = fonts;
		_columns = map.Width / CQuadTile.Size + 1;
		int rows = map.Height / CQuadTile.Size + 1;
		_tileProvinces = Enumerable.Range(0, _columns * rows).Select(_ => new List<int>()).ToArray();
		// A province's tile by the middle of its bounding box, as the map's meshes are given out (FINDINGS-mapdraw.md, A.1).
		for (int id = 1; id < map.ProvinceCount; id++)
		{
			CProvinceShape shape = map.Shapes[id];
			if (shape.IsEmpty)
			{
				continue;
			}
			int tile = shape.CentreX / CQuadTile.Size + _columns * (shape.CentreY / CQuadTile.Size);
			if (tile >= 0 && tile < _tileProvinces.Length)
			{
				_tileProvinces[tile].Add(id);
			}
		}
		// Their font is made now, with the map: some 200 ms of it was the first frame a zoom came low enough for them.
		Font();
	}

	/// <summary>
	/// The view as the 2D camera has it: the tiles in view kept under height 970, their names given slots, faded and drawn
	/// under 100.
	/// </summary>
	public void SetView(Vector2 centre, float zoom, Vector2 screen, double delta)
	{
		_clock += delta;
		float height = screen.Y / zoom / (2f * Mathf.Tan(CMapSurfaceCamera.FieldOfView / 2f));
		int heldBefore = _heldChanges;
		if (height < TileHeight)
		{
			HashSet<int> visible = VisibleTiles(centre, zoom, screen);
			// A tile gone from view gives its names' slots back.
			foreach (int tile in _visible)
			{
				if (!visible.Contains(tile))
				{
					foreach (int province in _tileProvinces[tile])
					{
						if (_held.Remove(province))
						{
							_heldChanges++;
						}
					}
				}
			}
			_spareTiles = _visible;
			_visible = visible;
		}
		bool wanted = height < NameHeight;
		if (wanted)
		{
			TakeSlots();
		}
		float target = wanted ? 1f : 0f;
		_layerAlpha = FadeSeconds <= 0f ? target : Mathf.MoveToward(_layerAlpha, target, (float)delta / FadeSeconds);
		if (Modulate.A != _layerAlpha && _layerAlpha > 0f)
		{
			Modulate = new Color(1, 1, 1, _layerAlpha);
		}
		// Drawn while any of the layer shows: fading out, the names stay as they were.
		bool shown = _layerAlpha > 0f;
		// Drawn again where anything drawn would differ: the names shown or their slots, a name still fading in, the view
		// moved - which copy of the map a name is drawn on goes by it. Every frame, a long game's frame drew a thousand names
		// letter by letter the same as the last (docs/performance.md, section 14).
		Vector2 camera = GetViewport().GetCamera2D()?.GetScreenCenterPosition() ?? Vector2.Zero;
		if (shown != _shown || shown && (_heldChanges != heldBefore || _fading || camera != _drawnFrom))
		{
			_shown = shown;
			QueueRedraw();
		}
	}

	/// <summary>How often a name has taken or given back a slot: a change of what is drawn.</summary>
	private int _heldChanges;

	/// <summary>Whether the last drawing had a name not yet faded in fully, so that the next differs.</summary>
	private bool _fading;

	/// <summary>Where the camera stood as the names were last drawn.</summary>
	private Vector2 _drawnFrom = new(float.NaN, float.NaN);

	/// <summary>The set of tiles the view had before the last, filled again for the next (<see cref="VisibleTiles"/>).</summary>
	private HashSet<int> _spareTiles = new();

	/// <summary>The columns of tiles under the view, made again each frame.</summary>
	private readonly HashSet<int> _columnsSeen = new();

	/// <summary>Each tile in view, in the tiles' order, its names taking free slots until none is left [exe].</summary>
	private void TakeSlots()
	{
		if (Font() is not { } font)
		{
			return;
		}
		foreach (int tile in _visible.OrderBy(t => t))
		{
			foreach (int province in _tileProvinces[tile])
			{
				if (_held.ContainsKey(province))
				{
					continue;
				}
				if (_held.Count >= Slots)
				{
					return;
				}
				// The name as it is drawn, before its letters are taken one by one (CGuiFonts.Shown).
				string name = _fonts.Shown(province < _state.Provinces.Count ? _state.Provinces[province].Name : "");
				_held[province] = (_clock, CProvinceNameLayout.Lay(name, font.Descriptor, _map.ProvinceLabels[province]));
				_heldChanges++;
			}
		}
	}

	/// <summary>
	/// The tiles under the view, the map wrapping east and west, x a column and y counted from the south: the column of
	/// every pixel across the view, found a tile's width at a time, into the set the view before the last had.
	/// </summary>
	private HashSet<int> VisibleTiles(Vector2 centre, float zoom, Vector2 screen)
	{
		float halfWidth = screen.X / zoom / 2f, halfHeight = screen.Y / zoom / 2f;
		float worldX = centre.X - 0.5f, worldZ = _map.Height - 0.5f - centre.Y;
		int rows = _tileProvinces.Length / _columns;
		int rowFrom = Math.Max(0, (int)MathF.Floor((worldZ - halfHeight) / CQuadTile.Size));
		int rowTo = Math.Min(rows - 1, (int)MathF.Floor((worldZ + halfHeight) / CQuadTile.Size));
		HashSet<int> columns = _columnsSeen;
		columns.Clear();
		int width = _map.Width;
		int last = (int)MathF.Ceiling(worldX + halfWidth);
		for (int x = (int)MathF.Floor(worldX - halfWidth); x <= last && columns.Count < _columns;)
		{
			int across = ((x % width) + width) % width;
			columns.Add(across / CQuadTile.Size);
			// The next pixel in another column: the next tile's edge, or the map's own where it wraps.
			x += Math.Min(CQuadTile.Size - across % CQuadTile.Size, width - across);
		}
		HashSet<int> tiles = _spareTiles;
		tiles.Clear();
		for (int row = rowFrom; row <= rowTo; row++)
		{
			foreach (int column in columns)
			{
				tiles.Add(column + _columns * row);
			}
		}
		return tiles;
	}

	private (CGuiFont Font, CFontDescriptor Descriptor, Color Ink)? Font()
	{
		if (!_fontLooked)
		{
			_fontLooked = true;
			if (_fonts.Find(FontName) is { Font: not null } font && _fonts.Descriptor(font.FontName) is { } descriptor)
			{
				// The atlas's own ink, as the country names take it: the font's colour key is not read (B.7.3).
				_font = (font, descriptor, _fonts.Find(font.FontName)?.Color ?? Colors.Black);
			}
			// A font named with no descriptor - a translation's that the install lacks: the base game's own file of
			// these names stands in, as for the country names. Ours.
			else if (_fonts.Find(FallbackFont) is { Font: not null } fallback && _fonts.Descriptor(fallback.FontName) is { } standIn)
			{
				_font = (fallback, standIn, fallback.Color);
			}
		}
		return _font;
	}

	/// <summary>The font file the names are written in where their own font has no descriptor: the base game's.</summary>
	private const string FallbackFont = "kart_font";

	private static readonly int DrawSection = Debug.CFrameSections.Register("province names drawn");

	public override void _Draw()
	{
		var started = Debug.CFrameSections.Start();
		DrawLayer();
		Debug.CFrameSections.Stop(DrawSection, started);
	}

	private void DrawLayer()
	{
		Vector2 view = GetViewport().GetCamera2D()?.GetScreenCenterPosition() ?? Vector2.Zero;
		_drawnFrom = view;
		_fading = false;
		if (!_shown || Font() is not { } font)
		{
			return;
		}
		foreach ((int province, (double start, List<CMapNameLetter> letters)) in _held)
		{
			// Alpha nought is not drawn: a name first shows the frame after it took its slot [exe].
			int alpha = (int)Math.Min(255, Math.Truncate((_clock - start) * FadeRate));
			_fading |= alpha < 255;
			if (alpha <= 0 || letters.Count == 0)
			{
				continue;
			}
			// The copy of the map nearest the view, by the name's first letter.
			float copy = MathF.Round((view.X - (letters[0].X + 0.5f)) / _map.Width) * _map.Width;
			bool sea = _map.IsSea(province);
			Color own = sea && _seaInk is { } afloat ? afloat : _litInk is { } bright && province < _lit.Length && _lit[province] ? bright : _ink ?? font.Ink;
			Color ink = own with { A = font.Ink.A * alpha / 255f };
			// The whole name's edge first: a letter's never lies over the letter before it.
			if (sea && _seaEdge is { } rim)
			{
				foreach (CMapNameLetter letter in letters)
				{
					DrawLetter(letter, font.Font, font.Descriptor, rim with { A = ink.A }, copy, EdgeShare);
				}
			}
			foreach (CMapNameLetter letter in letters)
			{
				DrawLetter(letter, font.Font, font.Descriptor, ink, copy);
			}
		}
		DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
	}

	/// <summary>
	/// A letter drawn so that its glyph's box stands where the layout put it, as the country names' are; with an
	/// <paramref name="edge"/>, a share of the letters' size, its outline alone.
	/// </summary>
	private void DrawLetter(CMapNameLetter letter, CGuiFont font, CFontDescriptor descriptor, Color ink, float copy, float edge = 0f)
	{
		CFontGlyph glyph = descriptor.Glyph(letter.Character) ?? default;
		float k = letter.Scale;
		float upX = -letter.AlongZ, upZ = letter.AlongX;
		float along = -(glyph.XOffset + glyph.Width / 2f) * k;
		float up = (glyph.YOffset + glyph.Height / 2f - descriptor.Base) * k;
		float x = letter.X + letter.AlongX * along + upX * up;
		float z = letter.Z + letter.AlongZ * along + upZ * up;
		var origin = new Vector2(x + 0.5f + copy, _map.Height - 0.5f - z);
		float angle = Mathf.Atan2(-letter.AlongZ, letter.AlongX);
		// A Chinese character has no glyph in the font: it is drawn in the Chinese typeface, as large as its square.
		if (descriptor.IsStandIn(letter.Character) && _fonts.WideFont(bold: false) is { } wide)
		{
			DrawSetTransform(origin, angle, new Vector2(k, k));
			DrawGlyph(wide, letter.Character.ToString(), descriptor.WideSide, ink, edge);
			return;
		}
		DrawSetTransform(origin, angle, new Vector2(k * font.Narrowing, k));
		string shown = Interface.Text.CWindows1252.ToDisplay(letter.Character.ToString());
		DrawGlyph(font.Font!, shown, font.Size, ink, edge);
	}

	private void DrawGlyph(Font font, string shown, int size, Color ink, float edge)
	{
		if (edge > 0f)
		{
			DrawStringOutline(font, Vector2.Zero, shown, HorizontalAlignment.Left, -1f, size, Math.Max(1, Mathf.RoundToInt(size * edge)), ink);
			return;
		}
		DrawString(font, Vector2.Zero, shown, HorizontalAlignment.Left, -1f, size, ink);
	}
}
