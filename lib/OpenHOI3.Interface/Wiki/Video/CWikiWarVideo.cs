using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// A video of the war, a frame every so many hours of it (<c>docs/mechanics/video.md</c>; <see cref="CWikiVideoTiming"/>):
/// the scene - a view of the map, its sides the factions and the others at war, each holder's colour - and, walked forward
/// a frame at a time, each frame's moment: every province's holder at the frame's hour and its side (exact, <c>province_controller</c> and <see cref="CWikiVideoSides"/>), the front
/// stressed where enemies' land meets, each army's men written large over its land (a visualisation figure,
/// <see cref="CWikiVideoArmies"/>) - or the divisions' counters, or nothing (<see cref="Overlay"/>) - and the caption the
/// record's events give; the land coloured in the mode chosen (<see cref="Mode"/>), the factions' by default. Read from the
/// record and the map alone; the game is never changed or run.
/// </summary>
public sealed class CWikiWarVideo
{
	/// <summary>An army of fewer men is not written on the map.</summary>
	public const long LeastMen = 30_000;

	/// <summary>An army facing no enemy - at peace, or on land no enemy's meets - is written from this many men.</summary>
	public const long LeastMenAway = 250_000;

	/// <summary>
	/// How much of a holder's own colour a side's land lets through - little, so that a side reads as one colour - and how far
	/// the land of no side is faded toward the paper, so that the neutrals stay quiet (<see cref="CWikiMapScene.FactionTint"/>).
	/// </summary>
	public const double FactionTint = 0.05, NeutralFade = 0.86;

	/// <summary>The most days a caption may come after its event; one waiting longer is dropped.</summary>
	public const int MostLate = 10;

	/// <summary>
	/// The captions' kinds' weights, so that a kind outweighs the one below it whatever the countries' sizes
	/// (<see cref="Weight"/>): a surrender, a war declared, countries joining a war, a capital taken, an annexation or a
	/// faction joined or left, an encirclement of ten divisions or more and one of fewer.
	/// </summary>
	private const double Surrendered = 8, Declared = 7, Joined = 5, CapitalTaken = 4, Annexed = 4, FactionChanged = 4,
		LargePocket = 4.5, Pocket = 3;

	private readonly CWikiRecord _r;
	private readonly CWikiWords _w;
	private readonly CMap _map;
	private readonly CWikiVideoSides _sides;
	private readonly CWikiVideoArmies _armies;
	private readonly CWikiVideoCaptioner _captioner;
	private readonly string[] _holder;
	private readonly Dictionary<string, int> _held = new(StringComparer.Ordinal);
	private readonly List<int> _inView;
	private readonly HashSet<int> _inViewSet;
	private readonly Dictionary<int, string> _capitals = new();
	private readonly Dictionary<int, (string Attacker, string Defender)> _warLeads = new();
	private readonly CPlaythroughTable _controller;
	private readonly int _cProvince, _cFrom, _cTo;
	private int _controllerRow;
	private long _hour;
	private int _frame;
	private readonly CWikiVideoLabels _placer;

	public CWikiMapScene Scene { get; }

	/// <summary>How the land is coloured (<see cref="CWikiVideoPlan.Shading"/>): the factions' by default.</summary>
	public EWikiMapMode Mode { get; }

	/// <summary>What is drawn over the land (<see cref="CWikiVideoPlan.Overlay"/>): the armies' men by default.</summary>
	public EWikiVideoOverlay Overlay { get; }

	/// <summary>
	/// The legend in the bottom left corner, as a Wiki map's in <see cref="Mode"/> (<see cref="CWikiMapScene.LegendIn"/>): in the
	/// factions' a swatch and a name for each side and for the neutral; in the political and the mixed none, as no shade
	/// there is a side's.
	/// </summary>
	public IReadOnlyList<(CWikiMapShade Shade, string Label)> Legend { get; }

	/// <summary>The last frame's armies large enough to be written and in view, before they are placed: merged, nudged or left out.</summary>
	public IReadOnlyList<CWikiVideoArmy> Armies { get; private set; } = Array.Empty<CWikiVideoArmy>();

	public long From { get; }

	public long To { get; }

	/// <summary>The days of the war a second of film, and the frames a second: a frame is <c>24 × days / frames</c> hours of it.</summary>
	public int DaysPerSecond { get; }

	public int Fps { get; }

	/// <summary>
	/// The frames from the first hour of <see cref="From"/>'s day to <see cref="To"/>, each a share of the war's hours
	/// (<see cref="CWikiVideoTiming.Frames"/>): a day each where the frames a second are the days.
	/// </summary>
	public int Frames => CWikiVideoTiming.Frames(From, To, DaysPerSecond, Fps);

