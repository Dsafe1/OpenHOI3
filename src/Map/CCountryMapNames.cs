using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using OpenHOI3.Content.Gui;
using OpenHOI3.Content.Map;
using OpenHOI3.Gfx;
using OpenHOI3.Interface.Map;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Diplomacy;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Map;

/// <summary>
/// The far view's country names (<c>docs/mechanics/mapnames.md</c>): one for every country owning land but the rebels, laid
/// over the land it controls joined to its capital by <see cref="CCountryMapNameLayout"/>, in the font of its faction's
/// icon - its letters drawn from the typeface the font stands for, at the place and the size its glyphs have in the
/// original. A name is laid out again only where its land, capital, faction or text has changed: beside the frames, before it
/// is to be seen (<see cref="Step"/>), or as it is drawn where it was not done by then.
/// </summary>
public partial class CCountryMapNames : Node2D
{
	/// <summary>Its redraws, put off while the game's hours run beside the frame (<see cref="CHeldRedraw"/>).</summary>
	public CHeldRedraw Redraw => _redraw ??= new CHeldRedraw(this);

	private CHeldRedraw? _redraw;

	/// <summary>The fonts the names are written in, by the faction's icon: none, then the three of TFH [exe the names].</summary>
	private static readonly string[] FontNames = { "neutral_country", "comintern_country", "axis_country", "allies_country" };

	/// <summary>The font file a name is written in where its own font has no descriptor: the base game's neutral names'.</summary>
	private const string FallbackFont = "kart_font";

	private const string Rebels = "REB";

	private CMap _map = null!;
	private CGameState _state = null!;
	private CGuiFonts _fonts = null!;
	private CMapNameWorld _world = null!;

	private readonly Dictionary<CCountryTag, (int Signature, int Font, CCountryMapName? Name)> _names = new();
	private readonly Dictionary<CCountryTag, (int Signature, int Font, HashSet<int> Piece, string Text)> _wanted = new();
	private readonly (CGuiFont? Font, CFontDescriptor? Descriptor, Color Ink)?[] _fontCache = new (CGuiFont?, CFontDescriptor?, Color)?[FontNames.Length];


	/// <summary>Has to be called before the node enters the tree.</summary>
	public void Setup(CMap map, CGameState state, CGuiFonts fonts)
	{
		_map = map;
		_state = state;
		_fonts = fonts;
		_fonts.BeginAhead(FontNames);

		ushort[] raster = map.Raster.ToArray();
		_world = new CMapNameWorld
		{
			Width = map.Width,
			Height = map.Height,
			ProvinceAt = (x, y) => raster[y * map.Width + x],
			IsLand = id => id > 0 && id < state.Provinces.Count && !state.Provinces[id].IsSea,
			Controller = id => id > 0 && id < state.Provinces.Count && state.Provinces[id].Controller is { } tag
				? (state.Country(tag)?.Index ?? -1) + 1 : 0,
			Shape = id => id > 0 && id < map.ProvinceCount ? map.Shapes[id] : default,
			Neighbours = id => id > 0 && id < map.ProvinceCount ? map.Edges[id].Select(e => e.To) : Enumerable.Empty<int>(),
		};
	}

