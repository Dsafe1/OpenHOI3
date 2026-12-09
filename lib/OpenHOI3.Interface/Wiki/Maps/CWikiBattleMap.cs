using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Map;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// A land battle's map, the picture at the top of its infobox (<c>docs/mechanics/wiki.md</c>, sections 4 and 5a): a
/// close-up of its province as the engagement of the most units began - each side's land shaded, each unit of that
/// engagement as its counter in the province it stood in as it began, its defenders in the battle's province and its
/// attackers beside it, on land or aboard their fleet off the coast (<see cref="CWikiMapOffshore"/>), or in the province
/// itself beside its defenders - with an arrow from each province any of the battle's attacks came from, a landing's or a
/// drop's from where it set out, and that engagement's men in the caption.
/// </summary>
public static class CWikiBattleMap
{
	/// <summary>The sides as the scene numbers them: the attacker's, the battle's first camp, and the defender's.</summary>
	public const int Attacker = 1, Defender = 2;

	/// <summary>
	/// The view of a battle no attack of which is placed: the box of its province and its land neighbours, a tenth of it
	/// more on each side, 3:2, and at least 60 map pixels wide. A pocket's close view's least too.
	/// </summary>
	public const double ViewMargin = 0.1;
	public const int ViewMinWidth = 60;

	/// <summary>
	/// The close-up about the attacks: the nearest arrow <see cref="ArrowCounters"/> counters long at their tallest, so that
	/// its shaft and head show between the stacks it joins, a counter's tallest <see cref="CounterShare"/> of the picture's
	/// width - the window's infobox's, 24 of its 340 (<see cref="CWikiMapShapes.CounterHeight"/>); every stack a counter and
	/// a half clear of the edges; and at least <see cref="CloseMinWidth"/> map pixels wide.
	/// </summary>
	public const double ArrowCounters = 4;
	public const double CounterShare = 24.0 / 340;
	public const double EdgeCounters = 1.5;
	public const int CloseMinWidth = 24;

	/// <summary>How far east of the battle's province's point its attackers standing in it are drawn, in counters' tallest.</summary>
	public const double AsideCounters = 2.5;

	/// <summary>
	/// A stack of an engagement's units: the province they stood in as it began, their camp, and the province their attack
	/// came from - where they stood, beside the battle's; for attackers in the battle's province, where they were landed or
	/// dropped from, or 0, risen there; 0 for its defenders.
	/// </summary>
	private sealed record CStack(int Province, int Camp, int From, List<int> Units);