	/// <param name="from">The first day's hour; <paramref name="to"/> the last's, at most the game's hour now.</param>
	/// <param name="fps">The frames a second, which the captions' times are counted in.</param>
	/// <param name="shading">How the land is coloured; <paramref name="overlay"/> what is drawn over it.</param>
	/// <param name="daysPerSecond">The days of the war a second; by default as many as <paramref name="fps"/>, a frame a day.</param>
	public CWikiWarVideo(CWikiRecord r, CMap map, CWikiMapView view, long from, long to, int fps, double captionSeconds = 2.6,
		EWikiMapMode shading = EWikiMapMode.Factions, EWikiVideoOverlay overlay = EWikiVideoOverlay.Numbers, int? daysPerSecond = null)
	{
		_r = r;
		_w = r.Words;
		_map = map;
		Mode = shading;
		Overlay = overlay;
		Fps = Math.Max(1, fps);
		DaysPerSecond = Math.Max(1, daysPerSecond ?? Fps);
		From = from - from % CGameState.HoursPerDay;
		To = Math.Min(to, r.State.TotalHours);
		// A caption held some seconds, one waiting half as long dropped, and never more than ten days of the war: the war
		// moves on fast.
		int hold = Math.Max(1, (int)Math.Round(captionSeconds * Fps));
		_captioner = new CWikiVideoCaptioner(hold, Math.Max(1, hold * 2 / 3),
			Math.Clamp(hold / 2, 1, CWikiVideoTiming.FramesIn(MostLate, DaysPerSecond, Fps)));
		long before = From - 1;
		_sides = new CWikiVideoSides(r, before);
		_armies = new CWikiVideoArmies(r);
		_armies.AdvanceTo(before);

		// Each province's holder now, every later change undone.
		CGameState state = r.State;
		_holder = new string[map.ProvinceCount];
		for (int id = 1; id < _holder.Length && id < state.Provinces.Count; id++)
		{
			_holder[id] = state.Province(id).Controller?.Value ?? "";
		}
		_controller = r.T("province_controller");
		_cProvince = CWikiRecord.C(_controller, "province");
		_cFrom = CWikiRecord.C(_controller, "from");
		_cTo = CWikiRecord.C(_controller, "to");
		_controllerRow = _controller.FirstAtOrAfter(before + 1);
		for (int row = _controller.Count - 1; row >= _controllerRow; row--)
		{
			int p = _controller[row, _cProvince];
			if (p > 0 && p < _holder.Length)
			{
				_holder[p] = r.Text(_controller[row, _cFrom]);
			}
		}
		for (int id = 1; id < _holder.Length; id++)
		{
			_holder[id] ??= "";
			if (!map.IsSea(id) && _holder[id].Length > 0)
			{
				_held[_holder[id]] = _held.GetValueOrDefault(_holder[id]) + 1;
			}
		}
		foreach (CCountry country in state.Countries)
		{
			if (country.Capital > 0 && !map.IsSea(country.Capital))
			{
				_capitals.TryAdd(country.Capital, country.Tag.Value);
			}
		}
		CPlaythroughTable started = r.T("war_started");
		for (int row = 0; row < started.Count; row++)
		{
			_warLeads[started[row, CWikiRecord.C(started, "war")]] = (r.Text(started[row, CWikiRecord.C(started, "attacker")]),
				r.Text(started[row, CWikiRecord.C(started, "defender")]));
		}
		for (int war = 1; war <= state.Wars.Count; war++)
		{
			if (state.Wars[war - 1].Attackers.Count > 0 && state.Wars[war - 1].Defenders.Count > 0)
			{
				_warLeads.TryAdd(war, (state.Wars[war - 1].Attackers[0].Value, state.Wars[war - 1].Defenders[0].Value));
			}
		}

		_inView = CWikiMapMen.InView(map, view);
		_inViewSet = _inView.ToHashSet();
		Scene = new CWikiMapScene { View = view, Mode = shading, FactionTint = FactionTint, NeutralFade = NeutralFade };
		var seas = new CWikiMapFills();
		foreach (int id in _inView.Where(map.IsSea))
		{
			seas.Shades[id] = CWikiMapShade.Of(EWikiMapRole.Sea);
		}
		Scene.Layers.Add(seas);
		foreach ((CWikiMapShade shade, string label) in _sides.Legend(_w))
		{
			Scene.Sides.Add((shade, label));
		}
		// The land of no side: in the factions' legend the paper it is faded toward, after the sides; in no other mode's.
		Scene.Legend.Add((CWikiMapShade.Of(EWikiMapRole.Other), _w.Text("WIKI_VIDEO_NEUTRAL", "Neutral")));
		Legend = Scene.LegendIn(shading).ToList();
		foreach (CCountry country in state.Countries)
		{
			if (CWikiPocketMap.CountryColour(r, country.Tag.Value) is { } colour)
			{
				Scene.Countries[country.Tag.Value] = colour;
			}
		}
		_placer = new CWikiVideoLabels(view, Legend.Count, Legend.Select(l => l.Label.Length).DefaultIfEmpty(0).Max())
		{
			Glide = CWikiVideoTiming.Glide(DaysPerSecond, Fps),
		};
		_hour = before;
	}

