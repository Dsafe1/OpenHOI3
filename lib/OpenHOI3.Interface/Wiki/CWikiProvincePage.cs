using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Text;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A province's page (<c>docs/mechanics/wiki.md</c>, section 4): its owner and holder, ground, victory points, cores and
/// what stands there now - buildings, resources, manpower, leadership; the battles fought on it as a table; and its
/// history as a timeline - the hands it passed through, the pockets named after it, the units lost on it and the events
/// that named it.
/// </summary>
public static class CWikiProvincePage
{
	/// <summary>A history of this many entries or fewer has every year open; a longer one only its latest.</summary>
	private const int AllOpen = 80;

	public static CWikiPage? Build(CWikiRecord r, int id) => Build(r, id, null);

	public static CWikiPage? Build(CWikiRecord r, int id, CWikiAccess? access)
	{
		if (id <= 0 || id >= r.State.Provinces.Count)
		{
			return null;
		}
		CWikiWords w = r.Words;
		bool restricted = access is not null && !access.FullAccess;
		bool canSeeBuildings = !restricted || r.Past || access!.CanSeeProvinceBuildings(id);
		var province = r.State.Province(id);
		string name = r.Province(id);
		string owner = province.Owner?.Value ?? "", controller = province.Controller?.Value ?? "";
		// As of a past day its owner and controller are the record's then (wiki.md, section 9).
		if (r.Past)
		{
			owner = CWikiAsOf.Held(r, "province_owner", "province", id, "to", "from") is { } heldBy ? r.Text(heldBy) : owner;
			controller = CWikiAsOf.Held(r, "province_controller", "province", id, "to", "from") is { } controlledBy ? r.Text(controlledBy) : controller;
		}
		var battles = r.AllBattles().Where(b => r.Eng(b).Province == id && (!restricted || access!.IsBattleVisible(b)))
			.OrderBy(b => r.Eng(b).Start).ThenBy(b => b).ToList();
		var control = r.ControlOf(id);
		CPlaythroughTable removed = r.T("unit_removed"), pockets = r.T("pocket_started");

		var page = new CWikiPage(new CWikiAddress(EWikiKind.Province, id.ToString()), name)
		{
			Kind = province.IsSea ? w.Text("WIKI_KIND_SEA_ZONE", "Sea zone") : w.Text("WIKI_KIND_PROVINCE", "Province"),
			From = owner.Length > 0 ? Join(Plain(w.Text("WIKI_PROVINCE_OF", "A province of ")), Country(r, owner)) : new(),
			Flag = owner.Length > 0 ? owner : null,
			InfoboxTitle = name,
			MapProvince = id,
			// The picture at the top of the game's province window: the province's own where the files have one, else its
			// terrain's - each found as the window finds it, a mod's first.
			Picture = Screens.CProvinceViewText.PicturePath(province),
			PictureOr = Screens.CProvinceViewText.TerrainSprite(province) is { Length: > 0 } sprite ? sprite : null,
		};
		// Where it is, on a map in the infobox under its picture (wiki.md, section 5a).
		Maps.CWikiProvinceMap.AddTo(r, page, id);
		if (owner.Length > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_COUNTRY", "Country"), Value = Country(r, owner) });
		}
		if (controller.Length > 0 && controller != owner)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_HELD_BY", "Occupied by"), Value = Country(r, controller) });
		}
		// Where it lies, by the map's own files: each level a row, none where the files give it none.
		(string inState, string inRegion, string inContinent) = CWikiProvinceRegions.Of(r, id);
		foreach ((string key, string label, string value) in new[] { ("WIKI_INFO_STATE", "State", inState), ("WIKI_INFO_REGION", "Region", inRegion),
			("WIKI_INFO_CONTINENT", "Continent", inContinent) })
		{
			if (value.Length > 0)
			{
				page.Infobox.Add(new CWikiInfoRow { Label = w.Text(key, label), Value = Plain(value) });
			}
		}
		if (province.Terrain is { } terrain && !province.IsSea)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_TERRAIN", "Terrain"), Value = Plain(w.Game(terrain.Name)) });
		}
		if (province.Points > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_POINTS", "Victory points"), Value = Plain(province.Points.ToString()) });
		}
		if (province.Cores.Count > 0 && !r.Past)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_CORES", "Core of"),
				Value = province.Cores.SelectMany((c, i) => i == 0 ? Country(r, c.Value) : Join(Plain("\n"), Country(r, c.Value))).ToList() });
		}
		// What stands there now, as the province view shows it: the buildings every game has - industry, infrastructure,
		// bases, forts, anti-aircraft guns, radar - in the infobox, by the game's name; a mod's others in the statistics.
		// Each its working level, and what is built where some of it is damaged.
		string Level(CBuilding building) => province.BuildingLevel(building) < province.BuildingMaxLevel(building)
			? w.Text("WIKI_BUILDING_DAMAGED", "$NOW$ of $MOST$", ("NOW", CNumberText.Trimmed(province.BuildingLevel(building))), ("MOST", CNumberText.Trimmed(province.BuildingMaxLevel(building))))
			: CNumberText.Trimmed(province.BuildingMaxLevel(building));
		var shown = new HashSet<CBuilding>();
		string[] infobox = { "industry", "infra", "air_base", "naval_base", "land_fort", "coastal_fort", "anti_air", "radar_station" };
		if (!r.Past && !canSeeBuildings)
		{
			if (!province.IsSea)
			{
				page.Infobox.Add(new CWikiInfoRow
				{
					Label = w.Text("WIKI_INFO_BUILDINGS", "Buildings"),
					Value = new List<CWikiRun> { new(w.Text("WIKI_BUILDINGS_FOG", "Unknown (fog of war)"), Muted: true) },
				});
			}
		}
		else
		{
			foreach (string key in infobox)
			{
				if (!r.Past && CBuildingRoles.Find(r.State, key) is { } building && shown.Add(building) && province.BuildingMaxLevel(building) > CFixedPoint.Zero
					&& (w.Has(building.Key) || w.Has(key)))
				{
					page.Infobox.Add(new CWikiInfoRow { Label = w.Game(w.Has(building.Key) ? building.Key : key), Value = Plain(Level(building)) });
				}
			}
		}
		var others = r.Past || !canSeeBuildings
			? new List<CBuilding>()
			: r.State.Buildings.Where(b => !shown.Contains(b) && !infobox.Contains(b.Key) && b.ShowForProvince && w.Has(b.Key) && province.BuildingMaxLevel(b) > CFixedPoint.Zero).ToList();
		var resources = Screens.CProvinceViewText.Resources.Where(g => province.MaxProducing[g.Goods] > CFixedPoint.Zero)
			.Select(g => w.Text("WIKI_RESOURCE", "$NAME$ $N$", ("NAME", w.Game(g.Name)), ("N", CNumberText.Trimmed(province.MaxProducing[g.Goods])))).ToList();
		if (resources.Count > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_RESOURCES", "Resources"), Value = Plain(string.Join("\n", resources)) });
		}
		if (!province.IsSea && province.Manpower > CFixedPoint.Zero && !r.Past)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_MANPOWER", "Manpower"), Value = Plain(CNumberText.Format(CManpower.OfProvince(r.State, province), 2)) });
		}
		if (!province.IsSea && province.Leadership > CFixedPoint.Zero && !r.Past)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_LEADERSHIP", "Leadership"), Value = Plain(CNumberText.Format(CLeadership.OfProvince(province), 2)) });
		}
		if (battles.Count > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_BATTLES", "Battles"), Value = Plain(battles.Count.ToString()) });
		}

		page.Lead.AddRange(province.IsSea
			? w.Runs("WIKI_SEA_LEAD", "$NAME$ is a sea zone. ", ("NAME", Bold(name)))
			: w.Runs("WIKI_PROVINCE_LEAD", "$NAME$ is a province$OF$$POINTS$. ", ("NAME", Bold(name)),
				("OF", owner.Length > 0 ? Join(Plain(w.Text("WIKI_OF", " of ")), Prose(r, owner)) : new()),
				("POINTS", Plain(province.Points > 0 ? w.Text("WIKI_PROVINCE_WORTH", ", worth $N$", ("N", w.Counted(province.Points, "WIKI_N_VICTORY_POINTS", "victory point", "victory points"))) : ""))));
		if (controller.Length > 0 && controller != owner)
		{
			page.Lead.AddRange(w.Runs("WIKI_PROVINCE_HELD", "It is occupied by $C$. ", ("C", Prose(r, controller))));
		}
		string fought = battles.Count == 1 ? w.Text("WIKI_ONE_BATTLE_WAS", "one battle was")
			: w.Text("WIKI_N_BATTLES_WERE", "$N$ battles were", ("N", battles.Count == 0 ? w.Text("WIKI_NUMBER_0", "no") : w.Count(battles.Count)));
		page.Lead.AddRange(Plain(CWikiWords.Capital(province.IsSea
			? w.Text("WIKI_SEA_RECORD", "$B$ fought there.", ("B", fought))
			: w.Text("WIKI_PROVINCE_RECORD", "$B$ fought there, and $HANDS$.", ("B", fought),
				("HANDS", control.Count == 0 ? w.Text("WIKI_NEVER_CHANGED_HANDS", "it never changed hands")
					: w.Text("WIKI_CHANGED_HANDS", "it changed hands $N$", ("N", w.Times(control.Count))))))));

		if (battles.Count > 0)
		{
			bool kinds = battles.Select(b => r.Eng(b).Kind).Distinct().Count() > 1;
			bool land = battles.Any(b => r.Eng(b).Kind == ECombatKind.Land);
			var table = new CWikiTable { Sortable = true, Cap = 15 };
			table.Columns.Add((w.Text("WIKI_COL_BATTLE", "Battle"), false));
			table.Columns.Add((w.Text("WIKI_COL_DATES", "Dates"), false));
			if (kinds)
			{
				table.Columns.Add((w.Text("WIKI_COL_KIND", "Kind"), false));
			}
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_ATTACKERS", "Attackers"), false), (w.Text("WIKI_COL_DEFENDERS", "Defenders"), false), (w.Text("WIKI_COL_VICTOR", "Victor"), false) });
			if (land)
			{
				table.Columns.Add((w.Text("WIKI_COL_MEN_LOST", "Men lost"), true));
			}
			foreach (int battle in battles)
			{
				int victor = r.Victor(battle);
				string a = r.CampCountries(battle, 1).FirstOrDefault() ?? "", d = r.CampCountries(battle, 2).FirstOrDefault() ?? "";
				string v = victor == 1 ? r.Adjective(a) : victor == 2 ? r.Adjective(d) : "–";
				string kind = CWikiWords.Capital(CWikiWarPage.KindName(w, r.Eng(battle).Kind));
				var cells = new List<List<CWikiRun>> { Battle(r, battle), Plain(CWikiUnitPage.Dates(r, battle)) };
				var keys = new List<System.IComparable> { r.BattleName(battle), r.Eng(battle).Start };
				if (kinds)
				{
					cells.Add(Plain(kind));
					keys.Add(kind);
				}
				cells.AddRange(new[] { Country(r, a), Country(r, d), Plain(v) });
				keys.AddRange(new System.IComparable[] { r.Country(a), r.Country(d), v });
				if (land)
				{
					bool hideLosses = restricted && access!.BattleAccess(battle) == EWikiBattleAccess.PublicSummary;
					long men = hideLosses ? 0L : r.LandMenLost(battle);
					cells.Add(hideLosses
						? new List<CWikiRun> { new("?", Muted: true) }
						: Plain(r.Eng(battle).Kind == ECombatKind.Land && !r.LossesOpen(battle) ? CWikiWords.Figure(men) : "–"));
					keys.Add(men);
				}
				table.Rows.Add((cells, false));
				table.Keys.Add(keys.ToArray());
			}
			var section = new CWikiSection(w.Text("WIKI_SECTION_BATTLES", "Battles"));
			section.Blocks.Add(new CWikiBlock { Table = table });
			page.Sections.Add(section);
		}

		// Its history, in order: the hands it passed through, the pockets named after it, the units lost there - not those
		// merged or disbanded, which are no loss - and the events that named it.
		var history = new List<(long Hour, int Order, List<CWikiRun> Runs, string? Detail)>();
		foreach ((long hour, string from, string to) in control)
		{
			history.Add((hour, 0, from.Length > 0
				? w.Runs("WIKI_PASSED_FROM_TO", "Passed from $FROM$ to $TO$", ("FROM", Country(r, from)), ("TO", Country(r, to)))
				: w.Runs("WIKI_PASSED_TO", "Passed to $TO$", ("TO", Country(r, to))), null));
		}
		foreach (int row in pockets.Where(CWikiRecord.C(pockets, "province"), id))
		{
			int pocketId = pockets[row, CWikiRecord.C(pockets, "pocket")];
			if (restricted && !access!.IsPocketVisible(pocketId))
			{
				continue;
			}
			history.Add((pockets[row, CWikiRecord.C(pockets, "formed")], 1, w.Runs("WIKI_POCKET_FORMED", "The $POCKET$ formed", ("POCKET", new List<CWikiRun>
				{ new(CWikiPocketPage.Name(r, row), new CWikiAddress(EWikiKind.Pocket, pocketId.ToString())) })), null));
		}
		for (int row = 0; row < removed.Count; row++)
		{
			var why = (EUnitRemoval)removed[row, CWikiRecord.C(removed, "reason")];
			if (removed[row, CWikiRecord.C(removed, "province")] == id && why is not (EUnitRemoval.Merged or EUnitRemoval.Disbanded or EUnitRemoval.Unknown))
			{
				int unitId = removed[row, CWikiRecord.C(removed, "unit")];
				string unitOwner = r.Text(removed[row, CWikiRecord.C(removed, "owner")]);
				if (restricted && (!access!.IsUnitKnown(unitId)
					|| (!access.HasFullCountryAccess(unitOwner) && removed.Hours[row] > access.KnownUpToHour(unitOwner) && !access.CanSeeProvinceBuildings(id))))
				{
					continue;
				}
				string said = CWikiUnitPage.Why(w, why);
				history.Add((removed.Hours[row], 2, Join(Unit(r, unitId),
					Plain(" " + (said.Length > 0 ? char.ToLowerInvariant(said[0]) + said[1..] : ""))), null));
			}
		}
		// The events that named it, each a link to its page, with the choice made where there was one; a hidden one none.
		foreach ((int fired, var firings) in r.EventFirings())
		{
			if (!CWikiEventPage.HasPage(r, fired))
			{
				continue;
			}
			var declared = r.EventOf(fired)!;
			foreach (CWikiEventFiring f in firings.Where(f => f.Province == id && (!restricted || access!.IsEventFiringVisible(f))))
			{
				var said = Join(Country(r, f.Country), Plain(f.Country.Length > 0 ? ": " : ""),
					new List<CWikiRun> { new(CWikiEventPage.TitleAt(r, declared, f), CWikiEventPage.Address(fired)) });
				if (declared.Options.Count > 1 && f.Option >= 0 && f.Option < declared.Options.Count)
				{
					said.Add(new CWikiRun(" — " + CWikiEventPage.Worded(r, declared.Options[f.Option].Name, f).TrimEnd('.'), Muted: true));
				}
				history.Add((f.Hour, 3, said, null));
			}
		}
		// Its history under the record's years: the timeline, then its owners, the units seen there and its airfield, each a
		// subsection of it.
		var historySection = new CWikiSection(CWikiProvinceHistory.Heading(r));
		if (history.Count > 0)
		{
			var section = historySection;
			var years = history.OrderBy(h => h.Hour).ThenBy(h => h.Order).GroupBy(h => CWikiRecord.DateOf(h.Hour).Year).ToList();
			foreach (var year in years)
			{
				var timeline = new CWikiTimeline();
				foreach (var entry in year)
				{
					timeline.Entries.Add(new CWikiEntry(CWikiWords.DayMonth(w, entry.Hour), entry.Runs, entry.Detail));
				}
				var fold = new CWikiFold
				{
					Label = year.Key.ToString(System.Globalization.CultureInfo.InvariantCulture),
					Count = w.Counted(timeline.Entries.Count, "WIKI_N_ENTRIES", "entry", "entries"),
					Open = history.Count <= AllOpen || year == years[^1],
				};
				fold.Blocks.Add(new CWikiBlock { Timeline = timeline });
				section.Blocks.Add(new CWikiBlock { Fold = fold });
			}
		}
		bool fullProvinceHistory = !restricted || access!.State.SpyCheat || canSeeBuildings
			|| (controller.Length > 0 && access.HasFullCountryAccess(controller));
		if (fullProvinceHistory)
		{
			CWikiProvinceHistory.Add(r, page, id, historySection);
			if (CWikiPlaceLosses.Airfield(r, id) is { } airfield)
			{
				CWikiProvinceHistory.Under(historySection, airfield);
			}
		}
		else if (!province.IsSea && control.Count > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_CHANGED_HANDS", "Changed hands"), Value = Plain(CWikiWords.Capital(w.Times(control.Count))) });
		}
		if (historySection.Blocks.Count > 0)
		{
			page.Sections.Add(historySection);
		}
		// A mod's other buildings there, each its level.
		if (others.Count > 0)
		{
			var table = new CWikiTable { Fit = true };
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_BUILDING", "Building"), false), (w.Text("WIKI_COL_LEVEL", "Level"), true) });
			foreach (CBuilding building in others)
			{
				table.Rows.Add((new List<List<CWikiRun>> { Plain(w.Game(building.Key)), Plain(Level(building)) }, false));
			}
			var section = new CWikiSection(w.Text("WIKI_STAT_OTHER_BUILDINGS", "Other buildings"));
			section.Blocks.Add(new CWikiBlock { Table = table });
			page.Statistics.Add(section);
		}
		if (!restricted || access!.State.SpyCheat || access.ProvinceIntel(id) >= 2)
		{
			CWikiPlaceLosses.AddSeaLosses(r, page, id);
		}
		return page;
	}
}
