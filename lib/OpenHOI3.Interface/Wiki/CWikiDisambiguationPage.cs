using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A disambiguation page, <c>wiki://disambiguation/&lt;name&gt;</c> (<c>docs/mechanics/wiki.md</c>, section 4): "Berlin may
/// refer to:" and the pages named so exactly, a bullet each - its link and what tells it from the others (a province's
/// owner, a battle's kind, year and victor, a unit's country and kind) - under a heading of their kind where there are
/// several kinds.
/// </summary>
public static class CWikiDisambiguationPage
{
	/// <summary>
	/// The page for a name, from the pages a search found named it exactly (<see cref="CWiki"/>): each its address, name, kind
	/// and its kind's heading, best first. Null where fewer than one page has the name. Its title the first page's name, or
	/// <paramref name="title"/> where the pages share a name none of them is titled - battles' bare name, "Battle of Dolo",
	/// the search's index made (<see cref="CWiki"/>) after the pages are found.
	/// </summary>
	/// <param name="describedFrom">
	/// The record each page is described from, where it is not <paramref name="r"/>: under the Wiki's fog of war the record
	/// cut at the day the reader sees that page at, so that a division's "lost in 1941, last led by ..." or a battle's
	/// victor is what its own page says, not what befell it since.
	/// </param>
	public static CWikiPage? Build(CWikiRecord r, string name, IReadOnlyList<(CWikiAddress Address, string Name, string Kind, string Heading)> pages, string? title = null,
		Func<CWikiAddress, CWikiRecord>? describedFrom = null)
	{
		CWikiWords w = r.Words;
		if (pages.Count == 0)
		{
			return null;
		}
		title ??= pages[0].Name;
		var page = new CWikiPage(new CWikiAddress(EWikiKind.Disambiguation, name), title)
		{
			Kind = w.Text("WIKI_KIND_DISAMBIGUATION", "Disambiguation"),		};
		page.Lead.AddRange(w.Runs("WIKI_MAY_REFER", "$NAME$ may refer to:", ("NAME", Bold(title))));
		var kinds = pages.GroupBy(p => p.Heading).ToList();
		var section = new CWikiSection(kinds.Count == 1 ? kinds[0].Key : w.Text("WIKI_DISAMBIGUATION_PAGES", "Pages"));
		foreach (var kind in kinds)
		{
			if (kinds.Count > 1)
			{
				section.Blocks.Add(new CWikiBlock { Subheading = kind.Key });
			}
			var list = new CWikiList();
			// Units and ships of one name in the order they were raised, as an encyclopedia lists the bearers of a ship's name.
			foreach (var p in kind.OrderBy(p => p.Address.Kind switch
			{
				EWikiKind.Unit when int.TryParse(p.Address.Id, out int u) => CWikiNamesakes.Made(r, u),
				EWikiKind.Ship when int.TryParse(p.Address.Id, out int s) => CWikiNamesakes.ShipMade(r, s).Hour,
				_ => 0,
			}))
			{
				var item = new List<CWikiRun> { new(p.Name, p.Address) };
				string about = Describe(describedFrom?.Invoke(p.Address) ?? r, p.Address, p.Kind);
				if (about.Length > 0)
				{
					item.Add(CWikiRun.Plain(", " + about));
				}
				list.Items.Add(item);
			}
			section.Blocks.Add(new CWikiBlock { List = list });
		}
		section.Text(w.Runs("WIKI_DISAMBIGUATION_SEARCH", "Every page whose name holds “$NAME$” is in $SEARCH$.", ("NAME", Plain(title)),
			("SEARCH", new List<CWikiRun> { new(w.Text("WIKI_DISAMBIGUATION_SEARCH_LINK", "a search"), new CWikiAddress(EWikiKind.Search, name)) })));
		page.Sections.Add(section);
		return page;
	}