	/// <summary>
	/// The next frame: the state at its hour (<see cref="CWikiVideoTiming.Moment"/>), the last never past <see cref="To"/>;
	/// null past the last. Every table the moment is made from is stamped with its hour, so a frame shows the hour it falls
	/// on, a day's middle as well as its end; two frames shorter than an hour may show the same.
	/// </summary>
	public CWikiVideoFrame? Next()
	{
		if (_frame >= Frames)
		{
			return null;
		}
		long end = Math.Min(CWikiVideoTiming.Moment(From, _frame, DaysPerSecond, Fps), To);
		var captions = new List<CWikiVideoCaption>();
		// The wars' sides first, so that a capital taken on a war's first day is told as taken by an enemy.
		Events(_hour, end, captions);
		_sides.AdvanceTo(end);
		for (; _controllerRow < _controller.Count && _controller.Hours[_controllerRow] <= end; _controllerRow++)
		{
			int p = _controller[_controllerRow, _cProvince];
			if (p <= 0 || p >= _holder.Length)
			{
				continue;
			}
			string from = _r.Text(_controller[_controllerRow, _cFrom]), to = _r.Text(_controller[_controllerRow, _cTo]);
			// A capital of a country that held land as it was taken: asked before the change, so that its last province taken
			// is told too.
			bool capitalHeld = _capitals.TryGetValue(p, out string? capitalOf) && _held.GetValueOrDefault(capitalOf) > 0;
			if (!_map.IsSea(p))
			{
				if (_holder[p].Length > 0)
				{
					_held[_holder[p]] = _held.GetValueOrDefault(_holder[p]) - 1;
				}
				if (to.Length > 0)
				{
					_held[to] = _held.GetValueOrDefault(to) + 1;
				}
			}
			_holder[p] = to;
			// A capital of a country that holds land then: not of one the game may release, which BlackICE has many of.
			if (capitalHeld && _inViewSet.Contains(p)
				&& _sides.Enemies(from, to))
			{
				captions.Add(new CWikiVideoCaption(_controller.Hours[_controllerRow], Weight(CapitalTaken, to, from),
					_w.Text("WIKI_VIDEO_TAKES", "$A$ takes $P$", ("A", Start(to)), ("P", _r.Province(p)))));
			}
		}
		_armies.AdvanceTo(end);
		_hour = end;

		foreach (CWikiVideoCaption caption in captions.OrderBy(c => c.Hour))
		{
			_captioner.Add(caption, _frame);
		}
		CWikiVideoCaption? shown = _captioner.At(_frame);
		// What moves between hours is drawn at the frame's moment with its fraction kept: never past the hour walked to.
		Exact = Math.Min(CWikiVideoTiming.ExactMoment(From, _frame, DaysPerSecond, Fps), end);
		// The sweeps at that moment: the frame's own moment each sweeping province's holder before, a second its taker's,
		// laid over the first as far as each sweep has come. A province whose change the hour walked to tells but whose
		// sweep has not begun - the moment up to an hour before it - is its holder's before in both, never its taker's
		// first and then swept.
		CWikiVideoSweepFrame? sweep = null;
		CWikiMapMoment moment;
		if (_sweeps is { } sweeps)
		{
			sweeps.At(Exact, end);
			moment = Moment(end, id => sweeps.Before(id) ?? _holder[id], overlay: true);
			if (sweeps.Active.Count > 0)
			{
				CWikiMapMoment after = Moment(end, id => sweeps.After(id) ?? sweeps.Before(id) ?? _holder[id], overlay: false);
				(HashSet<(int, int)> pairs, List<System.Numerics.Vector2[]> fronts) = _sweepLines!.Of(sweeps,
					id => id > 0 && id < _holder.Length && !_map.IsSea(id) ? sweeps.Before(id) ?? _holder[id] : "", _sides.Enemies);
				sweep = new CWikiVideoSweepFrame(sweeps, after, pairs, fronts);
			}
		}
		else
		{
			moment = Moment(end, id => _holder[id], overlay: true);
		}
		_frame++;
		return new CWikiVideoFrame(end, _w.Date(end), moment, shown?.Text ?? "", shown is null ? "" : _w.Date(shown.Hour))
		{
			Sweep = sweep,
			Letters = Overlay == EWikiVideoOverlay.CountersAndNumbers ? Letters() : Array.Empty<CWikiVideoLettering>(),
		};
	}

	private CWikiVideoSweeps? _sweeps;
	private CWikiVideoSweepLines? _sweepLines;

	/// <summary>
	/// Draws its changes of hands as sweeps from the next frame (<see cref="CWikiVideoSweeps"/>): planned over the view's
	/// raster, their lines along its smooth chains. Each frame then carries them (<see cref="CWikiVideoFrame.Sweep"/>).
	/// </summary>
	public CWikiVideoSweeps Sweep(CWikiMapRaster raster, CWikiVideoEdges edges, CWikiVideoChains chains)
	{
		_sweeps = CWikiVideoSweeps.FromRecord(_r, _map, raster, From, To, Motion, CWikiVideoTiming.HoursPerFrame(DaysPerSecond, Fps));
		_sweepLines = new CWikiVideoSweepLines(edges, chains);
		return _sweeps;
	}

	/// <summary>
	/// Each province's holder in view as <paramref name="holderOf"/> gives it and its side, the front stressed between them,
	/// and with <paramref name="overlay"/> what is drawn over the land - the armies' labels or the counters.
	/// </summary>
	private CWikiMapMoment Moment(long hour, Func<int, string> holderOf, bool overlay)
	{
		var moment = new CWikiMapMoment { Hour = hour };
		var borders = new CWikiMapBorders { ProvinceLines = false };
		foreach (int id in _inView)
		{
			string held = _map.IsSea(id) ? "" : holderOf(id);
			if (held.Length == 0)
			{
				continue;
			}
			borders.Holders[id] = held;
			int side = _sides.SideOf(held);
			if (side > 0)
			{
				borders.Sides[id] = side;
			}
		}
		foreach (int id in _inView)
		{
			if (!borders.Holders.TryGetValue(id, out string? holder))
			{
				continue;
			}
			foreach (int other in _map.Neighbours[id])
			{
				if (other > id && borders.Holders.TryGetValue(other, out string? across) && _sides.Enemies(holder, across))
				{
					borders.Stress(id, other);
				}
			}
		}
		if (Mode == EWikiMapMode.Mixed)
		{
			// The mixed mode fades a holder's colour by its province's role: the land of a side - a faction's, or of one at war
			// - a little, as a war map's sides; the neutrals' more, as its others.
			var roles = new CWikiMapFills();
			foreach (int id in borders.Sides.Keys)
			{
				roles.Shades[id] = CWikiMapShade.Of(SideRole);
			}
			moment.Layers.Add(roles);
		}
		moment.Layers.Add(borders);
		switch (overlay ? Overlay : EWikiVideoOverlay.Nothing)
		{
			case EWikiVideoOverlay.Numbers:
				moment.Layers.Add(Labels());
				break;
			case EWikiVideoOverlay.Counters:
			case EWikiVideoOverlay.CountersAndNumbers:
				moment.Layers.Add(Counters(Exact));
				break;
		}
		return moment;
	}

	/// <summary>
	/// The role the mixed mode is given for the land of a side (<see cref="CWikiMapColouring.SideFade"/>): one of a war map's
	/// sides', which that mode fades a little and keeps out of the legend.
	/// </summary>
	public const EWikiMapRole SideRole = EWikiMapRole.EncirclerSide;

