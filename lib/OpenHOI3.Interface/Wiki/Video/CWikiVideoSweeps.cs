using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// The borders of a video of the war moving (<c>docs/mechanics/video.md</c>, section 4, <i>Borders that move</i>): every
/// change of hands of land in view drawn as a sweep - the taker's colour crossing the province from the side it came
/// from, over the hours its divisions marched in, so that the front visibly advances; no fade. Planned once a film
/// (<see cref="Plan"/>, <see cref="FromRecord"/>), then walked forward with the frames (<see cref="At"/>): the sweeps
/// under way at an hour, each one's level, and the view's raster of which sweep each texel turns with and its field, as
/// the picture's shader reads them.
/// </summary>
public sealed class CWikiVideoSweeps
{
	/// <summary>The shortest window a sweep is given, in hours, however short the film's frames (<see cref="LeastWindow"/>).</summary>
	public const double LeastHours = 6;

	/// <summary>The fewest frames a sweep's window spans (<see cref="LeastWindow"/>), so that none is a snap.</summary>
	public const int LeastFrames = 3;

	/// <summary>
	/// The shortest window a sweep is given in a film of frames so many hours apart: <see cref="LeastFrames"/> frames' hours,
	/// at least <see cref="LeastHours"/> - so that every sweep is drawn part of the way in two frames at the least, never
	/// begun and ended between two: 19.2 hours at 8 days a second and 30 frames, 6 at a frame of two hours or less.
	/// </summary>
	public static double LeastWindow(double hoursPerFrame) => Math.Max(LeastHours, LeastFrames * hoursPerFrame);

	/// <summary>A handover's window after the change: a day for one province, a day more for each tenfold of a region's provinces, at most three.</summary>
	public static double HandoverHours(int provinces) => Math.Min(72, 24 * (1 + Math.Log10(Math.Max(1, provinces))));

	/// <summary>The longest a handover's window is in a film of frames so many hours apart: three days, or the least window where that is longer.</summary>
	public static double LongestHandover(double hoursPerFrame) => Math.Max(72, LeastWindow(hoursPerFrame));

	/// <summary>The most sweeps a picture can number at once (<see cref="Slots"/>): two bytes a texel.</summary>
	public const int MostSlots = 0xFFFF;

	private readonly List<CWikiVideoSweep> _sweeps;
	private readonly Dictionary<int, CWikiVideoSweep> _activeOf = new();
	private readonly List<CWikiVideoSweep> _active = new();
	private int _next;

	/// <summary>The sweeps in the order of the record's hours, and how many of them the holders walked to have reached.</summary>
	private readonly List<CWikiVideoSweep> _byHour;
	private int _nextByHour;

	/// <summary>
	/// Each province's sweeps not yet begun whose change the holders walked to already show (<see cref="At"/>), the earliest
	/// first: until the first begins the province is drawn as its holder before it (<see cref="Before"/>).
	/// </summary>
	private readonly Dictionary<int, List<CWikiVideoSweep>> _waiting = new();

	/// <summary>The rectangles of the raster written since they were last taken (<see cref="TakeChanged"/>).</summary>
	private readonly List<(int X0, int Y0, int X1, int Y1)> _changed = new();

	/// <summary>The shortest window a sweep was given (<see cref="LeastWindow"/>).</summary>
	public double Least { get; private init; } = LeastHours;

	/// <summary>
	/// The numbers the raster and the levels use (<see cref="CWikiVideoSweep.Slot"/>): as many as the most sweeps under way
	/// at once, as a sweep takes the lowest no sweep under way has and gives it back as it ends.
	/// </summary>
	public int Slots { get; }

	/// <summary>The view's raster the sweeps' texels index.</summary>
	public CWikiMapRaster Raster { get; }

	/// <summary>Every sweep of the film, in the order they begin, numbered from 1.</summary>
	public IReadOnlyList<CWikiVideoSweep> All => _sweeps;

	/// <summary>Those under way at the hour last walked to.</summary>
	public IReadOnlyList<CWikiVideoSweep> Active => _active;

	/// <summary>The hour last walked to.</summary>
	public double Hour { get; private set; } = double.NegativeInfinity;