	/// <summary>
	/// The scene of a battle, by its number or one of its engagements', or null for one that is not on land, or where the
	/// Wiki has no map: one moment, the first hour of the engagement in which most land units fought - the first of those
	/// as many.
	/// </summary>
	public static CWikiMapScene? Scene(CWikiRecord r, int battle)
	{
		if (r.Map is not { } map || !r.IsEngagement(battle))
		{
			return null;
		}
		battle = r.BattleOf(battle);
		IReadOnlyList<int> list = r.EngagementsOf(battle);
		CWikiRecord.CEngagement first = r.Eng(list[0]);
		int place = first.Province;
		if (first.Kind != ECombatKind.Land || place <= 0 || place >= map.Shapes.Count || map.Shapes[place].IsEmpty || map.IsSea(place))
		{
			return null;
		}
		CWikiWords w = r.Words;
		var beside = new HashSet<int>(map.Neighbours[place].Where(n => n > 0 && n < map.Shapes.Count && !map.IsSea(n)));
		var offshore = new HashSet<int>(map.Neighbours[place].Where(n => n > 0 && n < map.Shapes.Count && map.IsSea(n)));
		CPlaythroughTable carried = r.T("unit_carried");

		// Each engagement's land units, each where it stood as it began: its defenders in the battle's province; its
		// attackers beside it - a counter-attack's camp the battle's second - on land, or at sea aboard their fleet, landing;
		// or in the province itself, risen there or landed or dropped into it. One elsewhere joined it later, from a place
		// the record does not tie to it. The engagement shown is the one of the most land units fought.
		var engagements = new List<(int Number, int Fought, List<CStack> Stacks)>();
		// The same divisions fight engagement after engagement of a battle: each unit's road is read once for the scene.
		var roads = new Dictionary<int, (long[] Latest, int[] Provinces)>();
		foreach (int engagement in list)
		{
			long start = r.Eng(engagement).Start;
			int attacking = r.Camp(engagement, Attacker), fought = 0;
			var stacks = new List<CStack>();
			foreach ((int unit, int camp) in Fought(r, engagement))
			{
				if (r.UnitKind(unit) is EUnitKind.Air or EUnitKind.Navy)
				{
					continue;
				}
				fought++;
				int stood = PlaceAt(roads, r, unit, start);
				// One the record makes in the hour after the engagement began - a rising's - stands where it was made; one
				// made there later, deployed into the province as it was fought, was not there as it began and is not drawn.
				if (stood == 0 && FirstPlace(roads, r, unit, start + 1) == place)
				{
					stood = place;
				}
				int from;
				if (camp != attacking)
				{
					if (stood != place)
					{
						continue;
					}
					from = 0;
				}
				else if (beside.Contains(stood) || offshore.Contains(stood))
				{
					from = stood;
				}
				else if (stood == place)
				{
					from = CameFrom(r, carried, unit, place, start);
				}
				else
				{
					continue;
				}
				int index = stacks.FindIndex(s => s.Province == stood && s.Camp == camp && s.From == from);
				if (index < 0)
				{
					stacks.Add(new CStack(stood, camp, from, new List<int> { unit }));
				}
				else
				{
					stacks[index].Units.Add(unit);
				}
			}
			engagements.Add((engagement, fought, stacks));
		}
		var shown = engagements.Aggregate((most, e) => e.Fought > most.Fought ? e : most);
		CWikiRecord.CEngagement at = r.Eng(shown.Number);
		long hour = at.Start;
		int shownAttacking = r.Camp(shown.Number, Attacker);
		// Every province an attack of the battle came from, by the camp that made it, as the engagements came: the shown
		// one's stacks are among them. A stack at sea stands off the coast (CWikiMapOffshore), once for each sea zone. Each
		// is placed at its copy beside the battle's province (CWikiMapSeam.Nearest): a neighbour across the map's seam, or
		// the water off a coast by it, past the map's edge rather than a map's width away.
		CWikiMapPoint target = CWikiMapPoint.Of(map, place);
		var offshorePoints = new Dictionary<int, CWikiMapPoint>();
		CWikiMapPoint Beside(CWikiMapPoint point) => point with { X = CWikiMapSeam.Nearest(point.X, target.X, map.Width) };
		CWikiMapPoint Point(int province) => !map.IsSea(province) ? Beside(CWikiMapPoint.Of(map, province))
			: offshorePoints.TryGetValue(province, out CWikiMapPoint known) ? known : offshorePoints[province] = CWikiMapOffshore.Of(map, place, province);
		var attacks = new List<(int Province, int Camp)>();
		foreach ((int number, _, var stacks) in engagements)
		{
			int attacking = r.Camp(number, Attacker);
			foreach (CStack stack in stacks)
			{
				if (stack.Camp == attacking && stack.From > 0 && !attacks.Contains((stack.From, stack.Camp)))
				{
					attacks.Add((stack.From, stack.Camp));
				}
			}
		}

		List<CWikiMapPoint> sources = attacks.Select(a => Point(a.Province)).ToList();
		// With no attack placed, the box of the province and its neighbours - the short way round where they lie across the seam.
		var about = new[] { place }.Concat(beside).ToList();
		bool aboutAcross = CWikiMapSeam.Cut(map.Shapes, about, map.Width) != 0;
		CWikiMapView View(IReadOnlyList<CWikiMapPoint> also) => attacks.Count > 0
			? Close(target, sources, map.Width, map.Height, also)
			: CWikiMapPainter.View(map.Shapes, about, map.Width, map.Height, ViewMargin, ViewMinWidth, aboutAcross);
		CWikiMapView view = View(Array.Empty<CWikiMapPoint>());
		if (view.Width == 0)
		{
			return null;
		}
		// Attackers in the battle's province stand beside its defenders, AsideCounters counters east, as the view first
		// framed shows a counter; the view then holds them too.
		bool inside = shown.Stacks.Any(s => s.Camp == shownAttacking && s.Province == place);
		CWikiMapPoint aside = CWikiMapPoint.At(target.X + (int)Math.Round(view.Width * CounterShare * AsideCounters), target.Y);
		if (inside && attacks.Count > 0)
		{
			view = View(new[] { aside });
		}
		// Every point as the view shows it: at the copy nearest its middle where it runs across the seam; else on the map
		// between its edges, where a view the map's width shows it.
		bool across = CWikiMapSeam.Crosses(view, map.Width);
		CWikiMapPoint Shown(CWikiMapPoint point) => point with
		{
			X = across ? CWikiMapSeam.Nearest(point.X, view.X + view.Width / 2.0, map.Width) : (point.X % map.Width + map.Width) % map.Width,
		};
		List<string> camp1 = r.CampCountries(battle, Attacker), camp2 = r.CampCountries(battle, Defender);
		string lead1 = camp1.FirstOrDefault() ?? "", lead2 = camp2.FirstOrDefault() ?? "";
		// Each of the war's countries on the side it was on as the engagement shown began.
		Dictionary<string, int> sides = first.War != 0 ? r.SideSpans(first.War).Keys.ToDictionary(t => t, t => r.SideAt(first.War, t, hour)) : new();
		foreach (string tag in camp1)
		{
			sides.TryAdd(tag, sides.GetValueOrDefault(lead1, Attacker));
		}
		foreach (string tag in camp2)
		{
			sides.TryAdd(tag, sides.GetValueOrDefault(lead2, Defender));
		}
		int Side(string holder) => CWikiPocketMap.Side(holder, lead2, lead1, sides) switch
		{
			CWikiPocketMap.EncirclerSide => Attacker,
			CWikiPocketMap.TrappedSide => Defender,
			_ => 0,
		};
		EWikiMapRole Role(int province, string holder) => Side(holder) switch
		{
			Attacker => EWikiMapRole.EncirclerSide,
			Defender => EWikiMapRole.TrappedSide,
			_ => EWikiMapRole.Other,
		};
		CWikiMapShade Shade(string lead, EWikiMapRole role) => lead.Length > 0 && CWikiPocketMap.CountryColour(r, lead) is { } colour ? colour : CWikiMapShade.Of(role);
		CWikiMapShade shade1 = Shade(lead1, EWikiMapRole.EncirclerSide), shade2 = Shade(lead2, EWikiMapRole.TrappedSide);

		// The men under each stack, a hundred a strength point, as the record last counted them before the engagement - at
		// the month's turn - where it counted every unit of the stack then.
		(long turn, Dictionary<int, long> month) = CWikiMapMen.Month(r, hour);
		// The camps as the battle's page names them (CWikiCampName.OfBattle), for the key. The caption's figures are the
		// engagement's shown alone, so it names that engagement's countries by the same rule, each against the whole of the
		// other camp - or the whole camp where that is one faction's, which is as true of any of its countries: "16,995 men of
		// the Axis attacking" where the Slovaks began it. Its attackers may be the battle's second camp, counter-attacking.
		(CWikiCamp key1, CWikiCamp key2) = CWikiCampName.OfBattle(r, battle);
		List<string> began1 = r.EngagementCountries(shown.Number, Attacker), began2 = r.EngagementCountries(shown.Number, Defender);
		List<string> Named(List<string> camp, List<string> other, List<string> began) =>
			began.Count == 0 || CWikiCampName.Faction(r, camp, hour, other).Length > 0 ? camp : began;
		(CWikiCamp men1, CWikiCamp men2) = CWikiCampName.Pair(r, Named(camp1, camp2, began1), Named(camp2, camp1, began2), hour, camp1, camp2);
		bool nouns = CWikiCamp.Nouns(key1, key2, men1, men2);
		// Plainly by its day - the engagement of the most units, or the first where that is it; the stacks' figures and the
		// arrows explain themselves on the picture.
		string caption = w.Text("WIKI_BATTLE_MAP_CAPTION", "The map of the battle as of $DATE$.", ("DATE", w.ShortDate(hour)));
		bool labelled = false;
		var markers = new CWikiMapItems<CWikiMapMarker>();
		var arrows = new CWikiMapItems<CWikiMapArrow>();
		foreach ((int province, int camp, _, List<int> units) in shown.Stacks)
		{
			CWikiMapPoint point = Shown(province == place ? camp == shownAttacking ? aside : target : Point(province));
			long? men = units.All(month.ContainsKey) ? units.Sum(u => month[u]) : null;
			labelled |= men is not null;
			for (int i = 0; i < units.Count; i++)
			{
				markers.Items.Add(new CWikiMapMarker
				{
					At = point,
					Type = r.CounterTypeNow(units[i]),
					Shade = camp == Attacker ? shade1 : shade2,
					Size = CounterSize(r, units[i]),
					Label = i == units.Count - 1 && men is { } sum ? CWikiWords.Figure(sum) : "",
				});
			}
		}
		foreach ((int province, int camp) in attacks)
		{
			arrows.Items.Add(new CWikiMapArrow
			{
				From = Shown(Point(province)), To = Shown(target), Style = EWikiMapArrowStyle.Attack, Shade = camp == Attacker ? shade1 : shade2,
			});
		}

		var scene = new CWikiMapScene { View = view, Mode = EWikiMapMode.Mixed };
		CWikiMapMoment moment = CWikiPocketMap.Moment(caption, hour, CWikiMapPlaces.Of(map).InView(view), map.IsSea,
			province => CWikiPocketMap.HolderAt(r, province, hour), Role, Side);
		// The stacks' figures are the month's turn before it, which the plain caption leaves unsaid.
		if (labelled)
		{
			moment.CaptionHint = w.Text("WIKI_BATTLE_MAP_MEN_HINT",
				"The figure under a stack is its men as last counted before the day shown, on $DATE$: the record counts every unit at the turn of each month.",
				("DATE", w.ShortDate(turn)));
		}
		moment.Layers.Add(arrows);
		moment.Layers.Add(markers);
		scene.Moments.Add(moment);
		CWikiMapMen.AddCountries(r, scene);
		scene.Sides.Add((shade1, key1.Label(nouns)));
		scene.Sides.Add((shade2, key2.Label(nouns)));
		scene.Legend.Add((CWikiMapShade.Of(EWikiMapRole.EncirclerSide), KeySide(w, key1, nouns)));
		scene.Legend.Add((CWikiMapShade.Of(EWikiMapRole.TrappedSide), KeySide(w, key2, nouns)));
		return scene;
	}