	/// <summary>
	/// The divisions a counter stands for at most, for each size mark from a division's (XX, 1) up: five a corps, as the
	/// game's command chain takes five of the rank below, an army five corps, an army group five armies, and a theatre above.
	/// </summary>
	private static readonly int[] MostForSize = { 1, 5, 25, 125 };

	/// <summary>The size mark of a counter standing for so many divisions (<see cref="CWikiMapMarker.Size"/>): 1 a division (XX), up to 5 (XXXXXX).</summary>
	public static int CounterSize(int divisions)
	{
		for (int i = 0; i < MostForSize.Length; i++)
		{
			if (divisions <= MostForSize[i])
			{
				return i + 1;
			}
		}
		return MostForSize.Length + 1;
	}

	private readonly Dictionary<int, string> _counterTypes = new();

	/// <summary>A counter's height in pixels of a picture 1080 high, at the view's scale (<see cref="CWikiVideoCounters.Height"/>).</summary>
	public float CounterHeight => CWikiVideoCounters.Height(Scene.View.Height);

	/// <summary>A counter's width over its height - the game's counter's where it has one - which the stacks are merged by.</summary>
	public double CounterAspect { get; set; } = 1.4;

	/// <summary>
	/// The counters (<see cref="EWikiVideoOverlay.Counters"/>): each camp's divisions in a province in view - a faction's
	/// side, or one of the others at war alone, as the armies' labels group them (<see cref="Camp"/>) - of the same
	/// divisions the armies' figures count - a neutral's none - as one counter where they stand: in its side's colour in the
	/// factions' mode, else its owner's (<see cref="CounterShade"/>) - so in one province two owners of a side are two
	/// counters, drawn as one stack - the
	/// unit type of its division with the most men, and a size mark by how many it stands for (<see cref="CounterSize"/>).
	/// A division on its way between two provinces at <paramref name="hour"/>, the frame's exact moment, is no stack's: the
	/// divisions of one leg are a counter of their own, gliding between the provinces' unit points
	/// (<see cref="CWikiVideoMotion"/>); a division at sea, aboard a fleet, is not drawn. A camp's counters that would cover
	/// each other at the film's scale - standing or on their way - are one, at the largest's place, its divisions summed
	/// (<see cref="CWikiVideoCounters.Merge"/>): never two camps', which may be enemies.
	/// </summary>
	private CWikiMapItems<CWikiMapMarker> Counters(double hour)
	{
		var stacks = new Dictionary<(int Province, int Side, string Owner), (int Divisions, long Most, int Largest)>();
		var moving = new List<(int Side, string Owner, CWikiVideoLeg Leg, long Men, int Id)>();
		foreach ((CWikiVideoArmies.CDivision division, long men) in _armies.InService())
		{
			// Its camp, as the armies' labels have it: an other at war a camp of its own, as two of them may be enemies.
			int side = Camp(division.Owner);
			if (side == 0)
			{
				continue;
			}
			string owner = Mode == EWikiMapMode.Factions && side < _sides.Others ? "" : division.Owner;
			if (Motion.MovingAt(division.Id, hour) is { } leg)
			{
				if (_inViewSet.Contains(leg.From) || _inViewSet.Contains(leg.To))
				{
					moving.Add((side, owner, leg, men, division.Id));
				}
				continue;
			}
			// A division at sea is aboard a fleet, and not drawn.
			int p = division.Province;
			if (p <= 0 || p >= _holder.Length || !_inViewSet.Contains(p) || _map.IsSea(p))
			{
				continue;
			}
			var key = (p, side, owner);
			(int count, long most, int largest) = stacks.GetValueOrDefault(key);
			stacks[key] = men > most || count == 0 ? (count + 1, men, division.Id) : (count + 1, most, largest);
		}
		// The stacks standing, in the provinces' order; then the divisions on their way (below).
		var counted = new List<(double X, double Y, int Side, string Owner, int Divisions, int Largest, int Province, bool Moving)>();
		foreach (var s in stacks.OrderBy(s => s.Key.Province).ThenBy(s => s.Key.Side).ThenBy(s => s.Key.Owner, StringComparer.Ordinal))
		{
			CMapPosition at = _map.Positions[s.Key.Province];
			counted.Add((at.X, at.Y, s.Key.Side, s.Key.Owner, s.Value.Divisions, s.Value.Largest, s.Key.Province, false));
		}

		// The divisions on their way: those of a side - of an owner, but in the factions' shading - on one leg, set out and
		// arriving within an hour of each other, one counter gliding from the province they left to the next.
		moving.Sort((a, b) => a.Side != b.Side ? a.Side.CompareTo(b.Side)
			: string.CompareOrdinal(a.Owner, b.Owner) is var o and not 0 ? o
			: a.Leg.From != b.Leg.From ? a.Leg.From.CompareTo(b.Leg.From)
			: a.Leg.To != b.Leg.To ? a.Leg.To.CompareTo(b.Leg.To)
			: a.Leg.Arrival != b.Leg.Arrival ? a.Leg.Arrival.CompareTo(b.Leg.Arrival)
			: a.Leg.SetOut != b.Leg.SetOut ? a.Leg.SetOut.CompareTo(b.Leg.SetOut)
			: a.Id.CompareTo(b.Id));
		for (int i = 0; i < moving.Count;)
		{
			var first = moving[i];
			int end = i + 1, leader = i;
			for (; end < moving.Count; end++)
			{
				var next = moving[end];
				if (next.Side != first.Side || next.Owner != first.Owner || next.Leg.From != first.Leg.From || next.Leg.To != first.Leg.To
					|| next.Leg.Arrival - first.Leg.Arrival > SameLeg || Math.Abs(next.Leg.SetOut - first.Leg.SetOut) > SameLeg)
				{
					break;
				}
				if (next.Men > moving[leader].Men)
				{
					leader = end;
				}
			}
			CWikiVideoLeg leg = moving[leader].Leg;
			CMapPosition a = _map.Positions[leg.From], b = _map.Positions[leg.To];
			double share = leg.Share(hour);
			counted.Add((a.X + (b.X - a.X) * share, a.Y + (b.Y - a.Y) * share, first.Side, first.Owner, end - i, moving[leader].Id, leg.From, true));
			i = end;
		}

		// A side's counters that would cover each other at the film's scale drawn as one, at the largest's place - standing
		// or on its way - so that a counter on its way joins a stack it passes over and parts from it again. A counter covers
		// its plates too, which a stack's are drawn with.
		double tall = CounterHeight / 1080.0 * Scene.View.Height, footprint = tall * CWikiVideoCounters.Footprint;
		List<List<int>> groups = CWikiVideoCounters.Merge(counted.ConvertAll(c => (c.X, c.Y, c.Side, c.Divisions)), tall * CounterAspect + footprint, tall + footprint);
		var counters = new CWikiMapItems<CWikiMapMarker>();
		foreach (List<int> group in groups.OrderBy(g => g[0]))
		{
			var lead = counted[group[0]];
			int divisions = group.Sum(i => counted[i].Divisions);
			counters.Items.Add(new CWikiMapMarker
			{
				At = CWikiMapPoint.Of(_map, lead.Province),
				Between = lead.Moving ? (lead.X, lead.Y) : null,
				Type = CounterType(lead.Largest),
				Shade = CounterShade(lead.Side, lead.Owner),
				Size = CounterSize(divisions),
				Count = divisions,
			});
		}
		return counters;
	}