	/// <summary>
	/// Each texel's sweep under way, by its slot (<see cref="CWikiVideoSweep.Slot"/>), 0 for none: its province's, else the
	/// ring's of one beside it - the longest under way where two rings meet. Written as a sweep begins and given up as it
	/// ends, the rings of those still under way written again.
	/// </summary>
	public int[] SweepAt { get; }

	/// <summary>Each texel's field in the sweep it turns with (<see cref="SweepAt"/>).</summary>
	public float[] Field { get; }

	/// <summary>Each slot's level at the hour walked to: its sweep's, 0 to 1, while one is under way in it; -1 while none is.</summary>
	public float[] Levels { get; }

	/// <summary>Whether <see cref="SweepAt"/> and <see cref="Field"/> were written in the last walk: a sweep begun or ended.</summary>
	public bool RasterChanged { get; private set; }

	/// <summary>How long the planning took, fields and all, in milliseconds.</summary>
	public long PlannedIn { get; internal set; }

	private CWikiVideoSweeps(CWikiMapRaster raster, List<CWikiVideoSweep> sweeps, int slots)
	{
		Raster = raster;
		_sweeps = sweeps;
		Slots = slots;
		SweepAt = new int[raster.Ids.Length];
		Field = new float[raster.Ids.Length];
		Levels = new float[slots + 1];
		Array.Fill(Levels, -1f);
		_byHour = sweeps.OrderBy(s => s.Hour).ThenBy(s => s.Number).ToList();
	}

	/// <summary>
	/// The rectangles of the raster - first column and row, last column and row - whose texels were written since this was
	/// last asked, the sweeps begun and ended meanwhile: what a picture of the raster sends again.
	/// </summary>
	public List<(int X0, int Y0, int X1, int Y1)> TakeChanged()
	{
		var changed = new List<(int, int, int, int)>(_changed);
		_changed.Clear();
		return changed;
	}

