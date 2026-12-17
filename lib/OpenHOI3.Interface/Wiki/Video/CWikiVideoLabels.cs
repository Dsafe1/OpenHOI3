using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki.Maps;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// Where a video's armies are written, frame after frame (<c>docs/mechanics/video.md</c>, section 4, <i>Written</i>): the
/// largest first, each gliding from the last frame's place, and no two ever over each other. A garrison near a larger army of its
/// side, and two of a side whose figures would cover each other where they stand, are written as one army; one that would
/// cover another is nudged to the nearest place free on its own land; one with none there is merged into an army of its
/// side it would cover; failing that it is nudged to a free place nearby over the sea or its side's other land; and only
/// failing that left out. The date's and the caption's band at the top, the legend's corner and the credit's are kept clear. All in map
/// pixels, y counting north.
/// </summary>
public sealed class CWikiVideoLabels
{
	/// <summary>The most armies written at once, the largest first.</summary>
	public const int MostLabels = 9;

	/// <summary>How far a label may jump from one frame to the next and still be the same.</summary>
	private const double SameLabel = 160;

	/// <summary>
	/// How far a label moves toward where it belongs each frame, so that it glides: 0.18 where a frame is a day, less for a
	/// shorter frame, so that it glides as far in a day of the war (<see cref="CWikiVideoTiming.Glide"/>).
	/// </summary>
	public double Glide { get; set; } = CWikiVideoTiming.DayGlide;

	/// <summary>The places a label may be nudged to: so many steps each way, a step across and a step up in its capitals' height.</summary>
	private const int Reach = 7;

	private const double StepAcross = 0.6, StepUp = 0.4;

	/// <summary>The steps, nearest first.</summary>
	private static readonly (int I, int J)[] Steps = Enumerable.Range(-Reach, 2 * Reach + 1)
		.SelectMany(i => Enumerable.Range(-Reach, 2 * Reach + 1).Select(j => (I: i, J: j)))
		.OrderBy(s => s.I * StepAcross * s.I * StepAcross + s.J * StepUp * s.J * StepUp)
		.ThenBy(s => Math.Abs(s.I)).ThenBy(s => s.I).ThenBy(s => s.J)
		.ToArray();

	private readonly CWikiMapView _view;
	private readonly (double X, double Y, double W, double H) _legend;

	/// <summary>The last frame's figures: whose, where each was written, where its army stood and where it belonged.</summary>
	private readonly List<(int Side, int Enemy, double X, double Y, (double X, double Y) Army, (double X, double Y) Belongs)> _yesterday = new();

	/// <param name="legendLines">The legend's lines in the bottom left corner, and the most letters of one: kept clear.</param>
	public CWikiVideoLabels(CWikiMapView view, int legendLines = 0, int legendLetters = 0)
	{
		_view = view;
		// As the titles draw it on a picture 1,080 high: 44 from the corner, a line of 32, a swatch of 22 and 12 before the words.
		double per1080 = view.Height / 1080.0;
		double w = legendLines == 0 ? 0 : (44 + 22 + 12 + 13 * legendLetters + 16) * per1080;
		double h = legendLines == 0 ? 0 : (44 + 32 * legendLines + 12) * per1080;
		_legend = (view.X + w / 2, view.Y + h / 2, w, h);
	}

	/// <summary>A label's capitals, in map pixels, for an army of a million men: 1/<see cref="HeightShare"/> of the view's height.</summary>
	public int BaseHeight => Math.Max(6, _view.Height / HeightShare);

	/// <summary>An army's capitals: from 0.75 to 1.3 times <see cref="BaseHeight"/> as its men go from fewer to more than a million (the fifth root).</summary>
	public int HeightOf(long men) => (int)Math.Round(BaseHeight * Math.Clamp(Math.Pow(men / 1_000_000.0, 0.2), 0.75, 1.3));

	/// <summary>
	/// The box a figure takes, its capitals <paramref name="height"/> high: Liberation Sans Bold's digits 0.556 of its size and
	/// a comma 0.278, its capitals 0.7, so a digit 0.8 of a capital's height and a comma 0.4; and the dark edge and a gap round it.
	/// </summary>
	public static (double W, double H) SizeOf(string text, int height) =>
		(height * (0.8 * text.Count(char.IsDigit) + 0.4 * text.Count(c => !char.IsDigit(c)) + 0.7), height * 1.6);