	/// <summary>Divisions on one leg are one counter where they set out and arrive within this many hours of each other.</summary>
	public const int SameLeg = 1;

	/// <summary>The last frame's moment with its fraction of an hour kept (<see cref="CWikiVideoTiming.ExactMoment"/>), which the counters on their way are drawn at.</summary>
	public double Exact { get; private set; }

	private CWikiVideoMotion? _motion;

	/// <summary>The divisions' legs over the film, worked out the first time they are asked for (<see cref="CWikiVideoMotion"/>).</summary>
	public CWikiVideoMotion Motion => _motion ??= new CWikiVideoMotion(_r, _map, From, To);

	/// <summary>A counter's picture: the unit type of its division with the most men (<see cref="CWikiRecord.CounterTypeNow"/>).</summary>
	private string CounterType(int division)
	{
		if (!_counterTypes.TryGetValue(division, out string? type))
		{
			_counterTypes[division] = type = _r.CounterTypeNow(division);
		}
		return type;
	}

	/// <summary>
	/// A counter's colour, by its camp (<see cref="Camp"/>): a faction's side's in the factions' shading; else its owner's -
	/// in the factions' shading too for one of the others at war, whose land is all the others' amber, so that two of them
	/// at war with each other are told apart; the amber where it has no colour of its own.
	/// </summary>
	private CWikiMapShade CounterShade(int side, string owner)
	{
		if (Mode == EWikiMapMode.Factions && side < _sides.Others)
		{
			(byte r, byte g, byte b) = _sides.Colour(side);
			return CWikiMapShade.Colour(r, g, b);
		}
		if (Scene.Countries.TryGetValue(owner, out CWikiMapShade own))
		{
			return own;
		}
		(byte R, byte G, byte B) none = Mode == EWikiMapMode.Factions ? CWikiVideoSides.OthersColour : CWikiMapColouring.Unheld;
		return CWikiMapShade.Colour(none.R, none.G, none.B);
	}

	/// <summary>
	/// The armies: each side's divisions grouped by the stretch of its land they stand on - land of one side joined by land,
	/// each of the others at war a side of its own here - and, where that land meets enemies, by the enemy whose front is nearest; a group's men summed, written large at
	/// the middle of its divisions, gliding there from frame to frame.
	/// </summary>
	private CWikiMapItems<CWikiMapLabel> Labels()
	{
		(int[] side, int[] stretch, _, List<CWikiVideoArmy> armies) = Grouped();
		int count = _holder.Length;
		Armies = armies;
		_ground ??= new CWikiVideoGround(Scene.View, _map.ProvinceAt);
		HashSet<int> changing = Changing();
		int CampOf(int id) => id <= 0 || id >= count || _map.IsSea(id) ? 0 : side[id] != 0 ? side[id] : -1;
		_ground.Lay(CampOf, id => id < count ? stretch[id] : 0,
			(a, b) => a > 0 && b < count && CampOf(a) != 0 && CampOf(b) != 0 && _sides.Enemies(_holder[a], _holder[b]), changing.Contains);
		var labels = new CWikiMapItems<CWikiMapLabel>();
		labels.Items.AddRange(_placer.Place(armies, (x, y) =>
		{
			int id = _map.ProvinceAt(x, y);
			return id > 0 && id < count ? stretch[id] : 0;
		}, (x, y) =>
		{
			// The sea 0, a side's land its camp, land of none -1.
			return CampOf(_map.ProvinceAt(x, y));
		}, _ground));
		return labels;
	}

	private CWikiVideoGround? _ground;

	/// <summary>
	/// The days of the war before a province changes hands that the figures leave it, and the days after it that they keep
	/// off it: long enough ahead that a figure has glided away by then.
	/// </summary>
	private const int ChangingAhead = 12, ChangingAfter = 2;

	/// <summary>
	/// The provinces whose colour changes about the frame's hour, as the record has them: none past the film's last hour,
	/// so that no figure tells of what the film does not.
	/// </summary>
	private HashSet<int> Changing()
	{
		var changing = new HashSet<int>();
		long until = Math.Min(_hour + ChangingAhead * CGameState.HoursPerDay, To);
		for (int row = _controller.FirstAtOrAfter(_hour - ChangingAfter * CGameState.HoursPerDay); row < _controller.Count && _controller.Hours[row] <= until; row++)
		{
			string from = _r.Text(_controller[row, _cFrom]), to = _r.Text(_controller[row, _cTo]);
			if (Mode == EWikiMapMode.Factions ? _sides.SideOf(from) != _sides.SideOf(to) : from != to)
			{
				changing.Add(_controller[row, _cProvince]);
			}
		}
		return changing;
	}