	/// <summary>
	/// Which names are wanted and what each rests on - the piece of land, the font and the text - so that a name whose
	/// signature changed is laid out again when next drawn (<c>mapnames.md</c>, section 4).
	/// </summary>
	public void Refresh()
	{
		HashSet<CCountryTag> owning = _owning;
		owning.Clear();
		foreach (CProvince province in _state.Provinces)
		{
			if (province.Owner is { } owner)
			{
				owning.Add(owner);
			}
		}
		MarkControlChanged();
		_shown.Clear();
		_shown.AddRange(_wanted.Select(wanted => (wanted.Key, wanted.Value.Signature)));
		_wanted.Clear();
		foreach (CCountry country in _state.Countries)
		{
			if (!owning.Contains(country.Tag) || country.Tag.Value == Rebels)
			{
				continue;
			}
			(HashSet<int> piece, HashCode pieceHash) = PieceOf(country);
			int icon = CAlignment.FactionGroup(_state, country)?.FactionIcon ?? 0;
			// An icon past the table reads past the original's table (FINDINGS-farmap.md, B.1); here it takes no faction's font.
			int font = icon >= 0 && icon < FontNames.Length ? icon : 0;
			HashCode hash = pieceHash;
			hash.Add(font);
			hash.Add(country.Name);
			_wanted[country.Tag] = (hash.ToHashCode(), font, piece, country.Name);
		}
		foreach (CCountryTag gone in _names.Keys.Where(tag => !_wanted.ContainsKey(tag)).ToList())
		{
			_names.Remove(gone);
		}
		// Drawn again only where a name is wanted or laid otherwise than it was drawn: the same names in the same order on
		// the same land draw the same picture.
		if (!_shown.SequenceEqual(_wanted.Select(wanted => (wanted.Key, wanted.Value.Signature))))
		{
			Redraw.Request();
			_aheadDue = true;
		}
	}

	/// <summary>
	/// Ours, for the frame (<c>docs/performance.md</c>, section 18): a country's piece of land and the hash of its provinces
	/// in order, kept until its capital, or the controller of a province it controlled or controls now, changes - what the
	/// flood from its capital reads (<see cref="CCountryMapNameLayout.Piece"/>) - rather than flooded again for every
	/// country at every colouring of the map.
	/// </summary>
	private (HashSet<int> Piece, HashCode Hash) PieceOf(CCountry country)
	{
		int index = country.Index + 1;
		// A piece whose country's control changed is no longer kept (MarkControlChanged), whether or not it was asked for
		// at that refresh.
		if (_pieces.TryGetValue(country.Tag, out var kept) && kept.Capital == country.Capital && kept.Index == index)
		{
			return (kept.Piece, kept.Hash);
		}
		HashSet<int> piece = CCountryMapNameLayout.Piece(_world, country.Capital, index);
		var hash = new HashCode();
		foreach (int id in piece.OrderBy(id => id))
		{
			hash.Add(id);
		}
		_pieces[country.Tag] = (country.Capital, index, piece, hash);
		return (piece, hash);
	}

	/// <summary>
	/// The controllers of the land as the flood reads them, set beside those of the last refresh: every country that lost or
	/// gained a province since marked, and its kept piece dropped, to be flooded again when next asked for. Dropped here
	/// and not left to the asking: a country that owns no province is not asked for its piece at this refresh, and a piece
	/// it kept from before would be taken up again, over land it no longer holds, were it to own land again with no
	/// controller changing in that refresh. The first refresh marks nothing, there being no piece kept.
	/// </summary>
	private void MarkControlChanged()
	{
		_controlChanged.Clear();
		int count = _state.Provinces.Count;
		if (_controllers.Length != count)
		{
			_controllers = new int[count];
			_pieces.Clear();
		}
		for (int id = 1; id < count; id++)
		{
			int controller = _world.Controller(id);
			if (controller != _controllers[id])
			{
				_controlChanged.Add(_controllers[id]);
				_controlChanged.Add(controller);
				_controllers[id] = controller;
			}
		}
		if (_controlChanged.Count == 0)
		{
			return;
		}
		_dropped.Clear();
		foreach ((CCountryTag tag, var kept) in _pieces)
		{
			if (_controlChanged.Contains(kept.Index))
			{
				_dropped.Add(tag);
			}
		}
		foreach (CCountryTag tag in _dropped)
		{
			_pieces.Remove(tag);
		}
	}

	/// <summary>The countries whose kept piece a refresh drops; kept to make no list at each.</summary>
	private readonly List<CCountryTag> _dropped = new();