	/// <summary>
	/// The sweeps of some changes of hands, in the order the record tells them (<paramref name="changes"/>), over a view's
	/// raster. Each land province in view that changes hands:
	/// <list type="bullet">
	/// <item>taken by divisions arriving as it changes (<see cref="CWikiVideoSweepWorld.Takers"/>): swept from the hour the
	/// first of them set out to the change, from its texels next to the provinces they came from - the sea's for a landing -
	/// else next to the taker's side's land, else from its middle;</item>
	/// <item>changing with none arriving - a peace, an annexation, a province left: swept after the change, those of one
	/// hour and one taker that meet as one region, from the region's texels next to the taker's side's land, else its middle,
	/// over <see cref="HandoverHours"/>.</item>
	/// </list>
	/// A province's sweeps never overlap: a newer one starts no earlier than the older ends, so nothing snaps; and each is
	/// at least <see cref="LeastWindow"/> long for frames <paramref name="hoursPerFrame"/> apart - <see cref="LeastHours"/>
	/// where that is not given.
	/// </summary>
	public static CWikiVideoSweeps Plan(CWikiMapRaster raster, CWikiVideoSweepWorld world,
		IReadOnlyList<(long Hour, int Province, string From, string To)> changes, double hoursPerFrame = 0)
	{
		var clock = System.Diagnostics.Stopwatch.StartNew();
		double least = LeastWindow(hoursPerFrame);
		int w = raster.Width, h = raster.Height;
		int[] ids = raster.Ids;
		var texelsOf = new Dictionary<int, List<int>>();
		for (int i = 0; i < ids.Length; i++)
		{
			int id = ids[i];
			if (id > 0 && !world.IsSea(id))
			{
				if (!texelsOf.TryGetValue(id, out List<int>? list))
				{
					texelsOf[id] = list = new List<int>();
				}
				list.Add(i);
			}
		}
		var held = new Dictionary<int, string>();
		string Held(int id) => held.TryGetValue(id, out string? tag) ? tag : world.HeldBefore(id);

		// The texels of some provinces next to (four ways) a texel the rule takes.
		List<int> Next(IEnumerable<int> texels, Func<int, bool> takes)
		{
			var seeds = new List<int>();
			foreach (int t in texels)
			{
				int x = t % w, y = t / w;
				if (x > 0 && takes(ids[t - 1]) || x + 1 < w && takes(ids[t + 1]) || y > 0 && takes(ids[t - w]) || y + 1 < h && takes(ids[t + w]))
				{
					seeds.Add(t);
				}
			}
			return seeds;
		}
		int Middle(IReadOnlyList<int> texels, IEnumerable<int> provinces)
		{
			float px = 0, py = 0;
			int n = 0;
			foreach (int p in provinces)
			{
				(float x, float y) = world.Position(p);
				px += x;
				py += y;
				n++;
			}
			px /= Math.Max(1, n);
			py /= Math.Max(1, n);
			int best = texels[0];
			float nearest = float.MaxValue;
			foreach (int t in texels)
			{
				float dx = t % w + 0.5f - px, dy = t / w + 0.5f - py, d = dx * dx + dy * dy;
				if (d < nearest)
				{
					nearest = d;
					best = t;
				}
			}
			return best;
		}
		CWikiVideoSweep Made(int[] provinces, string[] before, string after, long hour, double start, double end, EWikiVideoSweepSeeds kind, List<int> texels, List<int> seeds)
		{
			float[] field = CWikiVideoSweepField.Of(texels, seeds, w);
			(int[] ring, float[] ringField) = CWikiVideoSweepField.Ring(texels, field, w, h);
			return new CWikiVideoSweep
			{
				Provinces = provinces, Before = before, After = after, Hour = hour, Start = start, End = end, Seeds = kind,
				Texels = texels.ToArray(), Field = field, RingTexels = ring, RingField = ringField,
				Box = CWikiVideoSweepField.Box(texels.Concat(ring), w),
			};
		}

		var sweeps = new List<CWikiVideoSweep>();
		for (int row = 0; row < changes.Count;)
		{
			long hour = changes[row].Hour;
			int end = row;
			while (end < changes.Count && changes[end].Hour == hour)
			{
				end++;
			}
			// Those handed over this hour, by taker.
			var handed = new Dictionary<string, List<(int Province, string From)>>(StringComparer.Ordinal);
			for (int i = row; i < end; i++)
			{
				(_, int p, string from, string to) = changes[i];
				if (!texelsOf.TryGetValue(p, out List<int>? texels) || from == to)
				{
					continue;
				}
				IReadOnlyList<(int Origin, long SetOut)> takers = world.Takers(hour, p);
				if (takers.Count == 0)
				{
					if (!handed.TryGetValue(to, out var list))
					{
						handed[to] = list = new List<(int, string)>();
					}
					list.Add((p, from));
					continue;
				}
				var origins = new HashSet<int>(takers.Select(t => t.Origin));
				double start = Math.Min(takers.Min(t => t.SetOut), hour - least);
				List<int> seeds = Next(texels, origins.Contains);
				var kind = EWikiVideoSweepSeeds.Origin;
				if (seeds.Count == 0)
				{
					seeds = Next(texels, q => q != p && q > 0 && !world.IsSea(q) && world.Allied(hour, Held(q), to));
					kind = EWikiVideoSweepSeeds.TakerLand;
				}
				if (seeds.Count == 0)
				{
					seeds.Add(Middle(texels, new[] { p }));
					kind = EWikiVideoSweepSeeds.Middle;
				}
				sweeps.Add(Made(new[] { p }, new[] { from }, to, hour, start, hour, kind, texels, seeds));
			}
			// Each taker's handed-over provinces that meet, one region swept from the taker's land about it.
			foreach ((string to, List<(int Province, string From)> list) in handed)
			{
				var left = list.ToDictionary(e => e.Province, e => e.From);
				foreach ((int first, _) in list)
				{
					if (!left.ContainsKey(first))
					{
						continue;
					}
					var region = new List<int>();
					var queue = new Queue<int>();
					queue.Enqueue(first);
					var before = new List<string>();
					before.Add(left[first]);
					left.Remove(first);
					while (queue.Count > 0)
					{
						int p = queue.Dequeue();
						region.Add(p);
						foreach (int q in world.Neighbours(p))
						{
							if (left.Remove(q, out string? from))
							{
								before.Add(from);
								queue.Enqueue(q);
							}
						}
					}
					var inRegion = new HashSet<int>(region);
					var texels = new List<int>();
					foreach (int p in region)
					{
						texels.AddRange(texelsOf[p]);
					}
					List<int> seeds = Next(texels, q => q > 0 && !inRegion.Contains(q) && !world.IsSea(q) && world.Allied(hour, Held(q), to));
					var kind = EWikiVideoSweepSeeds.Handover;
					if (seeds.Count == 0)
					{
						seeds.Add(Middle(texels, region));
					}
					sweeps.Add(Made(region.ToArray(), before.ToArray(), to, hour, hour, hour + HandoverHours(region.Count), kind, texels, seeds));
				}
			}
			for (int i = row; i < end; i++)
			{
				held[changes[i].Province] = changes[i].To;
			}
			row = end;
		}

		// A province's sweeps one after another: a newer one starts as the older ends at the earliest.
		var lastEnd = new Dictionary<int, double>();
		foreach (CWikiVideoSweep sweep in sweeps)
		{
			double start = sweep.Start;
			foreach (int p in sweep.Provinces)
			{
				if (lastEnd.TryGetValue(p, out double ended))
				{
					start = Math.Max(start, ended);
				}
			}
			sweep.Start = start;
			sweep.End = Math.Max(sweep.End, start + least);
			foreach (int p in sweep.Provinces)
			{
				lastEnd[p] = sweep.End;
			}
		}
		List<CWikiVideoSweep> ordered = sweeps.OrderBy(s => s.Start).ThenBy(s => s.Hour).ToList();
		// Numbered in the order they begin; and each given the lowest slot no sweep under way has as it begins - one that
		// ends as it begins gives its slot up first, as the walk lets the ended go before it writes the begun.
		var busy = new PriorityQueue<int, double>();
		var free = new PriorityQueue<int, int>();
		int slots = 0;
		for (int i = 0; i < ordered.Count; i++)
		{
			CWikiVideoSweep sweep = ordered[i];
			sweep.Number = i + 1;
			while (busy.TryPeek(out int given, out double ends) && ends <= sweep.Start)
			{
				busy.Dequeue();
				free.Enqueue(given, given);
			}
			sweep.Slot = free.TryDequeue(out int slot, out _) ? slot : ++slots;
			busy.Enqueue(sweep.Slot, sweep.End);
		}
		return new CWikiVideoSweeps(raster, ordered, slots) { PlannedIn = clock.ElapsedMilliseconds, Least = least };
	}