	/// <summary>
	/// The close-up about a battle's attacks (<see cref="ArrowCounters"/>): about the box of the points the arrows join, 3:2,
	/// as wide as its nearest arrow asks and as every stack's room asks, the wider, at least <see cref="CloseMinWidth"/>, and
	/// moved inside the map - or, where a point lies past an edge of it, each given at its copy beside the target, left
	/// about the box across the map's seam. <paramref name="also"/>: stacks no arrow leaves - attackers standing beside the
	/// defenders - held in the box with the rest.
	/// </summary>
	public static CWikiMapView Close(CWikiMapPoint target, IReadOnlyList<CWikiMapPoint> sources, int mapWidth, int mapHeight,
		IReadOnlyList<CWikiMapPoint>? also = null)
	{
		if (sources.Count == 0 || mapWidth <= 0 || mapHeight <= 0)
		{
			return default;
		}
		double nearest = sources.Min(s => Math.Sqrt((double)(s.X - target.X) * (s.X - target.X) + (double)(s.Y - target.Y) * (s.Y - target.Y)));
		// Every stack in the box, those of no arrow (also) among them.
		IEnumerable<CWikiMapPoint> boxed = also is null ? sources : sources.Concat(also);
		int minX = Math.Min(target.X, boxed.Min(s => s.X)), maxX = Math.Max(target.X, boxed.Max(s => s.X));
		int minY = Math.Min(target.Y, boxed.Min(s => s.Y)), maxY = Math.Max(target.Y, boxed.Max(s => s.Y));
		// The stacks' room: EdgeCounters counters, each CounterShare of the width, on each side - across and up and down.
		double edge = 2 * EdgeCounters * CounterShare;
		double width = Math.Max(nearest / (ArrowCounters * CounterShare), CloseMinWidth);
		width = Math.Max(width, (maxX - minX + 1) / (1 - edge));
		width = Math.Max(width, (maxY - minY + 1) / (1 / CWikiMapPainter.Aspect - edge));
		double height = width / CWikiMapPainter.Aspect;
		if (height > mapHeight)
		{
			height = mapHeight;
			width = height * CWikiMapPainter.Aspect;
		}
		if (width > mapWidth)
		{
			width = mapWidth;
			height = width / CWikiMapPainter.Aspect;
		}
		double centreX = (minX + maxX + 1) / 2.0, centreY = (minY + maxY + 1) / 2.0;
		int w = Math.Max(1, (int)Math.Round(width)), h = Math.Max(1, (int)Math.Round(height));
		int x = (int)Math.Round(centreX - w / 2.0);
		// A stack past an edge of the map - off a coast by the seam, or a neighbour across it, each at its copy beside the
		// battle: the view is left about the box and runs across the seam, its corner brought inside the map
		// (CWikiMapSeam.Crosses); else it is moved inside the map, which holds the box as well.
		x = w < mapWidth && (minX < 0 || maxX >= mapWidth) ? (x % mapWidth + mapWidth) % mapWidth : Math.Clamp(x, 0, Math.Max(0, mapWidth - w));
		int y = Math.Clamp((int)Math.Round(centreY - h / 2.0), 0, Math.Max(0, mapHeight - h));
		return new CWikiMapView(x, y, w, h);
	}

