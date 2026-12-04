using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Content.Map;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// The part of the map a video shows (<c>docs/mechanics/video.md</c>, section 2), by a preset's name or as
/// <c>x,y,width,height</c> in map pixels (y counting north): a preset is the box of some countries' capitals, grown on each
/// side by a share of it - so that it fits a mod whose map is drawn otherwise, as BlackICE's is - and every view widened or
/// heightened about its middle to the picture's shape.
/// </summary>
public static class CWikiVideoArea
{
	/// <summary>Each preset: the countries whose capitals it holds, and how far it grows west, east, south and north, as shares of their box.</summary>
	private static readonly Dictionary<string, (string[] Tags, double West, double East, double South, double North)> Presets = new(StringComparer.OrdinalIgnoreCase)
	{
		["europe"] = (new[] { "ENG", "POR", "NOR", "FIN", "SOV", "TUR", "EGY" }, 0.10, 0.32, 0.12, 0.32),
		["east"] = (new[] { "GER", "POL", "FIN", "SOV", "ROM" }, 0.08, 0.45, 0.25, 0.20),
		["mediterranean"] = (new[] { "ITA", "SPR", "EGY", "TUR", "GRE" }, 0.08, 0.12, 0.25, 0.10),
		["asia"] = (new[] { "CHI", "JAP", "SIA", "MAN" }, 0.25, 0.25, 0.30, 0.20),
		["pacific"] = (new[] { "JAP", "AST", "PHI", "HOL" }, 0.15, 0.80, 0.10, 0.15),
	};

	public static IEnumerable<string> Names => Presets.Keys.Append("world");

	/// <summary>
	/// The view of a preset or an explicit box, shaped to <paramref name="aspect"/> (width over height): a preset's no taller
	/// than the world's rows (<see cref="KeptToRows"/>); the world's the map's whole width, shown on those rows with bands
	/// above and below (<see cref="Bands"/>); a box as typed. Null where the name is no preset and no box, or no country of
	/// the preset has a capital on the map.
	/// </summary>
	public static CWikiMapView? View(string area, CGameState state, CMap map, double aspect)
	{
		double minX, minY, maxX, maxY;
		string[] parts = area.Split(',');
		bool typed = parts.Length == 4 && parts.All(p => int.TryParse(p, NumberStyles.Integer, CultureInfo.InvariantCulture, out _));
		if (typed)
		{
			int[] box = parts.Select(p => int.Parse(p, CultureInfo.InvariantCulture)).ToArray();
			(minX, minY, maxX, maxY) = (box[0], box[1], box[0] + box[2], box[1] + box[3]);
		}
		else if (IsWorld(area))
		{
			// The poles' empty rows left out, and the whole width kept: shaped to the picture it runs past those rows, which
			// the film covers with bands (Bands) rather than cut East Asia and the Pacific off its sides.
			(minX, minY, maxX, maxY) = (0, map.Height * WorldSouth, map.Width, map.Height * WorldNorth);
		}
		else if (Presets.TryGetValue(area, out var preset))
		{
			var points = preset.Tags.Select(tag => state.Country(new CCountryTag(tag))).Where(c => c is not null && c.Capital > 0 && c.Capital < map.Positions.Count)
				.Select(c => map.Positions[c!.Capital]).Where(p => p.X > 0 || p.Y > 0).ToList();
			if (points.Count == 0)
			{
				return null;
			}
			minX = points.Min(p => p.X);
			maxX = points.Max(p => p.X);
			minY = points.Min(p => p.Y);
			maxY = points.Max(p => p.Y);
			double w = Math.Max(1, maxX - minX), h = Math.Max(1, maxY - minY);
			(minX, maxX, minY, maxY) = (minX - w * preset.West, maxX + w * preset.East, minY - h * preset.South, maxY + h * preset.North);
		}
		else
		{
			return null;
		}
		CWikiMapView shaped = Shape(minX, minY, maxX, maxY, aspect, map.Height);
		return typed || IsWorld(area) ? shaped : KeptToRows(shaped, aspect, map.Height);
	}

	private static bool IsWorld(string area) => area.Equals("world", StringComparison.OrdinalIgnoreCase);

	/// <summary>The rows of the map a film shows at most, as shares of its height from the south: the world's, the poles' empty rows left out.</summary>
	public const double WorldSouth = 0.10, WorldNorth = 0.93;

	/// <summary>
	/// The bands a film of an area is letterboxed with: the world's, its whole width shown on <see cref="WorldSouth"/> to
	/// <see cref="WorldNorth"/>, the rest of the picture's height above and below; none for any other area.
	/// </summary>
	public static CWikiVideoBands Bands(string area, CWikiMapView view, int mapHeight) =>
		IsWorld(area) && mapHeight > 0 ? CWikiVideoBands.Outside(view, mapHeight * WorldSouth, mapHeight * WorldNorth) : CWikiVideoBands.None;

	/// <summary>
	/// A view shaped to the picture that would run past <see cref="WorldSouth"/> and <see cref="WorldNorth"/> - a preset's, a
	/// war fought across the world - cut to those rows and its sides with them, about its middle, rather than show bands of
	/// no map above and below; any other as it is. The world's own preset is not cut (<see cref="Bands"/>).
	/// </summary>
	public static CWikiMapView KeptToRows(CWikiMapView shaped, double aspect, int mapHeight)
	{
		double most = mapHeight * (WorldNorth - WorldSouth);
		if (mapHeight <= 0 || shaped.Height <= most)
		{
			return shaped;
		}
		double h = most, w = h * aspect;
		double cx = shaped.X + shaped.Width / 2.0, cy = shaped.Y + shaped.Height / 2.0;
		double y = Math.Max(mapHeight * WorldSouth, Math.Min(cy - h / 2, mapHeight * WorldNorth - h));
		return new CWikiMapView((int)Math.Round(cx - w / 2), (int)Math.Round(y), (int)Math.Round(w), (int)Math.Round(h));
	}

	/// <summary>A box widened or heightened about its middle to a shape, moved back onto the map's rows where it can be.</summary>
	public static CWikiMapView Shape(double minX, double minY, double maxX, double maxY, double aspect, int mapHeight)
	{
		double w = Math.Max(1, maxX - minX), h = Math.Max(1, maxY - minY);
		if (w / h < aspect)
		{
			w = h * aspect;
		}
		else
		{
			h = w / aspect;
		}
		double cx = (minX + maxX) / 2, cy = (minY + maxY) / 2;
		double y = cy - h / 2;
		if (h <= mapHeight)
		{
			y = Math.Clamp(y, 0, mapHeight - h);
		}
		return new CWikiMapView((int)Math.Round(cx - w / 2), (int)Math.Round(y), (int)Math.Round(w), (int)Math.Round(h));
	}
}