	/// <summary>What tells a page from its namesakes, after its link: "a province of Germany", "a land battle of 1940, German victory".</summary>
	public static string Describe(CWikiRecord r, CWikiAddress address, string kind)
	{
		CWikiWords w = r.Words;
		int.TryParse(address.Id, NumberStyles.None, CultureInfo.InvariantCulture, out int id);
		// A unit or a ship by its country and the year it was raised, and lost (bearers of a name, the memorial's).
		if (CWikiNamesakes.Describe(r, address) is { } bearer)
		{
			return bearer;
		}
		switch (address.Kind)
		{
			case EWikiKind.Province when id > 0 && id < r.State.Provinces.Count:
			{
				var province = r.State.Province(id);
				string owner = province.Owner?.Value ?? "";
				// Where it lies, which tells apart two of one name and one owner: "a province of the USA, in East Germany".
				string where = province.IsSea ? "" : CWikiProvinceRegions.Where(r, id);
				return province.IsSea ? w.Text("WIKI_DESCRIBE_SEA", "a sea zone")
					: owner.Length > 0 && where.Length > 0 ? w.Text("WIKI_DESCRIBE_PROVINCE_OF_IN", "a province of $C$, in $WHERE$", ("C", CWikiWarPage.NameText(r, owner)), ("WHERE", where))
					: owner.Length > 0 ? w.Text("WIKI_DESCRIBE_PROVINCE_OF", "a province of $C$", ("C", CWikiWarPage.NameText(r, owner)))
					: where.Length > 0 ? w.Text("WIKI_DESCRIBE_PROVINCE_IN", "a province in $WHERE$", ("WHERE", where))
					: w.Text("WIKI_DESCRIBE_PROVINCE", "a province");
			}
			case EWikiKind.Battle when r.IsEngagement(id):
			{
				var e = r.Eng(id);
				string kindName = CWikiWarPage.KindName(w, e.Kind), year = CWikiRecord.DateOf(e.Start).Year.ToString(CultureInfo.InvariantCulture);
				// The victory as the battle's infobox gives it, its grade lower-cased within the line: "decisive Axis victory".
				int battle = r.BattleOf(id), victor = r.Victor(battle);
				string result = CWikiBattlesPage.VictorName(r, id).ToLowerInvariant();
				if (victor != 0)
				{
					(CWikiCamp one, CWikiCamp other) = CWikiCampName.OfBattle(r, battle);
					result = CWikiBattleGrade.Phrase(r, battle, victor == 1 ? one : other);
				}
				return e.Kind is OpenHOI3.Sim.Combat.ECombatKind.Land or OpenHOI3.Sim.Combat.ECombatKind.Naval or OpenHOI3.Sim.Combat.ECombatKind.Air
					? w.Text("WIKI_DESCRIBE_BATTLE", "$A$ $KIND$ battle of $YEAR$, $RESULT$", ("A", w.A(kindName)), ("KIND", kindName), ("YEAR", year), ("RESULT", result))
					: w.Text("WIKI_DESCRIBE_ATTACK", "$A$ $KIND$ of $YEAR$, $RESULT$", ("A", w.A(kindName)), ("KIND", kindName), ("YEAR", year), ("RESULT", result));
			}
			case EWikiKind.Leader when r.State.Leaders.TryGetValue(id, out var leader):
				return w.Text("WIKI_DESCRIBE_LEADER", "a commander of the $ADJ$ $SERVICE$", ("ADJ", r.Adjective(CWikiAsOf.LeaderCountry(r, leader))),
					("SERVICE", CWikiWarPage.Service(w, leader.Type)));
			case EWikiKind.Unit:
			{
				CPlaythroughTable created = r.T("unit_created");
				int made = created.Where(CWikiRecord.C(created, "unit"), id).FirstOrDefault(-1);
				string owner = made < 0 ? "" : r.Text(created[made, CWikiRecord.C(created, "owner")]);
				string adjective = r.Adjective(owner), what = CWikiUnitPage.KindName(w, r.UnitKind(id));
				return w.Text("WIKI_DESCRIBE_UNIT", "$A$ $ADJ$ $KIND$", ("A", w.A(adjective)), ("ADJ", adjective), ("KIND", what)).Trim();
			}
			case EWikiKind.Ship:
			{
				string type = r.Brigade(id).Type;
				return type.Length > 0 ? w.Text("WIKI_DESCRIBE_SHIP", "a ship, $TYPE$", ("TYPE", w.Game(type))) : w.Text("WIKI_DESCRIBE_SHIP_ONLY", "a ship");
			}
			case EWikiKind.Pocket:
			{
				CPlaythroughTable started = r.T("pocket_started");
				int row = started.Where(CWikiRecord.C(started, "pocket"), id).FirstOrDefault(-1);
				return row < 0 ? "" : w.Text("WIKI_DESCRIBE_POCKET", "an encirclement of $ADJ$ forces, $YEAR$",
					("ADJ", r.Adjective(r.Text(started[row, CWikiRecord.C(started, "country")]))),
					("YEAR", CWikiRecord.DateOf(started[row, CWikiRecord.C(started, "formed")]).Year.ToString(CultureInfo.InvariantCulture)));
			}
			case EWikiKind.Event when r.EventFirings().TryGetValue(id, out var firings):
			{
				var countries = firings.Select(f => f.Country).Where(t => t.Length > 0).Distinct().ToList();
				string year = CWikiRecord.DateOf(firings[0].Hour).Year.ToString(CultureInfo.InvariantCulture);
				return countries.Count == 1
					? w.Text("WIKI_DESCRIBE_EVENT_OF", "an event of $C$, $YEAR$", ("C", CWikiWarPage.NameText(r, countries[0])), ("YEAR", year))
					: w.Text("WIKI_DESCRIBE_EVENT", "an event first fired in $YEAR$", ("YEAR", year));
			}
			case EWikiKind.Decision when r.DecisionTakings().TryGetValue(address.Id, out var takings):
			{
				List<string> countries = CWikiDecisionPage.Countries(takings);
				string year = CWikiRecord.DateOf(takings[0].Hour).Year.ToString(CultureInfo.InvariantCulture);
				return countries.Count == 1
					? w.Text("WIKI_DESCRIBE_DECISION_OF", "a decision of $C$, $YEAR$", ("C", CWikiWarPage.NameText(r, countries[0])), ("YEAR", year))
					: w.Text("WIKI_DESCRIBE_DECISION", "a decision first taken in $YEAR$", ("YEAR", year));
			}
			case EWikiKind.Minister:
			{
				string tag = address.Id.Split('-')[0];
				return w.Text("WIKI_DESCRIBE_MINISTER", "a politician of $C$", ("C", CWikiWarPage.NameText(r, tag)));
			}
			default:
				return kind.ToLowerInvariant();
		}
	}
}