	/// <summary>A camp's land in the map's key: "Axis side", or around its name, "the Allies' side".</summary>
	private static string KeySide(CWikiWords w, CWikiCamp camp, bool nouns) =>
		CWikiCamp.Text(w, nouns, "WIKI_BATTLE_MAP_KEY_SIDE", "$A$ side", "$P$ side", ("A", camp.Adjective), ("P", camp.Possessive(w)));

	/// <summary>
	/// The units of an engagement and their camps, in the record's order: its <c>battle_unit</c> rows once it has ended,
	/// the losses kept for it while it is fought; a unit on neither side passed over.
	/// </summary>
	public static List<(int Unit, int Camp)> Fought(CWikiRecord r, int engagement)
	{
		var fought = new List<(int, int)>();
		var seen = new HashSet<int>();
		CPlaythroughTable units = r.T("battle_unit");
		int unitColumn = CWikiRecord.C(units, "unit");
		foreach (int row in units.Where(CWikiRecord.C(units, "battle"), engagement))
		{
			int side = r.UnitSide(units, row), unit = units[row, unitColumn];
			if (side is Attacker or Defender && seen.Add(unit))
			{
				fought.Add((unit, r.Camp(engagement, side)));
			}
		}
		foreach ((int unit, _, int side, _) in r.OpenLosses(engagement))
		{
			if (side is Attacker or Defender && seen.Add(unit))
			{
				fought.Add((unit, r.Camp(engagement, side)));
			}
		}
		return fought;
	}