	/// <summary>
	/// The sweeps of a film from <paramref name="from"/> to <paramref name="to"/> over a view, from the record: its changes of
	/// controller of land in view - from a sweep's longest window before the first hour to a march's after the last, so that
	/// one under way as the film begins or ends is drawn so - and for each, the divisions arriving in it at that hour or the
	/// one before, the province each came from, and the hour each set out - its counter's leg's
	/// (<paramref name="motion"/>, <see cref="CWikiVideoLeg.SetOut"/>), so that a province turns as the counter that takes
	/// it arrives; for a leg the motion does not keep, by its rule (<see cref="CWikiVideoMotion.SetOutOf"/>):
	/// <c>unit_set_out</c>'s heading into the province where the record keeps it, else the arrival before where the march went
	/// straight on, else the later of that arrival and <see cref="CWikiVideoMotion.EstimateHours"/> before this one. Each
	/// window at least <see cref="LeastWindow"/> for frames <paramref name="hoursPerFrame"/> apart.
	/// </summary>
	public static CWikiVideoSweeps FromRecord(CWikiRecord r, CMap map, CWikiMapRaster raster, long from, long to, CWikiVideoMotion? motion = null,
		double hoursPerFrame = 0)
	{
		static CWikiVideoLeg? Leg(IReadOnlyList<CWikiVideoLeg> legs, long arrival, int into)
		{
			foreach (CWikiVideoLeg leg in legs)
			{
				if (leg.Arrival == arrival && leg.To == into)
				{
					return leg;
				}
			}
			return null;
		}
		CWikiMapView view = raster.View;
		// A film of long frames lengthens the windows (LeastWindow): a handover's after its change, a march's before.
		long longest = (long)Math.Ceiling(LongestHandover(hoursPerFrame));
		long first = from - longest - 1,
			last = Math.Min(to + Math.Max(CWikiVideoMotion.EstimateHours, (long)Math.Ceiling(LeastWindow(hoursPerFrame))), r.State.TotalHours);
		CPlaythroughTable control = r.T("province_controller");
		int cProvince = CWikiRecord.C(control, "province"), cFrom = CWikiRecord.C(control, "from"), cTo = CWikiRecord.C(control, "to");
		var inView = new HashSet<int>(raster.Provinces);
		// Who held each province just before the first change taken: the game's controller now, every later change undone.
		var heldBefore = new string[map.ProvinceCount];
		for (int id = 1; id < heldBefore.Length && id < r.State.Provinces.Count; id++)
		{
			heldBefore[id] = r.State.Province(id).Controller?.Value ?? "";
		}
		int firstRow = control.FirstAtOrAfter(first);
		for (int row = control.Count - 1; row >= firstRow; row--)
		{
			int p = control[row, cProvince];
			if (p > 0 && p < heldBefore.Length)
			{
				heldBefore[p] = r.Text(control[row, cFrom]);
			}
		}
		var changes = new List<(long, int, string, string)>();
		for (int row = firstRow; row < control.Count && control.Hours[row] <= last; row++)
		{
			int p = control[row, cProvince];
			if (p > 0 && p < map.ProvinceCount && !map.IsSea(p) && inView.Contains(p))
			{
				changes.Add((control.Hours[row], p, r.Text(control[row, cFrom]), r.Text(control[row, cTo])));
			}
		}

		// The arrivals of the hours changes were made in, by hour and province.
		CPlaythroughTable moved = r.T("unit_moved"), created = r.T("unit_created");
		int mUnit = CWikiRecord.C(moved, "unit"), mProvince = CWikiRecord.C(moved, "province");
		int kUnit = CWikiRecord.C(created, "unit"), kProvince = CWikiRecord.C(created, "province");
		var changed = new HashSet<(long, int)>(changes.Select(c => (c.Item1, c.Item2)));
		var arrivals = new Dictionary<(long, int), List<int>>();
		(int movedFirst, int movedEnd) = moved.Between(first - 1, last + 1);
		for (int row = movedFirst; row < movedEnd; row++)
		{
			long hour = moved.Hours[row];
			int p = moved[row, mProvince];
			// An arrival the hour of a change, or the hour before it.
			if (changed.Contains((hour, p)) || changed.Contains((hour + 1, p)))
			{
				if (!arrivals.TryGetValue((hour, p), out List<int>? rows))
				{
					arrivals[(hour, p)] = rows = new List<int>();
				}
				rows.Add(row);
			}
		}
		CPlaythroughTable? setOut = r.Record.TableNamed("unit_set_out");
		long setOutSince = setOut is { Count: > 0 } ? setOut.Hours[0] : long.MaxValue;
		IReadOnlyList<(int, long)> Takers(long hour, int p)
		{
			var takers = new List<(int, long)>();
			foreach (long at in new[] { hour, hour - 1 })
			{
				if (!arrivals.TryGetValue((at, p), out List<int>? rows))
				{
					continue;
				}
				foreach (int row in rows)
				{
					int unit = moved[row, mUnit];
					// Where it came from and when it got there: its arrival before, else its making.
					List<int> before = moved.Where(mUnit, unit, toHour: at);
					int origin;
					long reached;
					int lastBefore = before.Count > 0 ? before[^1] : -1;
					if (lastBefore >= 0 && lastBefore < row)
					{
						origin = moved[lastBefore, mProvince];
						reached = moved.Hours[lastBefore];
					}
					else if (created.Where(kUnit, unit) is { Count: > 0 } made)
					{
						origin = created[made[0], kProvince];
						reached = created.Hours[made[0]];
					}
					else
					{
						continue;
					}
					// The leg its counter is drawn along, so that the province turns as the counter arrives; one the motion keeps
					// not - arriving before the film - set out by the same rule.
					long setOff;
					if (motion?.LegsOf(unit) is { } legs && Leg(legs, at, p) is { } leg)
					{
						setOff = leg.SetOut;
					}
					else
					{
						List<(long, int)>? headings = null;
						if (setOut is not null)
						{
							headings = new List<(long, int)>();
							foreach (int heading in setOut.Where(CWikiRecord.C(setOut, "unit"), unit, reached, at))
							{
								headings.Add((setOut.Hours[heading], setOut[heading, CWikiRecord.C(setOut, "province")]));
							}
						}
						setOff = CWikiVideoMotion.SetOutOf(headings, p, reached, at, setOutSince).SetOut;
					}
					if (origin != p)
					{
						takers.Add((origin, setOff));
					}
				}
			}
			return takers;
		}

		var sides = new CWikiVideoSides(r, first - 1);
		var world = new CWikiVideoSweepWorld
		{
			IsSea = map.IsSea,
			Neighbours = id => id > 0 && id < map.ProvinceCount ? map.Neighbours[id] : Array.Empty<int>(),
			Position = id =>
			{
				CMapPosition at = map.Positions[id];
				return (at.X - view.X + 0.5f, view.Y + view.Height - 1 - at.Y + 0.5f);
			},
			HeldBefore = id => id > 0 && id < heldBefore.Length ? heldBefore[id] ?? "" : "",
			Allied = (hour, a, b) =>
			{
				if (a.Length == 0 || b.Length == 0)
				{
					return false;
				}
				if (a == b)
				{
					return true;
				}
				if (hour > sides.Hour)
				{
					sides.AdvanceTo(hour);
				}
				int side = sides.SideOf(a);
				return side > 0 && side != sides.Others && side == sides.SideOf(b);
			},
			Takers = Takers,
		};
		return Plan(raster, world, changes, hoursPerFrame);
	}

