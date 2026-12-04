using System;
using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// A moment's fills and borders read together, in a mode (<c>docs/mechanics/wiki.md</c>, section 5a): each province's
/// colour and the line between two provinces, for every renderer alike - the painted picture and the window's shader take
/// both from here, so that they cannot part. The lines do not hang on the mode: the same in each.
/// </summary>
public sealed class CWikiMapColouring
{
	/// <summary>Land of no holder in the political colours: the game's political map's grey, 0x99 in every byte.</summary>
	public static readonly (byte R, byte G, byte B) Unheld = (153, 153, 153);

	/// <summary>
	/// How far the mixed mode fades a holder's colour toward the others' light shade: the sides' land by
	/// <see cref="SideFade"/>, so that the page's subject stands out in its own shade whatever a holder's colour, and the
	/// land of neither side by <see cref="OtherFade"/>, paler still.
	/// </summary>
	public const double SideFade = 0.4, OtherFade = 0.75;

	private readonly Dictionary<int, CWikiMapShade> _shades = new();
	private readonly Dictionary<int, string> _holders = new();
	private readonly Dictionary<int, int> _sides = new();
	private readonly HashSet<(int, int)> _stressed = new();
	private readonly IReadOnlyDictionary<string, CWikiMapShade> _countries;
	private bool _lines, _provinceLines;

	public EWikiMapMode Mode { get; }

	private CWikiMapColouring(EWikiMapMode mode, IReadOnlyDictionary<string, CWikiMapShade>? countries)
	{
		Mode = mode;
		_countries = countries ?? new Dictionary<string, CWikiMapShade>();
	}

	/// <summary>
	/// Layers read in order, a later one's shade, holder and side of a province over an earlier one's: the fills' shades,
	/// the borders' holders, sides and stressed pairs. Every other layer is passed over. <paramref name="countries"/> is
	/// each holder's colour (<see cref="CWikiMapScene.Countries"/>).
	/// </summary>
	public static CWikiMapColouring Of(IEnumerable<CWikiMapLayer> layers, EWikiMapMode mode = EWikiMapMode.Roles,
		IReadOnlyDictionary<string, CWikiMapShade>? countries = null)
	{
		var colouring = new CWikiMapColouring(mode, countries);
		foreach (CWikiMapLayer layer in layers)
		{
			if (layer is CWikiMapFills fills)
			{
				foreach ((int id, CWikiMapShade shade) in fills.Shades)
				{
					colouring._shades[id] = shade;
				}
			}
			else if (layer is CWikiMapBorders borders)
			{
				colouring._lines = true;
				colouring._provinceLines = borders.ProvinceLines;
				foreach ((int id, string tag) in borders.Holders)
				{
					colouring._holders[id] = tag;
				}
				foreach ((int id, int side) in borders.Sides)
				{
					colouring._sides[id] = side;
				}
				colouring._stressed.UnionWith(borders.Stressed);
			}
			else if (layer is CWikiMapChanges changes)
			{
				colouring.Apply(changes);
			}
		}
		return colouring;
	}

	/// <summary>A moment of a scene in a mode: the scene's layers and the moment's, and the scene's countries' colours.</summary>
	public static CWikiMapColouring Of(CWikiMapScene scene, CWikiMapMoment moment, EWikiMapMode mode) =>
		Of(scene.LayersOf(moment), mode, scene.Countries);

	/// <summary>A province's shade: a fill's, else the sea's where it is no province (0) and others' land elsewhere.</summary>
	public CWikiMapShade Shade(int id) =>
		_shades.TryGetValue(id, out CWikiMapShade shade) ? shade : CWikiMapShade.Of(id == 0 ? EWikiMapRole.Sea : EWikiMapRole.Other);

	/// <summary>Who held a land province, a country's tag; empty where nobody did or no borders layer names it.</summary>
	public string Holder(int id) => _holders.TryGetValue(id, out string? tag) ? tag : "";

	/// <summary>The side a land province's holder stood on, numbered from 1 (<see cref="CWikiMapScene.Sides"/>); 0 none.</summary>
	public int Side(int id) => _sides.TryGetValue(id, out int side) ? side : 0;