	/// <summary>
	/// Where a unit stood in an hour, as its road tells it: the last province it was made in or moved to by that hour - a
	/// defender that marched in as the battle began is in it - and 0 where it did not yet stand anywhere.
	/// </summary>
	public static int PlaceAt(CWikiRecord r, int unit, long hour)
	{
		int at = 0;
		foreach ((long when, int province) in r.Road(unit))
		{
			if (when > hour)
			{
				break;
			}
			at = province;
		}
		return at;
	}

	/// <summary>
	/// The first province of a unit's road, as <paramref name="roads"/> holds it - where it was made - where the record made
	/// it by <paramref name="until"/>; 0 for none, or one made later: a division deployed into the province days into the
	/// engagement was not there as it began.
	/// </summary>
	private static int FirstPlace(Dictionary<int, (long[] Latest, int[] Provinces)> roads, CWikiRecord r, int unit, long until)
	{
		PlaceAt(roads, r, unit, long.MinValue);
		var road = roads[unit];
		return road.Provinces.Length > 0 && road.Latest[0] <= until ? road.Provinces[0] : 0;
	}

	/// <summary>
	/// Where an attacker standing in the battle's province as an engagement began came from: where it last stood before it
	/// arrived there, where it got there by a landing - off a fleet onto the enemy's ground, or dropped from the air
	/// (<c>unit_carried</c>, landing 1, in that province) - no more than a day before; 0 for one that did not, risen there or
	/// there before the fighting.
	/// </summary>
	public static int CameFrom(CWikiRecord r, CPlaythroughTable carried, int unit, int place, long start)
	{
		int provinceColumn = CWikiRecord.C(carried, "province"), landingColumn = CWikiRecord.C(carried, "landing");
		long landed = long.MinValue;
		foreach (int row in carried.Where(CWikiRecord.C(carried, "unit"), unit))
		{
			long when = carried.Hours[row];
			if (carried[row, landingColumn] == 1 && carried[row, provinceColumn] == place && when <= start && when >= start - CGameState.HoursPerDay)
			{
				landed = Math.Max(landed, when);
			}
		}
		if (landed == long.MinValue)
		{
			return 0;
		}
		// Its road up to the landing, by the hour, and back over its stay in the province.
		List<(long Hour, int Province)> road = r.Road(unit).Where(s => s.Hour <= landed).OrderBy(s => s.Hour).ToList();
		int i = road.Count - 1;
		while (i >= 0 && road[i].Province == place)
		{
			i--;
		}
		return i >= 0 ? road[i].Province : 0;
	}