	private readonly HashSet<CCountryTag> _owning = new();
	private readonly Dictionary<CCountryTag, (int Capital, int Index, HashSet<int> Piece, HashCode Hash)> _pieces = new();
	private readonly HashSet<int> _controlChanged = new();
	private int[] _controllers = Array.Empty<int>();

	/// <summary>The names wanted, and their signatures, as they were before this refresh: whether to draw again.</summary>
	private readonly List<(CCountryTag Tag, int Signature)> _shown = new();

	private (CGuiFont? Font, CFontDescriptor? Descriptor, Color Ink) Font(int index)
	{
		if (_fontCache[index] is { } known)
		{
			return known;
		}
		CGuiFont? font = _fonts.Find(FontNames[index]);
		CFontDescriptor? descriptor = font is null ? null : _fonts.Descriptor(font.FontName);
		// A font named with no descriptor - a translation's that the install lacks - has nothing to lay a name out by:
		// the base game's own file of the neutral names stands in, so that the map keeps its names. Ours.
		if (descriptor is null && _fonts.Find(FallbackFont) is { Font: not null } fallback
			&& _fonts.Descriptor(fallback.FontName) is { } fallbackDescriptor)
		{
			font = fallback;
			descriptor = fallbackDescriptor;
		}
		// The atlas's own ink: the font's colour key is not read on this path (FINDINGS-farmap.md, B.1).
		Color ink = font is null ? Colors.Black : _fonts.Find(font.FontName)?.Color ?? Colors.Black;
		(CGuiFont?, CFontDescriptor?, Color) made = (font, descriptor, ink);
		_fontCache[index] = made;
		return made;
	}

	/// <summary>Whether a name may be wanted that is not laid out yet.</summary>
	private bool _aheadDue;

	/// <summary>The names being laid out beside the frames, and the seconds since the last were taken over.</summary>
	private Task<List<(CCountryTag Tag, int Signature, int Font, CCountryMapName? Name)>>? _ahead;
	private double _sinceAhead = AheadInterval;

	/// <summary>The least seconds between two layings ahead: at the top speed of a war hands change most hours.</summary>
	private const double AheadInterval = 1.0;

	/// <summary>
	/// Ours, for the frame (<c>docs/performance.md</c>, section 61): each frame, what the names need before they can be drawn
	/// made while nobody looks at them - the fonts of those wanted, one a frame as its fields are done, then every name not
	/// laid out yet, on a thread beside. What a name is laid over does not change while a game is played - the raster, the
	/// provinces' boxes, which are sea - and its piece of land is a set nothing writes to once made, so the hours may run.
	/// A name is taken over only where it is still wanted as it was laid; one not done when it is drawn is laid out there.
	/// </summary>
	public void Step(double delta)
	{
		_sinceAhead += delta;
		if (_ahead is { } laying)
		{
			if (!laying.IsCompleted)
			{
				return;
			}
			_ahead = null;
			_sinceAhead = 0;
			if (laying.IsCompletedSuccessfully)
			{
				foreach ((CCountryTag tag, int signature, int font, CCountryMapName? name) in laying.Result)
				{
					if (_wanted.TryGetValue(tag, out var wanted) && wanted.Signature == signature)
					{
						_names[tag] = (signature, font, name);
					}
				}
			}
		}
		// Seen, they are laid out as they are drawn.
		if (!_aheadDue || _sinceAhead < AheadInterval || Visible)
		{
			return;
		}
		var work = new List<(CCountryTag Tag, int Signature, int Font, HashSet<int> Piece, string Text, CFontDescriptor Descriptor)>();
		foreach ((CCountryTag tag, (int signature, int fontIndex, HashSet<int> piece, string text)) in _wanted)
		{
			if (_names.TryGetValue(tag, out var laid) && laid.Signature == signature)
			{
				continue;
			}
			if (_fontCache[fontIndex] is null)
			{
				if (_fonts.IsAheadDone(FontNames[fontIndex]))
				{
					Font(fontIndex);
				}
				return;
			}
			(CGuiFont? font, CFontDescriptor? descriptor, Color _) = Font(fontIndex);
			if (font?.Font is not null && descriptor is not null)
			{
				work.Add((tag, signature, fontIndex, piece, Written(text, font), descriptor));
			}
		}
		_aheadDue = false;
		if (work.Count > 0)
		{
			CMapNameWorld world = _world;
			_ahead = Task.Run(() => work.ConvertAll(one => (one.Tag, one.Signature, one.Font,
				CCountryMapNameLayout.Lay(world, one.Piece, one.Text, one.Descriptor))));
		}
	}