	/// <summary>Two armies written as one: their men summed, at the middle weighted by their men, the larger's side and front.</summary>
	public static CWikiVideoArmy Merged(CWikiVideoArmy a, CWikiVideoArmy b)
	{
		CWikiVideoArmy larger = a.Men >= b.Men ? a : b;
		long men = a.Men + b.Men;
		double x = men == 0 ? larger.X : (a.X * a.Men + b.X * b.Men) / men, y = men == 0 ? larger.Y : (a.Y * a.Men + b.Y * b.Men) / men;
		return new CWikiVideoArmy(larger.Side, larger.Enemy, men, x, y, a.Stretches.Concat(b.Stretches).ToHashSet());
	}

	/// <summary>
	/// The day's labels: <paramref name="given"/> the armies to be written, <paramref name="stretchAt"/> the stretch of land at
	/// a map pixel (0 none), for keeping a nudged label on its own army's land; <paramref name="sideAt"/> the side whose land
	/// is at a map pixel - 0 the sea, -1 land of no side - so that a label nudged off its own land goes over the sea or its
	/// side's other land, never over another's. Without it, anywhere. With <paramref name="ground"/>, laid for the frame,
	/// each is written on its own land beside the front (<see cref="CWikiVideoGround"/>); without it, where its army stands.
	/// </summary>
	public List<CWikiMapLabel> Place(IEnumerable<CWikiVideoArmy> given, Func<int, int, int> stretchAt, Func<int, int, int>? sideAt = null,
		CWikiVideoGround? ground = null)
	{
		List<CWikiVideoArmy> armies = given.OrderByDescending(a => a.Men).ToList();
		// A garrison - an army facing no enemy, as the British in Ulster - near a larger one of its side also facing none,
		// their figures within a capital's height across or half again up: written with the nearest, not over its neighbour.
		// The smallest first, so that it goes to its own neighbour before that is merged elsewhere.
		for (int j = armies.Count - 1; j >= 0; j--)
		{
			if (armies[j].Enemy != 0)
			{
				continue;
			}
			(double X, double Y, double W, double H) b = Box(armies[j], armies[j].X, armies[j].Y);
			int into = -1;
			double nearest = double.MaxValue;
			for (int i = 0; i < armies.Count; i++)
			{
				if (i == j || armies[i].Side != armies[j].Side || armies[i].Enemy != 0 || armies[i].Men < armies[j].Men)
				{
					continue;
				}
				(double X, double Y, double W, double H) a = Box(armies[i], armies[i].X, armies[i].Y);
				int near = HeightOf(armies[i].Men);
				double d = Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
				if (Overlap((a.X, a.Y, a.W + 2 * near, a.H + 3 * near), b) && d < nearest)
				{
					into = i;
					nearest = d;
				}
			}
			if (into >= 0)
			{
				armies[into] = Merged(armies[into], armies[j]);
				armies.RemoveAt(j);
				armies = armies.OrderByDescending(a => a.Men).ToList();
				j = armies.Count;
			}
		}
		// Two of a side whose figures would cover each other where they stand: one army on the map.
		for (bool merged = true; merged;)
		{
			merged = false;
			for (int i = 0; i < armies.Count && !merged; i++)
			{
				for (int j = i + 1; j < armies.Count && !merged; j++)
				{
					if (armies[i].Side == armies[j].Side && Overlap(Box(armies[i], armies[i].X, armies[i].Y), Box(armies[j], armies[j].X, armies[j].Y)))
					{
						armies[i] = Merged(armies[i], armies[j]);
						armies.RemoveAt(j);
						merged = true;
					}
				}
			}
			if (merged)
			{
				armies = armies.OrderByDescending(a => a.Men).ToList();
			}
		}

		while (true)
		{
			if (armies.Count > MostLabels)
			{
				armies.RemoveRange(MostLabels, armies.Count - MostLabels);
			}
			var boxes = new List<(double X, double Y, double W, double H, int Army)>();
			if (_legend.W > 0)
			{
				boxes.Add((_legend.X, _legend.Y, _legend.W, _legend.H, -1));
			}
			if (Credited() is { W: > 0 } credit)
			{
				boxes.Add((credit.X, credit.Y, credit.W, credit.H, -1));
			}
			List<((double X, double Y) At, (double X, double Y) Belongs)> wanted = Glided(armies, ground, boxes);
			var written = new List<(int Army, double X, double Y)>();
			int from = -1, into = -1;
			for (int k = 0; k < armies.Count; k++)
			{
				CWikiVideoArmy army = armies[k];
				int height = HeightOf(army.Men);
				(double w, double t) = SizeOf(CWikiWords.Figure(army.Men), height);
				(double x0, double y0) = Inside(wanted[k].At.X, wanted[k].At.Y, w, t);
				// On its way to where it belongs, over whatever lies between, unless another is there: then beside it, clear of the
				// fronts, or at once where it belongs.
				(double X, double Y)? at = ground is null ? null
					: !boxes.Any(b => Overlap((b.X, b.Y, b.W, b.H), (x0, y0, w, t))) ? (x0, y0)
					: Free(x0, y0, w, t, height, boxes, (x, y) => ground.Open(army, x, y, w, t, height))
						?? Free(wanted[k].Belongs.X, wanted[k].Belongs.Y, w, t, height, boxes, (x, y) => ground.Open(army, x, y, w, t, height));
				at ??= Free(x0, y0, w, t, height, boxes,
					(x, y) => army.Stretches.Contains(stretchAt((int)Math.Round(x), (int)Math.Round(y))));
				if (at is null)
				{
					// No room on its own land: into an army of its side it would cover, else free nearby over the sea or its side's
					// other land, else left out.
					int blocker = boxes.FindIndex(b => b.Army >= 0 && armies[b.Army].Side == army.Side && Overlap((b.X, b.Y, b.W, b.H), (x0, y0, w, t)));
					if (blocker >= 0)
					{
						from = k;
						into = boxes[blocker].Army;
						break;
					}
					at = Free(x0, y0, w, t, height, boxes, sideAt is null ? null
						: (x, y) => sideAt((int)Math.Round(x), (int)Math.Round(y)) is var s && (s == 0 || s == army.Side));
					if (at is null)
					{
						continue;
					}
				}
				boxes.Add((at.Value.X, at.Value.Y, w, t, k));
				written.Add((k, at.Value.X, at.Value.Y));
			}
			if (from >= 0)
			{
				armies[into] = Merged(armies[into], armies[from]);
				armies.RemoveAt(from);
				armies = armies.OrderByDescending(a => a.Men).ToList();
				continue;
			}
			_yesterday.Clear();
			var labels = new List<CWikiMapLabel>();
			foreach ((int k, double x, double y) in written)
			{
				_yesterday.Add((armies[k].Side, armies[k].Enemy, x, y, (armies[k].X, armies[k].Y), wanted[k].Belongs));
				labels.Add(new CWikiMapLabel
				{
					At = CWikiMapPoint.At((int)Math.Round(x), (int)Math.Round(y)),
					Text = CWikiWords.Figure(armies[k].Men),
					Height = HeightOf(armies[k].Men),
				});
			}
			return labels;
		}
	}