	/// <summary>
	/// Walks to an hour, later than the last: the sweeps ended by then let go, those begun written into the raster - their
	/// texels, and their rings where no sweep under way has them - and each one's level set. <paramref name="known"/> is
	/// the hour the holders drawn with it are walked to, the frame's whole hour - by default <paramref name="hour"/>: a
	/// sweep whose change is told by then but which has not begun - a handover's begins at its change, which a frame's
	/// moment may fall up to an hour before; a region's waits for the last of its provinces' sweeps before - keeps the
	/// province its holder's before it (<see cref="Before"/>) until it begins, so that no province shows its taker before
	/// its sweep and then turns back.
	/// </summary>
	public void At(double hour, double? known = null)
	{
		Hour = hour;
		RasterChanged = false;
		for (int i = _active.Count - 1; i >= 0; i--)
		{
			CWikiVideoSweep sweep = _active[i];
			if (sweep.End <= hour)
			{
				_active.RemoveAt(i);
				Levels[sweep.Slot] = -1;
				foreach (int p in sweep.Provinces)
				{
					if (_activeOf.TryGetValue(p, out CWikiVideoSweep? of) && of == sweep)
					{
						_activeOf.Remove(p);
					}
				}
				// Its texels and ring given up, so that a sweep still under way beside it takes its ring back there.
				foreach (int[] texels in new[] { sweep.Texels, sweep.RingTexels })
				{
					foreach (int t in texels)
					{
						if (SweepAt[t] == sweep.Slot)
						{
							SweepAt[t] = 0;
						}
					}
				}
				_changed.Add(sweep.Box);
				RasterChanged = true;
			}
		}
		for (; _next < _sweeps.Count && _sweeps[_next].Start <= hour; _next++)
		{
			CWikiVideoSweep sweep = _sweeps[_next];
			StopWaiting(sweep);
			if (sweep.End <= hour)
			{
				continue;
			}
			_active.Add(sweep);
			Levels[sweep.Slot] = (float)sweep.Level(hour);
			foreach (int p in sweep.Provinces)
			{
				_activeOf[p] = sweep;
			}
			for (int i = 0; i < sweep.Texels.Length; i++)
			{
				SweepAt[sweep.Texels[i]] = sweep.Slot;
				Field[sweep.Texels[i]] = sweep.Field[i];
			}
			_changed.Add(sweep.Box);
			RasterChanged = true;
		}
		// Those whose change the holders show by now that have not begun: their provinces kept as they were until they do.
		double told = known ?? hour;
		for (; _nextByHour < _byHour.Count && _byHour[_nextByHour].Hour <= told; _nextByHour++)
		{
			CWikiVideoSweep sweep = _byHour[_nextByHour];
			if (sweep.Number - 1 < _next)
			{
				continue;
			}
			foreach (int p in sweep.Provinces)
			{
				if (!_waiting.TryGetValue(p, out List<CWikiVideoSweep>? list))
				{
					_waiting[p] = list = new List<CWikiVideoSweep>();
				}
				list.Add(sweep);
			}
		}
		if (RasterChanged)
		{
			// The rings where no sweep under way has the texel, the longest under way first.
			foreach (CWikiVideoSweep sweep in _active)
			{
				for (int i = 0; i < sweep.RingTexels.Length; i++)
				{
					int t = sweep.RingTexels[i];
					if (SweepAt[t] == 0 || Levels[SweepAt[t]] < 0)
					{
						SweepAt[t] = sweep.Slot;
						Field[t] = sweep.RingField[i];
					}
				}
			}
		}
		foreach (CWikiVideoSweep sweep in _active)
		{
			Levels[sweep.Slot] = (float)sweep.Level(hour);
		}
	}

