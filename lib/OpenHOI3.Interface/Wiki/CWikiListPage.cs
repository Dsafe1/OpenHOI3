using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The list articles (<c>docs/mechanics/wiki.md</c>, section 4): a list, <c>wiki://list/&lt;key&gt;</c> - what it ranks
/// and by what, then its members in a sortable table, ranked, its figure last - and their index, <c>wiki://lists</c>.
/// Made from the same registry as the categories (<see cref="CWikiCategories"/>), their rows the categories' rows.
/// </summary>
public static class CWikiListPage
{
	public static CWikiPage? Build(CWikiCategories categories, string key) => Build(categories, key, null);

	public static CWikiPage? Build(CWikiCategories categories, string key, CWikiAccess? access)
	{
		CWikiRecord r = categories.Record;
		CWikiWords w = r.Words;
		if (CWikiPlaceLists.Build(categories, key) is { } places)
		{
			return places;
		}
		if (categories.ListTitle(key) is not { } title)
		{
			return null;
		}
		var ranked = Ranked(categories, key, access);
		var page = new CWikiPage(new CWikiAddress(EWikiKind.List, key), title)
		{
			Kind = w.Text("WIKI_KIND_LIST", "List"),
		};
		page.Lead.AddRange(Plain(categories.ListSays(key) + " " + (ranked.Count switch
		{
			0 => w.Text("WIKI_LIST_NONE", "There is nothing to rank yet."),
			< CWikiCategories.Most => w.Text("WIKI_LIST_N", "$N$ are ranked.", ("N", CWikiWords.Capital(w.Count(ranked.Count)))),
			_ => w.Text("WIKI_LIST_MOST", "The first $N$ are ranked.", ("N", CWikiWords.Figure(ranked.Count))),
		})));
		if (ranked.Count > 0)
		{
			var section = new CWikiSection(title);
			section.Blocks.Add(new CWikiBlock
			{
				Table = CWikiCategoryPage.Table(categories, ranked.Select(x => x.Member).ToList(), slim: true, categories.ListFigure(key), ranked.Select(x => x.Figure).ToList()),
			});
			page.Sections.Add(section);
		}
		return page;
	}

	/// <summary>Every list, a line each: its title, what it ranks, and who leads it.</summary>
	public static CWikiPage Index(CWikiCategories categories) => Index(categories, null);

	public static CWikiPage Index(CWikiCategories categories, CWikiAccess? access)
	{
		CWikiRecord r = categories.Record;
		CWikiWords w = r.Words;
		var page = new CWikiPage(new CWikiAddress(EWikiKind.Lists, ""), w.Text("WIKI_LISTS_TITLE", "Lists"))
		{
			Kind = w.Text("WIKI_KIND_LISTS", "Index"),
		};
		page.Lead.AddRange(Plain(w.Text("WIKI_LISTS_LEAD", "A collection of lists processed by the in-game data.")));
		var list = new CWikiList();
		foreach (string key in CWikiCategories.ListKeys)
		{
			var ranked = Ranked(categories, key, access);
			var item = new List<CWikiRun> { new(categories.ListTitle(key)!, new CWikiAddress(EWikiKind.List, key)) };
			if (ranked.Count > 0)
			{
				item.Add(new CWikiRun(" — " + w.Text("WIKI_LISTS_LEADER", "led by $NAME$ ($N$)", ("NAME", Name(r, ranked[0].Member)), ("N", CWikiWords.Figure(ranked[0].Figure))), Muted: true));
			}
			list.Items.Add(item);
		}
		CWikiPlaceLists.AddToIndex(categories, list);
		var section = new CWikiSection(w.Text("WIKI_LISTS_SECTION", "Lists"));
		section.Blocks.Add(new CWikiBlock { List = list });
		page.Sections.Add(section);
		CWikiSeaAirLists.AddIndexSection(r, page, access);
		var years = new CWikiSection(w.Text("WIKI_LISTS_YEARS", "Years"));
		years.Text(CWikiYearPage.YearLinks(r));
		page.Sections.Add(years);
		// The other indexes of the Wiki that rank nothing: every trait a commander may have.
		var indexes = new CWikiSection(w.Text("WIKI_LISTS_INDEXES", "Other indexes"));
		var others = new CWikiList();
		others.Items.Add(new List<CWikiRun> { new(CWikiTraitsPage.Title(w), new CWikiAddress(EWikiKind.Traits, "")) });
		others.Items.Add(new List<CWikiRun> { new(w.Text("WIKI_DECISIONS_TITLE", "List of decisions taken"), CWikiDecisionPage.ListAddress) });
		others.Items.AddRange(CWikiTopics.Links(w));
		indexes.Blocks.Add(new CWikiBlock { List = others });
		page.Sections.Add(indexes);
		return page;
	}

