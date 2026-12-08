using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Interface.Wiki.Maps;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// The armies' men lettered onto their land, frame after frame (<c>docs/mechanics/video.md</c>, section 4, <i>Lettered</i>):
/// each army's figure, rounded to three figures, laid as large as its land holds along the land's length
/// (<see cref="CWikiVideoLetterFitter"/>) - hidden where that is under <see cref="LeastPixels"/> - and calm in motion: each
/// line kept from frame to frame as the same army's where their land overlaps most, gliding toward its new place, size and
/// angle a share a frame, its figure held until the men have moved most of a unit of its last figure, and faded in and out
/// as it comes and goes.
/// </summary>
public sealed class CWikiVideoLetters
{
	/// <summary>The least capitals' height lettered, in pixels of a picture 1,080 high: a line no larger is hidden.</summary>
	public const double LeastPixels = 16;

	/// <summary>The most capitals' height lettered, a share of the view's height.</summary>
	public const double MostShare = 0.12;

	/// <summary>How far a line glides toward its new place, size and angle in a day of the war.</summary>
	public const double DayGlide = 0.3;

	/// <summary>The seconds of film a line takes to fade in or out.</summary>
	public const double FadeSeconds = 0.5;

	/// <summary>How far a figure's men may move from it before it is written again: a share of a unit of its last figure.</summary>
	public const double Hold = 0.75;

	private sealed class CLine
	{
		public int Camp, Enemy;
		public HashSet<int> Provinces = new();
		public long Shown;
		public string Text = "";
		public (byte R, byte G, byte B) Colour;
		public bool Placed, Wanted;
		public double X, Y, Angle, Height, Alpha;
		public CWikiVideoLetterFit? Target;
	}

	private readonly CWikiVideoLetterGrid _grid;
	private readonly CWikiWords? _words;
	private readonly List<CLine> _lines = new();

	/// <param name="clear">Whether a point of the view, in its texels from its north-western corner, may be lettered over.</param>
	/// <param name="glide">The share of the way a line glides a frame (<see cref="GlideOf"/>); <paramref name="fade"/> the share of its fading a frame (<see cref="FadeOf"/>).</param>
	public CWikiVideoLetters(CWikiMapRaster raster, double glide, double fade, CWikiWords? words = null, Func<double, double, bool>? clear = null,
		int rows = CWikiVideoLetterGrid.DefaultRows)
	{
		_grid = new CWikiVideoLetterGrid(raster, clear, rows);
		_words = words;
		Glide = glide;
		Fade = fade;
		Least = LeastPixels / 1080.0 * rows;
		Most = MostShare * rows;
	}

	/// <summary>The share of the way a line glides a frame: <see cref="DayGlide"/> a day of the war, so <c>1 − 0.7^(days a frame)</c>.</summary>
	public static double GlideOf(int daysPerSecond, int fps) => 1 - Math.Pow(1 - DayGlide, (double)daysPerSecond / Math.Max(1, fps));

	/// <summary>The share of a fade a frame: the whole in <see cref="FadeSeconds"/> of film.</summary>
	public static double FadeOf(int fps) => Math.Min(1, 1 / (FadeSeconds * Math.Max(1, fps)));

	public double Glide { get; }

	public double Fade { get; }

	/// <summary>The least and the most capitals' height lettered, in cells.</summary>
	public double Least { get; }

	public double Most { get; }

	/// <summary>The grid the lines are fitted on.</summary>
	public CWikiVideoLetterGrid Grid => _grid;