	/// <summary>A sweep begun - or passed, ended before the hour walked to - no longer keeps its provinces waiting.</summary>
	private void StopWaiting(CWikiVideoSweep sweep)
	{
		if (_waiting.Count == 0)
		{
			return;
		}
		foreach (int p in sweep.Provinces)
		{
			if (_waiting.TryGetValue(p, out List<CWikiVideoSweep>? list) && list.Remove(sweep) && list.Count == 0)
			{
				_waiting.Remove(p);
			}
		}
	}

	/// <summary>The provinces kept their holder's before a sweep not yet begun at the hour walked to (<see cref="Before"/>).</summary>
	public int Waiting => _waiting.Count;

	/// <summary>The sweep under way of a province, or null.</summary>
	public CWikiVideoSweep? Of(int province) => _activeOf.TryGetValue(province, out CWikiVideoSweep? sweep) ? sweep : null;

	/// <summary>
	/// A province's holder as it is drawn before its sweep: the sweep under way's holder before it; where none is, the
	/// holder before the first sweep not yet begun whose change the holders walked to already show (<see cref="At"/>);
	/// else null, the holders walked to.
	/// </summary>
	public string? Before(int province) => Of(province)?.BeforeOf(province)
		?? (_waiting.TryGetValue(province, out List<CWikiVideoSweep>? waiting) ? waiting[0].BeforeOf(province) : null);

