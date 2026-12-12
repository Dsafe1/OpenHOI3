using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// Every trait a commander may have, <c>wiki://traits</c> (<c>docs/mechanics/wiki.md</c>, section 4): a sortable table in
/// the order of <c>common/traits.txt</c> - each trait a link to its page, its services, the battles that earn it, what it
/// does, how many commanders have it now and how often it has been earned in this playthrough.
/// </summary>
public static class CWikiTraitsPage
{
	public static readonly CWikiAddress Address = new(EWikiKind.Traits, "");

	public static string Title(CWikiWords w) => w.Text("WIKI_TRAITS_TITLE", "Traits of commanders");

	public static CWikiPage Build(CWikiRecord r, CWikiAccess access)
	{
		CWikiWords w = r.Words;
		var page = new CWikiPage(Address, Title(w))
		{
			Kind = w.Text("WIKI_KIND_TRAITS", "Index"),		};
		// Who has each now, and how often each was earned: one pass over the record and one over the leaders - counted, as
		// the trait's own page lists them, of only the commanders and earnings the reader may know (wiki.md, section 10).
		var earned = new Dictionary<string, int>();
		var earnedAt = new Dictionary<(int Leader, string Key), long>();
		CPlaythroughTable table = r.T("leader_trait");
		for (int row = 0; row < table.Count; row++)
		{
			string key = r.Text(table[row, CWikiRecord.C(table, "trait")]);
			int leader = table[row, CWikiRecord.C(table, "leader")];
			earnedAt.TryAdd((leader, key), table.Hours[row]);
			if (CWikiTraitPage.EarningKnown(r, access, leader, table.Hours[row]))
			{
				earned[key] = earned.GetValueOrDefault(key) + 1;
			}
		}
		var held = new Dictionary<string, int>();
		foreach (CLeader leader in r.State.Leaders.Values)
		{
			foreach (string key in leader.Traits.Select(t => t.Key).Distinct())
			{
				if (CWikiTraitPage.HolderKnown(r, access, leader, earnedAt.GetValueOrDefault((leader.Id, key), -1)))
				{
					held[key] = held.GetValueOrDefault(key) + 1;
				}
			}
		}
		var traits = r.State.Traits.DistinctBy(t => t.Key).ToList();
		int gainable = traits.Count(t => CWikiTraitPage.Gainable(r.State, t).Count > 0);
		int heldNow = traits.Count(t => held.ContainsKey(t.Key));
		page.Lead.AddRange(Plain(w.Text("WIKI_TRAITS_LEAD", "The game knows $N$ a commander may have: $G$ earned in battle, the rest only as a commander's history gives them. ",
			("N", w.Counted(traits.Count, "WIKI_N_TRAITS", "trait", "traits")), ("G", w.CountNone(gainable)))
			+ heldNow switch
			{
				0 => w.Text("WIKI_TRAITS_HELD_NONE", "No commander has any now."),
				1 => w.Text("WIKI_TRAITS_HELD_ONE", "One of them is held by a commander now."),
				_ => w.Text("WIKI_TRAITS_HELD", "$N$ of them are held by a commander now.", ("N", CWikiWords.Capital(w.Count(heldNow)))),
			}));

		var grid = new CWikiTable { Sortable = true, Cap = 25 };
		grid.Columns.AddRange(new[] { (w.Text("WIKI_COL_TRAIT", "Trait"), false), (w.Text("WIKI_COL_SERVICES", "Services"), false),
			(w.Text("WIKI_COL_EARNED_IN_BATTLE", "Earned in battle"), false), (w.Text("WIKI_COL_EFFECTS", "Effects"), false),
			(w.Text("WIKI_COL_HELD_NOW", "Held now"), true), (w.Text("WIKI_COL_EARNED_IN_PLAY", "Earned in play"), true) });
		List<CWikiRun> Dash() => new() { new CWikiRun("–", Muted: true) };
		foreach (CTrait trait in traits)
		{
			List<string> services = CWikiTraitPage.Services(w, trait);
			string serves = services.Count == 3 ? w.Text("WIKI_TRAIT_ALL_SERVICES", "All") : CWikiWords.Capital(string.Join(", ", services));
			string battles = string.Join("\n", CWikiTraitPage.Gainable(r.State, trait).Select(g => CWikiTraitEarning.Short(w, g)));
			string effects = string.Join("; ", CWikiTraitPage.Effects(w, trait));
			int now = held.GetValueOrDefault(trait.Key), times = earned.GetValueOrDefault(trait.Key);
			grid.Rows.Add((new List<List<CWikiRun>>
			{
				Trait(r, trait.Key), serves.Length > 0 ? Plain(serves) : Dash(), battles.Length > 0 ? Plain(battles) : Dash(), effects.Length > 0 ? Plain(effects) : Dash(),
				now > 0 ? new() { new CWikiRun(CWikiWords.Figure(now), new CWikiAddress(EWikiKind.Category, CWikiTraitPage.CategoryKey(trait.Key))) } : Dash(),
				times > 0 ? Plain(CWikiWords.Figure(times)) : Dash(),
			}, false));
			grid.Keys.Add(new IComparable[] { w.TraitName(trait.Key), serves, battles.Length > 0 ? battles : "￿", effects, now, times });
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_TRAITS", "Traits") + " (" + CWikiWords.Figure(traits.Count) + ")");
		section.Blocks.Add(new CWikiBlock
		{
			Table = grid,
			Hint = w.Text("WIKI_NOTE_TRAITS", "Services: the commanders it is meant for, which only a battle's earning asks; effects as the trait's tooltip words them."),
		});
		page.Sections.Add(section);
		return page;
	}
}