	/// <summary>
	/// The frame's lines: each army of <paramref name="groups"/> - their land disjoint, as the armies' stretches and fronts are
	/// - matched to the last frame's line of its camp whose land overlaps its own most, else a new line; fitted to its land,
	/// glided there and faded in; the last frame's lines matched by none faded out where they were.
	/// </summary>
	public List<CWikiVideoLettering> Next(IReadOnlyList<CWikiVideoLetterGroup> groups)
	{
		var areaOf = new Dictionary<int, int>();
		for (int k = 0; k < groups.Count; k++)
		{
			foreach (int id in groups[k].Provinces)
			{
				areaOf.TryAdd(id, k);
			}
		}
		CWikiVideoLetterShape[] shapes = _grid.Shapes(id => areaOf.TryGetValue(id, out int k) ? k : -1, groups.Count);

		// The same army as the last frame's: of its camp, the land they share the most, the largest overlaps first.
		var linesOf = new Dictionary<int, List<int>>();
		for (int l = 0; l < _lines.Count; l++)
		{
			foreach (int id in _lines[l].Provinces)
			{
				if (!linesOf.TryGetValue(id, out List<int>? list))
				{
					linesOf[id] = list = new List<int>();
				}
				list.Add(l);
			}
		}
		var pairs = new List<(int Shared, int Group, int Line)>();
		for (int k = 0; k < groups.Count; k++)
		{
			var shared = new Dictionary<int, int>();
			foreach (int id in groups[k].Provinces)
			{
				if (linesOf.TryGetValue(id, out List<int>? list))
				{
					foreach (int l in list)
					{
						if (_lines[l].Camp == groups[k].Camp)
						{
							shared[l] = shared.GetValueOrDefault(l) + 1;
						}
					}
				}
			}
			pairs.AddRange(shared.Select(s => (s.Value, k, s.Key)));
		}
		var lineOf = new int[groups.Count];
		Array.Fill(lineOf, -1);
		var taken = new HashSet<int>();
		foreach ((int _, int k, int l) in pairs.OrderByDescending(p => p.Shared).ThenBy(p => p.Group).ThenBy(p => p.Line))
		{
			if (lineOf[k] < 0 && taken.Add(l))
			{
				lineOf[k] = l;
			}
		}
		foreach (CLine line in _lines)
		{
			line.Wanted = false;
		}
		var lines = new List<CLine>();
		for (int l = 0; l < _lines.Count; l++)
		{
			if (taken.Contains(l))
			{
				lines.Add(_lines[l]);
			}
		}
		var groupsLines = new HashSet<CLine>();
		for (int k = 0; k < groups.Count; k++)
		{
			CWikiVideoLetterGroup group = groups[k];
			CLine line;
			if (lineOf[k] >= 0)
			{
				line = _lines[lineOf[k]];
			}
			else
			{
				line = new CLine();
				lines.Add(line);
			}
			groupsLines.Add(line);
			line.Camp = group.Camp;
			line.Enemy = group.Enemy;
			line.Provinces = group.Provinces.ToHashSet();
			line.Colour = group.Colour;
			line.Shown = Held(line.Shown, group.Men);
			line.Text = Figure(line.Shown, _words);
			CWikiVideoLetterFit? fit = CWikiVideoLetterFitter.Best(shapes[k], line.Text,
				line.Target is { } last ? (last.X, last.Y) : shapes[k].Middle, Most, line.Target);
			if (fit is not null && fit.Height >= Least)
			{
				line.Target = fit;
				line.Wanted = true;
			}
		}
		// The last frame's lines no army matched: faded out where they stand.
		for (int l = 0; l < _lines.Count; l++)
		{
			if (!taken.Contains(l) && _lines[l].Alpha > 0)
			{
				lines.Add(_lines[l]);
			}
		}

		var letters = new List<CWikiVideoLettering>();
		_lines.Clear();
		foreach (CLine line in lines)
		{
			if (line.Wanted && line.Target is { } target)
			{
				if (!line.Placed || line.Alpha <= 0)
				{
					(line.X, line.Y, line.Angle, line.Height) = (target.X, target.Y, target.Angle, target.Height);
					line.Placed = true;
				}
				else
				{
					line.X += (target.X - line.X) * Glide;
					line.Y += (target.Y - line.Y) * Glide;
					line.Angle += (target.Angle - line.Angle) * Glide;
					line.Height += (target.Height - line.Height) * Glide;
				}
				// The film's first frame shows its lines whole: nothing came before them.
				line.Alpha = _started ? Math.Min(1, line.Alpha + Fade) : 1;
			}
			else
			{
				line.Alpha = Math.Max(0, line.Alpha - Fade);
			}
			// Kept while an army is its own or it is still fading; one faded out and matched by none let go.
			if (!line.Wanted && line.Alpha <= 0 && !groupsLines.Contains(line))
			{
				continue;
			}
			_lines.Add(line);
			if (line.Placed && line.Alpha > 0)
			{
				double cell = _grid.Cell;
				letters.Add(new CWikiVideoLettering(line.Text, line.X * cell, line.Y * cell, line.Angle, line.Height * cell, line.Colour, line.Alpha));
			}
		}
		_started = true;
		return letters;
	}

	private bool _started;

	/// <summary>Men rounded to three figures: 1,237,512 is 1,240,000 and 869,551 is 870,000.</summary>
	public static long Rounded(long men)
	{
		if (men < 1000)
		{
			return Math.Max(0, men);
		}
		long unit = Unit(men);
		return (long)Math.Round(men / (double)unit, MidpointRounding.AwayFromZero) * unit;
	}

	/// <summary>A unit of a figure's third figure: 10,000 for 1,240,000.</summary>
	public static long Unit(long figure)
	{
		long unit = 1;
		for (long top = Math.Max(1, figure); top >= 1000; top /= 10)
		{
			unit *= 10;
		}
		return unit;
	}

	/// <summary>
	/// The figure shown for so many men, the last frame's <paramref name="shown"/>: kept until the men have moved
	/// <see cref="Hold"/> of a unit of its third figure from it, so that men going up and down about a rounding do not flicker.
	/// </summary>
	public static long Held(long shown, long men)
	{
		if (shown <= 0)
		{
			return Rounded(men);
		}
		return Math.Abs(men - shown) < Hold * Unit(shown) ? shown : Rounded(men);
	}

	/// <summary>A rounded figure as lettered: "870,000" under a million, "1.24M" from one (<c>WIKI_VIDEO_MILLIONS</c>).</summary>
	public static string Figure(long rounded, CWikiWords? words = null)
	{
		if (rounded < 1_000_000)
		{
			return CWikiWords.Figure(rounded);
		}
		double millions = rounded / 1_000_000.0;
		int whole = millions >= 100 ? 3 : millions >= 10 ? 2 : 1;
		string n = millions.ToString("F" + Math.Max(0, 3 - whole), CultureInfo.InvariantCulture);
		return words?.Text("WIKI_VIDEO_MILLIONS", "$N$M", ("N", n)) ?? n + "M";
	}
}