	/// <summary>
	/// A province's colour in the mode. <b>Roles</b>: its shade's (<c>CWikiMapPainter.Colour</c>). <b>Political</b>: the sea
	/// its shade's; land its holder's colour, or <see cref="Unheld"/> grey where it has none. <b>Mixed</b>: a shade of the
	/// page's own colour, the sea's, or a role that is no side's - the page's subject, a pocket - its shade's; land of a
	/// side's role its holder's colour faded by <see cref="SideFade"/> toward the others' shade, land of others' role by
	/// <see cref="OtherFade"/>.
	/// </summary>
	public (byte R, byte G, byte B) Colour(int id)
	{
		CWikiMapShade shade = Shade(id);
		if (Mode == EWikiMapMode.Roles || shade.IsSea || (Mode == EWikiMapMode.Mixed && KeepsShade(shade)))
		{
			return CWikiMapPainter.Colour(shade);
		}
		(byte r, byte g, byte b) = HolderColour(id);
		if (Mode == EWikiMapMode.Mixed)
		{
			double fade = shade.Role == EWikiMapRole.Other ? OtherFade : SideFade;
			(byte fr, byte fg, byte fb) = CWikiMapPainter.Colour(EWikiMapRole.Other);
			return (Mix(r, fr, fade), Mix(g, fg, fade), Mix(b, fb, fade));
		}
		return (r, g, b);
	}

	private (byte R, byte G, byte B) HolderColour(int id) =>
		Holder(id) is { Length: > 0 } tag && _countries.TryGetValue(tag, out CWikiMapShade country) ? CWikiMapPainter.Colour(country) : Unheld;

	private static byte Mix(byte from, byte to, double fade) => (byte)Math.Round(from + (to - from) * fade);

	/// <summary>
	/// Whether a shade keeps its own colour in the mixed mode: the sea's, a page's own colour, and a role that is no side's
	/// and not others' - the page's subject. The roles of the sides and of others give way to their holders' colours.
	/// </summary>
	public static bool KeepsShade(CWikiMapShade shade) =>
		shade.Own || shade.Role is not (EWikiMapRole.Other or EWikiMapRole.TrappedSide or EWikiMapRole.EncirclerSide);

	/// <summary>
	/// Whether a legend's shade stands for what the mode shows: a colour of the page's own - a battle's mark, won or lost -
	/// in every mode, as the marks are drawn so in every one; of the roles, every one in the roles' mode, none in the
	/// political, the kept in the mixed.
	/// </summary>
	public static bool InLegend(CWikiMapShade shade, EWikiMapMode mode) => shade.Own || mode switch
	{
		EWikiMapMode.Roles => true,
		EWikiMapMode.Mixed => KeepsShade(shade),
		_ => false,
	};

	/// <summary>
	/// The line between two provinces, the same in every mode: 0 none - within a province, between two seas, or with no
	/// borders layer; 2 strong where their shades differ, their holders differ or the pair is stressed; else 1, thin, where
	/// province lines are on.
	/// </summary>
	public int Line(int a, int b)
	{
		if (!_lines || a == b)
		{
			return 0;
		}
		CWikiMapShade sa = Shade(a), sb = Shade(b);
		if (sa.IsSea && sb.IsSea)
		{
			return 0;
		}
		return sa != sb || Holder(a) != Holder(b) || _stressed.Contains((Math.Min(a, b), Math.Max(a, b))) ? 2 : _provinceLines ? 1 : 0;
	}

	/// <summary>
	/// A layer of changes laid over what is read so far (<see cref="CWikiMapChanges"/>): those in force, in order, each
	/// province's shade, holder and side from its change - a side of 0 none, a holder empty nobody.
	/// </summary>
	private void Apply(CWikiMapChanges changes)
	{
		foreach (CWikiMapChange change in changes.InForce)
		{
			_shades[change.Province] = change.Shade;
			_holders[change.Province] = change.Holder;
			if (change.Side > 0)
			{
				_sides[change.Province] = change.Side;
			}
			else
			{
				_sides.Remove(change.Province);
			}
		}
	}
}