	private static IReadOnlyList<(CWikiAddress Member, long Figure)> Ranked(CWikiCategories categories, string key, CWikiAccess? access)
	{
		if (access is null || access.FullAccess)
		{
			return categories.Ranked(key);
		}
		CWikiRecord r = categories.Record;
		var all = new List<(CWikiAddress Member, long Figure)>();
		CWikiAddress Battle(int b) => new(EWikiKind.Battle, b.ToString(CultureInfo.InvariantCulture));
		CWikiAddress Unit(int u) => new(EWikiKind.Unit, u.ToString(CultureInfo.InvariantCulture));
		switch (key)
		{
			case "bloodiest-battles":
				all.AddRange(r.AllBattles()
					.Where(b => r.Eng(b).Kind == ECombatKind.Land && access.BattleAccess(b) == EWikiBattleAccess.Full)
					.Select(b => (Battle(b), r.LandMenLost(b))));
				break;
			case "longest-battles":
				all.AddRange(r.AllBattles().Where(access.IsBattleVisible).Select(b => (Battle(b), r.BattleDays(b))));
				break;
			case "largest-encirclements":
			{
				CPlaythroughTable started = r.T("pocket_started");
				for (int row = 0; row < started.Count; row++)
				{
					int pocket = started[row, CWikiRecord.C(started, "pocket")];
					if (access.IsPocketVisible(pocket))
					{
						all.Add((new CWikiAddress(EWikiKind.Pocket, pocket.ToString(CultureInfo.InvariantCulture)),
							started[row, CWikiRecord.C(started, "men")]));
					}
				}
				break;
			}
			case "commanders-by-victories":
				foreach (int leader in r.State.Leaders.Keys)
				{
					if (!access.IsLeaderVisible(leader))
					{
						continue;
					}
					long won = categories.Led(leader).Count(x => access.BattleAccess(x.Battle) == EWikiBattleAccess.Full && r.Victor(x.Battle) == x.Camp);
					all.Add((new CWikiAddress(EWikiKind.Leader, leader.ToString(CultureInfo.InvariantCulture)), won));
				}
				break;
			case "order-of-merit":
			{
				CPlaythroughTable units = r.T("battle_unit");
				var dealt = new Dictionary<(int Unit, int Battle), long>();
				for (int row = 0; row < units.Count; row++)
				{
					int n = units[row, CWikiRecord.C(units, "battle")];
					int u = units[row, CWikiRecord.C(units, "unit")];
					if (!r.IsEngagement(n) || r.Eng(n).Kind != ECombatKind.Land || !access.IsUnitKnown(u))
					{
						continue;
					}
					int b = r.BattleOf(n);
					string owner = r.Text(units[row, CWikiRecord.C(units, "owner")]);
					if (access.BattleAccess(b) != EWikiBattleAccess.Full && !access.HasFullCountryAccess(owner))
					{
						continue;
					}
					var pair = (u, b);
					dealt[pair] = dealt.GetValueOrDefault(pair) + units[row, CWikiRecord.C(units, "strength_dealt")];
				}
				var thousandths = new Dictionary<int, long>();
				foreach (((int u, int _), long figure) in dealt)
				{
					thousandths[u] = thousandths.GetValueOrDefault(u) + CWikiRecord.Dealt(figure);
				}
				all.AddRange(thousandths.Select(p => (Unit(p.Key), CWikiRecord.Men(p.Value))));
				break;
			}
			case "raiders-by-ships-sunk":
			{
				CPlaythroughTable raids = r.T("convoy_raid");
				var sank = new Dictionary<int, long>();
				for (int row = 0; row < raids.Count; row++)
				{
					int u = raids[row, CWikiRecord.C(raids, "unit")];
					if (!access.IsUnitKnown(u))
					{
						continue;
					}
					string raider = r.Text(raids[row, CWikiRecord.C(raids, "raider")]);
					string convoy = r.Text(raids[row, CWikiRecord.C(raids, "convoy")]);
					if (!access.HasFullCountryAccess(raider) && !access.HasFullCountryAccess(convoy) && raids.Hours[row] > access.KnownUpToHour(raider))
					{
						continue;
					}
					sank[u] = sank.GetValueOrDefault(u) + raids[row, CWikiRecord.C(raids, "escorts_before")] - raids[row, CWikiRecord.C(raids, "escorts_after")]
						+ raids[row, CWikiRecord.C(raids, "transports_before")] - raids[row, CWikiRecord.C(raids, "transports_after")];
				}
				all.AddRange(sank.Select(p => (Unit(p.Key), p.Value)));
				break;
			}
			case "countries-by-men-lost":
			{
				CPlaythroughTable units = r.T("battle_unit");
				var men = new Dictionary<string, long>();
				for (int row = 0; row < units.Count; row++)
				{
					int u = units[row, CWikiRecord.C(units, "unit")];
					if (r.UnitKind(u) is EUnitKind.Air or EUnitKind.Navy)
					{
						continue;
					}
					string owner = r.Text(units[row, CWikiRecord.C(units, "owner")]);
					int n = units[row, CWikiRecord.C(units, "battle")];
					if (r.IsEngagement(n))
					{
						var e = r.Eng(n);
						if (!access.HasFullCountryAccess(owner)
							&& access.BattleAccess(r.BattleOf(n)) != EWikiBattleAccess.Full
							&& (e.Ongoing || e.End > access.KnownUpToHour(owner)))
						{
							continue;
						}
					}
					men[owner] = men.GetValueOrDefault(owner) + units[row, CWikiRecord.C(units, "strength_lost")];
				}
				foreach (int battle in r.AllBattles().Where(b => !r.BattleOver(b)))
				{
					foreach (int n in r.EngagementsOf(battle))
					{
						foreach (var open in r.OpenLosses(n).Where(o => r.UnitKind(o.Unit) is not (EUnitKind.Air or EUnitKind.Navy) && access.HasFullCountryAccess(o.Owner)))
						{
							men[open.Owner] = men.GetValueOrDefault(open.Owner) + open.Lost;
						}
					}
				}
				all.AddRange(men.Where(p => p.Key.Length > 0).Select(p => (new CWikiAddress(EWikiKind.Country, p.Key), CWikiRecord.Men(p.Value))));
				break;
			}
			default:
				return Array.Empty<(CWikiAddress, long)>();
		}
		return all.Where(x => x.Figure > 0).OrderByDescending(x => x.Figure).ThenBy(x => x.Member.Id, StringComparer.Ordinal).Take(CWikiCategories.Most).ToList();
	}

	/// <summary>A member's name as the lists' index says it.</summary>
	private static string Name(CWikiRecord r, CWikiAddress member)
	{
		int.TryParse(member.Id, out int id);
		return member.Kind switch
		{
			EWikiKind.Battle => r.BattleName(id),
			EWikiKind.Leader => r.Leader(id),
			EWikiKind.Unit => r.UnitName(id),
			EWikiKind.Country => r.Country(member.Id),
			EWikiKind.Pocket => r.T("pocket_started").Where(CWikiRecord.C(r.T("pocket_started"), "pocket"), id).FirstOrDefault(-1) is int row and >= 0
				? CWikiPocketPage.Name(r, row) : member.ToString(),
			_ => member.ToString(),
		};
	}
}