	/// <summary>
	/// Where each army would be written, and where it belongs: gliding from the same army's place yesterday - of its side and
	/// front not yet taken, the one whose army stood nearest - to where it stands, or with <paramref name="ground"/> to its
	/// place there, clear of the <paramref name="boxes"/> and of the larger armies' places.
	/// </summary>
	private List<((double X, double Y) At, (double X, double Y) Belongs)> Glided(List<CWikiVideoArmy> armies, CWikiVideoGround? ground,
		List<(double X, double Y, double W, double H, int Army)> boxes)
	{
		var taken = new HashSet<int>();
		var kept = boxes.Select(b => (b.X, b.Y, b.W, b.H)).ToList();
		var wanted = new List<((double X, double Y) At, (double X, double Y) Belongs)>();
		foreach (CWikiVideoArmy army in armies)
		{
			double x = army.X, y = army.Y;
			int best = -1;
			double bestDistance = SameLabel;
			for (int i = 0; i < _yesterday.Count; i++)
			{
				if (!taken.Contains(i) && _yesterday[i].Side == army.Side && _yesterday[i].Enemy == army.Enemy)
				{
					// By where the army stood, which its figure may be written well away from; by the figure where it is not.
					(double ox, double oy) = ground is null ? (_yesterday[i].X, _yesterday[i].Y) : _yesterday[i].Army;
					double d = Math.Sqrt((ox - x) * (ox - x) + (oy - y) * (oy - y));
					if (d < bestDistance)
					{
						best = i;
						bestDistance = d;
					}
				}
			}
			if (ground is not null)
			{
				int height = HeightOf(army.Men);
				(double w, double t) = SizeOf(CWikiWords.Figure(army.Men), height);
				(double xLo, double xHi, double yLo, double yHi) = Room(w, t);
				if (ground.Place(army, best >= 0 ? _yesterday[best].Belongs : null, w, t, height, (px, py) => px >= xLo && px <= xHi && py >= yLo && py <= yHi
					&& !kept.Any(b => Overlap(b, (px, py, w, t)))) is { } place)
				{
					(x, y) = place;
					kept.Add((x, y, w, t));
				}
			}
			(double X, double Y) belongs = (x, y);
			if (best >= 0)
			{
				taken.Add(best);
				x = _yesterday[best].X + (x - _yesterday[best].X) * Glide;
				y = _yesterday[best].Y + (y - _yesterday[best].Y) * Glide;
			}
			wanted.Add(((x, y), belongs));
		}
		return wanted;
	}