	private CWikiVideoLetters? _letters;

	/// <summary>
	/// The view cut from the province raster, for the letters (<see cref="Letters"/>); made the first time it is needed
	/// where none is given - the export gives the one its lines are worked out on.
	/// </summary>
	public CWikiMapRaster? Raster { get; set; }

	/// <summary>
	/// The armies' men lettered onto their land (<see cref="EWikiVideoOverlay.CountersAndNumbers"/>; <see cref="CWikiVideoLetters"/>):
	/// the same armies as the figures, each the land in view of its stretch facing its enemy - its side's own land nearest
	/// that front - inked in a darker shade of the colour most of that land is shaded in.
	/// </summary>
	private List<CWikiVideoLettering> Letters()
	{
		(int[] side, int[] stretch, int[] facing, List<CWikiVideoArmy> armies) = Grouped();
		Armies = armies;
		var index = new Dictionary<(int Side, int Stretch, int Enemy), int>();
		var provinces = new List<List<int>>();
		var holders = new List<Dictionary<string, int>>();
		foreach (CWikiVideoArmy army in armies)
		{
			index[(army.Side, army.Stretches.First(), army.Enemy)] = provinces.Count;
			provinces.Add(new List<int>());
			holders.Add(new Dictionary<string, int>(StringComparer.Ordinal));
		}
		foreach (int id in _inView)
		{
			// Land being swept is neither side's yet as it is drawn: its colour turns as the takers march in, before the record
			// hands it over, so a line on it would stand over the taker's colour.
			if (_sweeps?.Of(id) is not null)
			{
				continue;
			}
			if (id > 0 && id < _holder.Length && side[id] != 0 && index.TryGetValue((side[id], stretch[id], facing[id]), out int k))
			{
				provinces[k].Add(id);
				holders[k][_holder[id]] = holders[k].GetValueOrDefault(_holder[id]) + 1;
			}
		}
		var groups = new List<CWikiVideoLetterGroup>();
		for (int k = 0; k < armies.Count; k++)
		{
			// The colour most of its land is shaded in: its side's in the factions' shading, else its holder's own.
			string most = holders[k].OrderByDescending(h => h.Value).ThenBy(h => h.Key, StringComparer.Ordinal).Select(h => h.Key).FirstOrDefault() ?? "";
			(byte R, byte G, byte B) colour = Mode == EWikiMapMode.Factions ? _sides.Colour(_sides.SideOf(most))
				: Scene.Countries.TryGetValue(most, out CWikiMapShade own) ? (own.R, own.G, own.B) : CWikiMapColouring.Unheld;
			groups.Add(new CWikiVideoLetterGroup(armies[k].Side, armies[k].Enemy, armies[k].Men, provinces[k], colour));
		}
		CWikiMapView view = Scene.View;
		_letters ??= new CWikiVideoLetters(Raster ??= CWikiMapRaster.Of(_map.ProvinceAt, view),
			CWikiVideoLetters.GlideOf(DaysPerSecond, Fps), CWikiVideoLetters.FadeOf(Fps), _w,
			(tx, ty) => _placer.Clear(view.X + tx, view.Y + view.Height - ty));
		return _letters.Next(groups);
	}

	/// <summary>
	/// The armies of the hour walked to: each province's camp, the stretch of its camp's land it is in and the enemy whose
	/// front is nearest it there; and the groups large enough to be written whose middle is in view, the largest first.
	/// </summary>
	private (int[] Side, int[] Stretch, int[] Facing, List<CWikiVideoArmy> Armies) Grouped()
	{
		int count = _holder.Length;
		// A province's camp: its holder's side, or for the others at war - who may be one another's enemies - its holder alone.
		var side = new int[count];
		for (int id = 1; id < count; id++)
		{
			side[id] = _map.IsSea(id) ? 0 : Camp(_holder[id]);
		}
		// Each side's stretches of land, and the enemy side nearest each province within its stretch.
		var stretch = new int[count];
		var facing = new int[count];
		var queue = new Queue<int>();
		int stretches = 0;
		for (int id = 1; id < count; id++)
		{
			if (side[id] == 0 || stretch[id] != 0)
			{
				continue;
			}
			stretches++;
			var members = new List<int>();
			stretch[id] = stretches;
			queue.Enqueue(id);
			while (queue.Count > 0)
			{
				int at = queue.Dequeue();
				members.Add(at);
				foreach (int next in _map.Neighbours[at])
				{
					if (next > 0 && next < count && stretch[next] == 0 && side[next] == side[id])
					{
						stretch[next] = stretches;
						queue.Enqueue(next);
					}
				}
			}
			// The front provinces, each facing the side across it, spread through the stretch nearest first.
			foreach (int at in members)
			{
				foreach (int across in _map.Neighbours[at])
				{
					if (across > 0 && across < count && side[across] != 0 && _sides.Enemies(_holder[at], _holder[across]))
					{
						facing[at] = side[across];
						queue.Enqueue(at);
						break;
					}
				}
			}
			while (queue.Count > 0)
			{
				int at = queue.Dequeue();
				foreach (int next in _map.Neighbours[at])
				{
					if (next > 0 && next < count && stretch[next] == stretches && facing[next] == 0)
					{
						facing[next] = facing[at];
						queue.Enqueue(next);
					}
				}
			}
		}

		var groups = new Dictionary<(int Side, int Stretch, int Enemy), (long Men, double X, double Y)>();
		foreach ((CWikiVideoArmies.CDivision division, long men) in _armies.InService())
		{
			int own = Camp(division.Owner);
			int p = division.Province;
			if (own == 0 || p <= 0 || p >= count)
			{
				continue;
			}
			if (side[p] != own)
			{
				// Stepping into enemy land, or at sea beside its own: counted with the land of its side beside it.
				p = _map.Neighbours[p].FirstOrDefault(n => n > 0 && n < count && side[n] == own);
				if (p == 0)
				{
					continue;
				}
			}
			CMapPosition at = _map.Positions[division.Province];
			var key = (own, stretch[p], facing[p]);
			(long m, double x, double y) = groups.GetValueOrDefault(key);
			groups[key] = (m + men, x + at.X * (double)men, y + at.Y * (double)men);
		}

		// Those large enough and in view, the largest first; then placed - merged, nudged or left out - so that none covers another.
		CWikiMapView view = Scene.View;
		var armies = new List<CWikiVideoArmy>();
		foreach (((int s, int at, int enemy), (long men, double sx, double sy)) in groups.OrderByDescending(g => g.Value.Men))
		{
			double x = sx / men, y = sy / men;
			if (men >= (enemy == 0 ? LeastMenAway : LeastMen) && x >= view.X && x <= view.X + view.Width && y >= view.Y && y <= view.Y + view.Height)
			{
				armies.Add(new CWikiVideoArmy(s, enemy, men, x, y, new HashSet<int> { at }));
			}
		}
		return (side, stretch, facing, armies);
	}