	/// <summary>The name as it is drawn, before its letters are taken one by one (CGuiFonts.Shown).</summary>
	private string Written(string text, CGuiFont font)
	{
		string shown = _fonts.Shown(text);
		return font.Effect ? CCountryMapNameLayout.Upper(shown) : shown;
	}

	private Color? _ink;

	/// <summary>The one colour every name is written in, a mod's map look's (mapdraw.md, section 9); null for each font's own.</summary>
	public Color? Ink
	{
		set
		{
			if (_ink != value)
			{
				_ink = value;
				QueueRedraw();
			}
		}
	}

	private Color? _litInk;
	private CCountryTag? _lit;

	/// <summary>The colour of the name of the country whose land the look's lamp is on, where cream on lit land would be lost; null for <see cref="Ink"/>.</summary>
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

	/// <summary>Whose land the lamp is on, none where everything is lit alike.</summary>
	public void LightOn(CCountryTag? country)
	{
		if (_lit != country)
		{
			_lit = country;
			if (_litInk is not null)
			{
				QueueRedraw();
			}
		}
	}

	public override void _Draw()
	{
		foreach ((CCountryTag tag, (int signature, int fontIndex, HashSet<int> piece, string text)) in _wanted)
		{
			(CGuiFont? font, CFontDescriptor? descriptor, Color ink) = Font(fontIndex);
			if (font?.Font is null || descriptor is null)
			{
				continue;
			}
			if (!_names.TryGetValue(tag, out var laid) || laid.Signature != signature)
			{
				laid = (signature, fontIndex, CCountryMapNameLayout.Lay(_world, piece, Written(text, font), descriptor));
				_names[tag] = laid;
			}
			if (laid.Name is { } name)
			{
				foreach (float copy in new[] { -_map.Width, 0f, _map.Width })
				{
					DrawName(name, font, descriptor, (tag == _lit ? _litInk : null) ?? _ink ?? ink, copy);
				}
			}
		}
		DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
	}

	/// <summary>
	/// Each letter drawn so that its glyph's box stands where the layout put it: the pen and the line the letters stand on
	/// found from the box's middle by the glyph's offsets, turned along the way the name reads, in the map's 2D space -
	/// a world point (x, z) is the 2D point (x + 0.5, H − 0.5 − z) (<c>mapdraw.md</c>, section 3).
	/// </summary>
	private void DrawName(CCountryMapName name, CGuiFont font, CFontDescriptor descriptor, Color ink, float copy)
	{
		foreach (CMapNameLetter letter in name.Letters)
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
			if (descriptor.IsStandIn(letter.Character) && _fonts.WideFont(bold: true) is { } wide)
			{
				DrawSetTransform(origin, angle, new Vector2(k, k));
				DrawString(wide, Vector2.Zero, letter.Character.ToString(), HorizontalAlignment.Left, -1f, descriptor.WideSide, ink);
				continue;
			}
			DrawSetTransform(origin, angle, new Vector2(k * font.Narrowing, k));
			string shown = Interface.Text.CWindows1252.ToDisplay(letter.Character.ToString());
			DrawString(font.Font, Vector2.Zero, shown, HorizontalAlignment.Left, -1f, font.Size, ink);
		}
	}
}