	/// <summary>A province's taker in the sweep under way, or null where none is.</summary>
	public string? After(int province) => Of(province)?.After;

	/// <summary>
	/// The field of the sweep under way in a slot (<see cref="CWikiVideoSweep.Slot"/>) at a point of the view, in texels
	/// from its north-western corner: bilinear between the texel middles about it, only those turning with the sweep
	/// counted - as the picture's shader reads it; 1 where none about it is.
	/// </summary>
	public float FieldAt(Vector2 at, int slot)
	{
		int number = slot;
		int w = Raster.Width, h = Raster.Height;
		float px = at.X - 0.5f, py = at.Y - 0.5f;
		int x0 = (int)MathF.Floor(px), y0 = (int)MathF.Floor(py);
		float fx = px - x0, fy = py - y0;
		float sum = 0, weight = 0;
		for (int j = 0; j < 2; j++)
		{
			for (int i = 0; i < 2; i++)
			{
				int x = x0 + i, y = y0 + j;
				if (x < 0 || y < 0 || x >= w || y >= h || SweepAt[y * w + x] != number)
				{
					continue;
				}
				float wt = (i == 0 ? 1 - fx : fx) * (j == 0 ? 1 - fy : fy);
				sum += Field[y * w + x] * wt;
				weight += wt;
			}
		}
		if (weight > 1e-6f)
		{
			return sum / weight;
		}
		int cx = Math.Clamp((int)MathF.Floor(at.X), 0, w - 1), cy = Math.Clamp((int)MathF.Floor(at.Y), 0, h - 1);
		return SweepAt[cy * w + cx] == number ? Field[cy * w + cx] : 1;
	}

	/// <summary>
	/// How far a point of a province is past its sweep's edge: the level less the field there, turned where it is nought or
	/// more; null where the province sweeps not.
	/// </summary>
	public float? Margin(int province, Vector2 at) =>
		Of(province) is { } sweep ? Levels[sweep.Slot] - FieldAt(at, sweep.Slot) : null;
}