	private (double X, double Y, double W, double H) Box(CWikiVideoArmy army, double x, double y)
	{
		(double w, double t) = SizeOf(CWikiWords.Figure(army.Men), HeightOf(army.Men));
		return (x, y, w, t);
	}

	private static bool Overlap((double X, double Y, double W, double H) a, (double X, double Y, double W, double H) b) =>
		Math.Abs(a.X - b.X) < (a.W + b.W) / 2 && Math.Abs(a.Y - b.Y) < (a.H + b.H) / 2;

	/// <summary>
	/// Whether a point, in map pixels with y counting north, is clear of what the figures are kept off: in the room a
	/// figure's middle has - off the view's edges, the top's band and a letterboxed film's bands - and off the legend's and
	/// the credit's corners. The armies' men lettered onto their land are kept off the same (<see cref="CWikiVideoLetters"/>).
	/// </summary>
	public bool Clear(double x, double y)
	{
		(double xLo, double xHi, double yLo, double yHi) = Room(0, 0);
		if (x < xLo || x > xHi || y < yLo || y > yHi)
		{
			return false;
		}
		if (_legend.W > 0 && Overlap(_legend, (x, y, 0, 0)))
		{
			return false;
		}
		return !(Credited() is { W: > 0 } credit && Overlap(credit, (x, y, 0, 0)));
	}

	/// <summary>
	/// The room a label's middle has: off the view's edges, below the top's band where the date and the caption are, and on
	/// the map between a letterboxed film's bands, a hundredth of the view clear of each.
	/// </summary>
	private (double XLo, double XHi, double YLo, double YHi) Room(double w, double t) =>
		(_view.X + 0.02 * _view.Width + w / 2, _view.X + 0.98 * _view.Width - w / 2,
			_view.Y + Math.Max(0.04, Bands.Bottom > 0 ? Bands.Bottom + 0.01 : 0) * _view.Height + t / 2,
			_view.Y + (1 - Math.Max(TopBand, Bands.Top > 0 ? Bands.Top + 0.01 : 0)) * _view.Height - t / 2);

	/// <summary>A letterboxed film's bands (<see cref="CWikiVideoBands"/>): no figure is written on them.</summary>
	public CWikiVideoBands Bands { get; set; }

	/// <summary>A place brought into the room; to its middle where the label is larger than the room.</summary>
	private (double X, double Y) Inside(double x, double y, double w, double t)
	{
		(double xLo, double xHi, double yLo, double yHi) = Room(w, t);
		return (xLo <= xHi ? Math.Clamp(x, xLo, xHi) : (xLo + xHi) / 2, yLo <= yHi ? Math.Clamp(y, yLo, yHi) : (yLo + yHi) / 2);
	}

	/// <summary>The nearest place to a label's own that covers no other and is in the room - and where <paramref name="ok"/> is given, that it says yes to.</summary>
	private (double X, double Y)? Free(double x0, double y0, double w, double t, int height,
		List<(double X, double Y, double W, double H, int Army)> boxes, Func<double, double, bool>? ok)
	{
		(double xLo, double xHi, double yLo, double yHi) = Room(w, t);
		foreach ((int i, int j) in Steps)
		{
			double x = x0 + i * StepAcross * height, y = y0 + j * StepUp * height;
			if ((i != 0 || j != 0) && (x < xLo || x > xHi || y < yLo || y > yHi))
			{
				continue;
			}
			if (boxes.Any(b => Overlap((b.X, b.Y, b.W, b.H), (x, y, w, t))) || (ok is not null && !ok(x, y)))
			{
				continue;
			}
			return (x, y);
		}
		return null;
	}

	/// <summary>
	/// The view's height over a million men's capitals: 38 in a video; a page's map, a smaller picture, writes its figures a
	/// little larger (<c>wiki.md</c>, section 5a).
	/// </summary>
	public int HeightShare { get; init; } = 38;

	/// <summary>The share of the view at its top kept clear of labels: a video's date and caption, 16%; a page's map has neither.</summary>
	public double TopBand { get; init; } = 0.16;

	/// <summary>
	/// The credit's corner at the bottom right, on a picture 1,080 high (<see cref="CWikiVideoCredit.Corner"/>): kept clear as
	/// the legend's is. Nothing where none is written.
	/// </summary>
	public (double W, double H) CreditCorner { get; set; }

	/// <summary>The credit's corner in map pixels, y counting north: its box's middle and size.</summary>
	private (double X, double Y, double W, double H) Credited()
	{
		double per1080 = _view.Height / 1080.0;
		double w = CreditCorner.W * per1080, h = CreditCorner.H * per1080;
		return (_view.X + _view.Width - w / 2, _view.Y + h / 2, w, h);
	}
}