	/// <summary>
	/// <see cref="PlaceAt(CWikiRecord, int, long)"/> with each unit's road read once into <paramref name="roads"/>: every
	/// step with the latest hour of the steps up to it, so that the step the walk stops before - the first whose hour is
	/// past - is found by halving, the same answer however the record ordered the road.
	/// </summary>
	public static int PlaceAt(Dictionary<int, (long[] Latest, int[] Provinces)> roads, CWikiRecord r, int unit, long hour)
	{
		if (!roads.TryGetValue(unit, out var road))
		{
			List<(long Hour, int Province)> steps = r.Road(unit);
			road = (new long[steps.Count], new int[steps.Count]);
			long latest = long.MinValue;
			for (int i = 0; i < steps.Count; i++)
			{
				latest = Math.Max(latest, steps[i].Hour);
				road.Latest[i] = latest;
				road.Provinces[i] = steps[i].Province;
			}
			roads[unit] = road;
		}
		int low = 0, high = road.Latest.Length;
		while (low < high)
		{
			int middle = (low + high) >>> 1;
			if (road.Latest[middle] > hour)
			{
				high = middle;
			}
			else
			{
				low = middle + 1;
			}
		}
		return low == 0 ? 0 : road.Provinces[low - 1];
	}

	/// <summary>
	/// A unit's counter's size mark, as the game's map gives it (<c>CCounterText.Size</c>), from its kind as the record made it
	/// and, for a division, the brigades it holds now or last held.
	/// </summary>
	public static int CounterSize(CWikiRecord r, int unit) => r.UnitKind(unit) switch
	{
		EUnitKind.Theatre => 5,
		EUnitKind.ArmyGroup => 4,
		EUnitKind.Army => 3,
		EUnitKind.Corps => 2,
		EUnitKind.Division => r.Holding(unit).Count == 1 ? 0 : 1,
		EUnitKind.Navy => 1,
		_ => 0,
	};
}