	private readonly Dictionary<string, int> _camps = new(StringComparer.Ordinal);

	/// <summary>A country's camp for the armies' labels: its side's number, or for one of the others at war a number of its own; 0 for none.</summary>
	private int Camp(string tag)
	{
		int side = _sides.SideOf(tag);
		if (side != _sides.Others)
		{
			return side;
		}
		if (!_camps.TryGetValue(tag, out int camp))
		{
			_camps[tag] = camp = _sides.Others + 1 + _camps.Count;
		}
		return camp;
	}

	/// <summary>The record's events after one hour and up to another, as captions: wars, joinings, surrenders, annexations, factions, encirclements.</summary>
	private void Events(long after, long upTo, List<CWikiVideoCaption> captions)
	{
		CPlaythroughTable started = _r.T("war_started"), sides = _r.T("war_side"), surrender = _r.T("surrender"), annexed = _r.T("annexed"),
			faction = _r.T("faction"), pockets = _r.T("pocket_started");
		var opened = new HashSet<(int War, long Hour)>();
		for (int row = started.FirstAtOrAfter(after + 1); row < started.Count && started.Hours[row] <= upTo; row++)
		{
			int war = started[row, CWikiRecord.C(started, "war")];
			string a = _r.Text(started[row, CWikiRecord.C(started, "attacker")]), d = _r.Text(started[row, CWikiRecord.C(started, "defender")]);
			opened.Add((war, started.Hours[row]));
			if (Relevant(a, d))
			{
				captions.Add(new CWikiVideoCaption(started.Hours[row], Weight(Declared, a, d),
					_w.Text("WIKI_VIDEO_DECLARES", "$A$ declares war on $B$", ("A", Start(a)), ("B", Name(d)))));
			}
		}
		// Those joining a war at one hour on one side told together, the war's opening two left to its declaration.
		var joined = new Dictionary<(long Hour, int War, bool Attacking), List<string>>();
		for (int row = sides.FirstAtOrAfter(after + 1); row < sides.Count && sides.Hours[row] <= upTo; row++)
		{
			if (sides[row, CWikiRecord.C(sides, "joined")] != 1)
			{
				continue;
			}
			int war = sides[row, CWikiRecord.C(sides, "war")];
			string tag = _r.Text(sides[row, CWikiRecord.C(sides, "country")]);
			if (!_warLeads.TryGetValue(war, out var leads) || (opened.Contains((war, sides.Hours[row])) && (tag == leads.Attacker || tag == leads.Defender)))
			{
				continue;
			}
			var key = (sides.Hours[row], war, sides[row, CWikiRecord.C(sides, "attacking")] == 1);
			if (!joined.TryGetValue(key, out var list))
			{
				joined[key] = list = new List<string>();
			}
			list.Add(tag);
		}
		foreach (((long hour, int war, bool attacking), List<string> tags) in joined)
		{
			// The enemy as the pages name the other side at the hour (CWikiWarSide): its leader's faction, else the one the war
			// began by or against while it was still in it, else the first of the side still in it - not a country already gone.
			var against = CWikiWarSide.At(_r, war, attacking ? 2 : 1, hour);
			string enemy = against.Leader;
			List<string> shown = tags.Where(t => Relevant(t)).OrderByDescending(t => _held.GetValueOrDefault(t)).ToList();
			if (shown.Count == 0)
			{
				continue;
			}
			string who = shown.Count switch
			{
				1 => Start(shown[0]),
				2 => _w.Text("WIKI_VIDEO_TWO", "$A$ and $B$", ("A", Start(shown[0])), ("B", Name(shown[1]))),
				3 => _w.Text("WIKI_VIDEO_THREE", "$A$, $B$ and $C$", ("A", Start(shown[0])), ("B", Name(shown[1])), ("C", Name(shown[2]))),
				_ => _w.Text("WIKI_VIDEO_MANY", "$A$, $B$ and $N$ others", ("A", Start(shown[0])), ("B", Name(shown[1])), ("N", _w.Count(shown.Count - 2))),
			};
			string text = enemy.Length == 0
				? shown.Count == 1 ? _w.Text("WIKI_VIDEO_JOINS_THE_WAR", "$A$ joins the war", ("A", who)) : _w.Text("WIKI_VIDEO_JOIN_THE_WAR", "$A$ join the war", ("A", who))
				: shown.Count == 1
				? _w.Text("WIKI_VIDEO_JOINS_WAR", "$A$ joins the war against $B$", ("A", who), ("B", CWikiWarSide.Name(_r, against)))
				: _w.Text("WIKI_VIDEO_JOIN_WAR", "$A$ join the war against $B$", ("A", who), ("B", CWikiWarSide.Name(_r, against)));
			captions.Add(new CWikiVideoCaption(hour, Weight(Joined, enemy.Length == 0 ? shown.ToArray() : shown.Append(enemy).ToArray()), text));
		}
		for (int row = surrender.FirstAtOrAfter(after + 1); row < surrender.Count && surrender.Hours[row] <= upTo; row++)
		{
			string c = _r.Text(surrender[row, CWikiRecord.C(surrender, "country")]), to = _r.Text(surrender[row, CWikiRecord.C(surrender, "to")]);
			if (Relevant(c))
			{
				captions.Add(new CWikiVideoCaption(surrender.Hours[row], Weight(Surrendered, c, to),
					to.Length > 0 ? _w.Text("WIKI_VIDEO_SURRENDERS_TO", "$A$ surrenders to $B$", ("A", Start(c)), ("B", Name(to)))
						: _w.Text("WIKI_VIDEO_SURRENDERS", "$A$ surrenders", ("A", Start(c)))));
			}
		}
		for (int row = annexed.FirstAtOrAfter(after + 1); row < annexed.Count && annexed.Hours[row] <= upTo; row++)
		{
			string c = _r.Text(annexed[row, CWikiRecord.C(annexed, "country")]), by = _r.Text(annexed[row, CWikiRecord.C(annexed, "by")]);
			if (by.Length > 0 && Relevant(c, by))
			{
				captions.Add(new CWikiVideoCaption(annexed.Hours[row], Weight(Annexed, c, by),
					_w.Text("WIKI_VIDEO_ANNEXES", "$A$ annexes $B$", ("A", Start(by)), ("B", Name(c)))));
			}
		}
		for (int row = faction.FirstAtOrAfter(after + 1); row < faction.Count && faction.Hours[row] <= upTo; row++)
		{
			string c = _r.Text(faction[row, CWikiRecord.C(faction, "country")]);
			string from = _r.Text(faction[row, CWikiRecord.C(faction, "from")]), to = _r.Text(faction[row, CWikiRecord.C(faction, "to")]);
			if (!Relevant(c))
			{
				continue;
			}
			if (to.Length > 0)
			{
				captions.Add(new CWikiVideoCaption(faction.Hours[row], Weight(FactionChanged, c),
					_w.Text("WIKI_VIDEO_JOINS_FACTION", "$A$ joins the $F$", ("A", Start(c)), ("F", FactionName(to)))));
			}
			else if (from.Length > 0)
			{
				captions.Add(new CWikiVideoCaption(faction.Hours[row], Weight(FactionChanged, c),
					_w.Text("WIKI_VIDEO_LEAVES_FACTION", "$A$ leaves the $F$", ("A", Start(c)), ("F", FactionName(from)))));
			}
		}
		for (int row = pockets.FirstAtOrAfter(after + 1); row < pockets.Count && pockets.Hours[row] <= upTo; row++)
		{
			string c = _r.Text(pockets[row, CWikiRecord.C(pockets, "country")]);
			int divisions = pockets[row, CWikiRecord.C(pockets, "divisions")], p = pockets[row, CWikiRecord.C(pockets, "province")];
			if (divisions >= 3 && _inViewSet.Contains(p))
			{
				captions.Add(new CWikiVideoCaption(pockets.Hours[row], Weight(divisions >= 10 ? LargePocket : Pocket, c),
					_w.Text("WIKI_VIDEO_POCKET", "$N$ $ADJ$ divisions are encircled near $P$",
						("N", CWikiWords.Figure(divisions)), ("ADJ", _r.Adjective(c)), ("P", _r.Province(p)))));
			}
		}
	}

