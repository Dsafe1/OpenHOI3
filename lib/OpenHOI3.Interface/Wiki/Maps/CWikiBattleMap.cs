using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Map;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// A land battle's map, the picture at the top of its infobox (<c>docs/mechanics/wiki.md</c>, sections 4 and 5a): a
/// close-up of its province and its neighbours as its first engagement began - each side's land shaded, each unit of
/// that engagement as its counter in the province it stood in as it began, the defenders in the battle's province
/// and the attackers beside it, an arrow from each province the attack came from, and each side's men in the caption.
/// </summary>
public static class CWikiBattleMap
{
	/// <summary>The sides as the scene numbers them: the attacker's, the battle's first camp, and the defender's.</summary>
	public const int Attacker = 1, Defender = 2;

	/// <summary>
	/// The close-up: the box of the battle's province and its land neighbours, a tenth of it more on each side, 3:2, and at
	/// least 60 map pixels wide - near enough for a stack of counters to stand clear in a province.
	/// </summary>
	public const double ViewMargin = 0.1;
	public const int ViewMinWidth = 60;

	/// <summary>
	/// The scene of a battle, by its number or one of its engagements', or null for one that is not on land, or where the
	/// Wiki has no map: one moment, its first engagement's first hour.
	/// </summary>
	public static CWikiMapScene? Scene(CWikiRecord r, int battle)
	{
		if (r.Map is not { } map || !r.IsEngagement(battle))
		{
			return null;
		}
		battle = r.BattleOf(battle);
		int engagement = r.EngagementsOf(battle)[0];
		CWikiRecord.CEngagement first = r.Eng(engagement);
		int place = first.Province;
		if (first.Kind != ECombatKind.Land || place <= 0 || place >= map.Shapes.Count || map.Shapes[place].IsEmpty || map.IsSea(place))
		{
			return null;
		}
		CWikiWords w = r.Words;
		long hour = first.Start;
		var beside = new HashSet<int>(map.Neighbours[place].Where(n => n > 0 && n < map.Shapes.Count && !map.IsSea(n)));

		// The units of the first engagement, each where it stood as it began: a defender in the battle's
		// province, an attacker beside it. One elsewhere then joined it later, from a place the record does not tie to it.
		var stacks = new List<(int Province, int Camp, List<int> Units)>();
		foreach ((int unit, int camp) in Fought(r, engagement))
		{
			if (r.UnitKind(unit) is EUnitKind.Air or EUnitKind.Navy)
			{
				continue;
			}
			int stood = PlaceAt(r, unit, hour);
			if (camp == Defender ? stood != place : !beside.Contains(stood))
			{
				continue;
			}
			int index = stacks.FindIndex(s => s.Province == stood && s.Camp == camp);
			if (index < 0)
			{
				stacks.Add((stood, camp, new List<int> { unit }));
			}
			else
			{
				stacks[index].Units.Add(unit);
			}
		}

		CWikiMapView view = CWikiMapPainter.View(map.Shapes, new[] { place }.Concat(beside), map.Width, map.Height, ViewMargin, ViewMinWidth);
		if (view.Width == 0)
		{
			return null;
		}
		List<string> camp1 = r.CampCountries(battle, Attacker), camp2 = r.CampCountries(battle, Defender);
		string lead1 = camp1.FirstOrDefault() ?? "", lead2 = camp2.FirstOrDefault() ?? "";
		// Each of the war's countries on the side it was on as the battle began.
		Dictionary<string, int> sides = first.War != 0 ? r.SideSpans(first.War).Keys.ToDictionary(t => t, t => r.SideAt(first.War, t, first.Start)) : new();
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

		// The men under each stack, a hundred a strength point, as the record last counted them before the battle - at the
		// month's turn - where it counted every unit of the stack then.
		(long turn, Dictionary<int, long> month) = CWikiMapMen.Month(r, hour);
		// The camps as the battle's page names them (CWikiCampName.OfBattle), for the key. The caption's figures are its first
		// engagement's alone, so it names the countries of that engagement by the same rule, each against the whole of the
		// other camp - or the whole camp where that is one faction's, which is as true of any of its countries: "16,995 men of
		// the Axis attacking" where the Slovaks began it.
		(CWikiCamp key1, CWikiCamp key2) = CWikiCampName.OfBattle(r, battle);
		List<string> began1 = r.EngagementCountries(engagement, Attacker), began2 = r.EngagementCountries(engagement, Defender);
		List<string> Named(List<string> camp, List<string> other, List<string> began) =>
			began.Count == 0 || CWikiCampName.Faction(r, camp, hour, other).Length > 0 ? camp : began;
		(CWikiCamp men1, CWikiCamp men2) = CWikiCampName.Pair(r, Named(camp1, camp2, began1), Named(camp2, camp1, began2), hour, camp1, camp2);
		bool nouns = CWikiCamp.Nouns(key1, key2, men1, men2);
		string caption = CWikiCamp.Text(w, nouns, "WIKI_BATTLE_MAP_CAPTION", "As it began, $DATE$: $A$ $ADJ_A$ men attacking, $D$ $ADJ_D$ defending",
			"As it began, $DATE$: $A$ men of $N_A$ attacking, $D$ men of $N_D$ defending",
			("DATE", w.ShortDate(hour)), ("A", CWikiWords.Figure(first.AttackerStrength / 10)), ("ADJ_A", men1.Adjective), ("N_A", men1.Noun),
			("D", CWikiWords.Figure(first.DefenderStrength / 10)), ("ADJ_D", men2.Adjective), ("N_D", men2.Noun));
		var markers = new CWikiMapItems<CWikiMapMarker>();
		var arrows = new CWikiMapItems<CWikiMapArrow>();
		bool labelled = false;
		foreach ((int province, int camp, List<int> units) in stacks)
		{
			CWikiMapPoint at = CWikiMapPoint.Of(map, province);
			long? men = units.All(month.ContainsKey) ? units.Sum(u => month[u]) : null;
			labelled |= men is not null;
			for (int i = 0; i < units.Count; i++)
			{
				markers.Items.Add(new CWikiMapMarker
				{
					At = at,
					Type = r.CounterTypeNow(units[i]),
					Shade = camp == Attacker ? shade1 : shade2,
					Size = CounterSize(r, units[i]),
					Label = i == units.Count - 1 && men is { } sum ? CWikiWords.Figure(sum) : "",
				});
			}
			if (camp == Attacker && !arrows.Items.Any(a => a.From.Province == province))
			{
				arrows.Items.Add(new CWikiMapArrow { From = at, To = CWikiMapPoint.Of(map, place), Style = EWikiMapArrowStyle.Attack, Shade = shade1 });
			}
		}
		if (stacks.Count > 0)
		{
			caption += labelled
				? w.Text("WIKI_BATTLE_MAP_UNITS_MEN", ". The counters: every unit of its first engagement where it stood then, each stack's men as of $DATE$",
					("DATE", w.ShortDate(turn)))
				: w.Text("WIKI_BATTLE_MAP_UNITS", ". The counters: every unit of its first engagement where it stood then");
		}

		var scene = new CWikiMapScene { View = view, Mode = EWikiMapMode.Mixed };
		CWikiMapMoment moment = CWikiPocketMap.Moment(caption, hour, CWikiMapMen.InView(map, view), map.IsSea,
			province => CWikiPocketMap.HolderAt(r, province, hour), Role, Side);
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