	/// <summary>Whether any of the countries has its capital in view: an event far off is not told.</summary>
	private bool Relevant(params string[] tags) => tags.Any(tag =>
		tag.Length > 0 && _r.State.Country(new CCountryTag(tag)) is { Capital: > 0 } country && _inViewSet.Contains(country.Capital));

	/// <summary>
	/// A kind's weight grown with the land of the largest country in it, a quarter for each tenfold - so that among a kind the
	/// great powers' come first, and a capital taken by the largest still gives way to a war declared by the smallest.
	/// </summary>
	private double Weight(double kind, params string[] tags) =>
		kind * (1 + Math.Log10(1 + tags.Select(t => (double)_held.GetValueOrDefault(t)).DefaultIfEmpty(0).Max()) / 4);

	/// <summary>A country as running English writes it: "the United Kingdom", "Germany".</summary>
	private string Name(string tag) => tag.Length == 0 ? "" : (_r.TakesThe(tag) ? _w.Text("WIKI_THE", "the") + " " : "") + _r.Country(tag);

	/// <summary>A country's name opening a sentence.</summary>
	private string Start(string tag) => CWikiWords.Capital(Name(tag));

	private string FactionName(string faction) => _w.Has(faction) ? _w.Game(faction) : faction;

	/// <summary>
	/// The credit written in the bottom right corner (<see cref="CWikiVideoCredit"/>), its corner kept clear of the armies'
	/// figures from the next frame placed. Empty, none.
	/// </summary>
	public string Credit
	{
		get => _credit;
		set
		{
			_credit = value;
			_placer.CreditCorner = CWikiVideoCredit.Corner(value);
		}
	}

	private string _credit = "";

	/// <summary>
	/// The bands the film is letterboxed with (<see cref="CWikiVideoArea.Bands"/>), the armies' figures kept off them from the
	/// next frame placed. None, by default.
	/// </summary>
	public CWikiVideoBands Bands
	{
		get => _placer.Bands;
		set => _placer.Bands = value;
	}
}
