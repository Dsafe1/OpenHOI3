using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Interface.Wiki;

/// <summary>The runs a page names things by: a country with its flag, a battle, a leader, a unit, a war - each a link to its page.</summary>
public static class CWikiLinks
{
	public static List<CWikiRun> Country(CWikiRecord r, string tag) => string.IsNullOrEmpty(tag)
		? new List<CWikiRun>()
		: new List<CWikiRun> { new CWikiRun(r.Country(tag), new CWikiAddress(EWikiKind.Country, tag), Flag: tag) };

	public static List<CWikiRun> Battle(CWikiRecord r, int battle) =>
		new() { new CWikiRun(r.BattleName(battle), new CWikiAddress(EWikiKind.Battle, r.BattleOf(battle).ToString())) };

	public static List<CWikiRun> Leader(CWikiRecord r, int leader) =>
		new() { new CWikiRun(r.Leader(leader), new CWikiAddress(EWikiKind.Leader, leader.ToString())) };

	public static List<CWikiRun> Unit(CWikiRecord r, int unit) =>
		new() { new CWikiRun(r.UnitName(unit), new CWikiAddress(EWikiKind.Unit, unit.ToString())) };

	public static List<CWikiRun> War(CWikiRecord r, int war) =>
		new() { new CWikiRun(r.WarName(war), new CWikiAddress(EWikiKind.War, war.ToString())) };

	public static List<CWikiRun> Province(CWikiRecord r, int province) => province <= 0
		? new List<CWikiRun>()
		: new List<CWikiRun> { new CWikiRun(r.Province(province), new CWikiAddress(EWikiKind.Province, province.ToString())) };

	public static List<CWikiRun> Ship(CWikiRecord r, int ship) =>
		new() { new CWikiRun(r.ShipName(ship), new CWikiAddress(EWikiKind.Ship, ship.ToString())) };

	public static List<CWikiRun> Minister(CWikiRecord r, string tag, int minister) =>
		r.State.Country(new OpenHOI3.Sim.Countries.CCountryTag(tag))?.Ministers.TryGetValue(minister, out var m) == true
			? new() { new CWikiRun(m!.Name, CWikiMinisterPage.Address(tag, minister)) }
			: new() { CWikiRun.Plain($"#{minister}") };

	/// <summary>A country's name as a link with no flag, and no "the".</summary>
	public static List<CWikiRun> CountryName(CWikiRecord r, string tag) => new() { new CWikiRun(r.Country(tag), new CWikiAddress(EWikiKind.Country, tag)) };

	/// <summary>A country as running text names it: a link with no flag, "the" before a name that takes one.</summary>
	public static List<CWikiRun> Prose(CWikiRecord r, string tag) => string.IsNullOrEmpty(tag)
		? new List<CWikiRun>()
		: r.TakesThe(tag) ? Join(Plain(r.Words.Text("WIKI_THE", "the") + " "), CountryName(r, tag)) : CountryName(r, tag);

	/// <summary>
	/// Runs that begin a sentence, the first letter of their first words a capital: "The Spanish Republic was the first".
	/// A link's text is a name - a commander's, a unit's, a country's - and keeps its own spelling, as the page it links to
	/// and a table's title give it: "von Manstein fought most often beside Böhme", never "Von Manstein" beside a row of "von
	/// Manstein against Böhme". The runs given are left as they were.
	/// </summary>
	public static List<CWikiRun> Capitalised(List<CWikiRun> runs)
	{
		var copy = runs.ToList();
		int first = copy.FindIndex(run => run.Text.Length > 0);
		if (first >= 0 && copy[first].Link is null)
		{
			copy[first] = copy[first] with { Text = CWikiWords.Capital(copy[first].Text) };
		}
		return copy;
	}

	/// <summary>Runs in bold, as a timeline marks what stands out.</summary>
	public static List<CWikiRun> Strong(List<CWikiRun> runs) => runs.Select(x => x with { Bold = true }).ToList();

	public static List<CWikiRun> Plain(string text) => new() { CWikiRun.Plain(text) };

	public static List<CWikiRun> Bold(string text) => new() { new CWikiRun(text, Bold: true) };

	/// <summary>Several things in a list: "A, B and C", each its own runs.</summary>
	public static List<CWikiRun> List(CWikiWords w, IEnumerable<List<CWikiRun>> items)
	{
		List<List<CWikiRun>> all = items.ToList();
		var runs = new List<CWikiRun>();
		for (int i = 0; i < all.Count; i++)
		{
			if (i > 0)
			{
				runs.Add(CWikiRun.Plain(i == all.Count - 1 ? w.Text("WIKI_LIST_AND", " and ") : ", "));
			}
			runs.AddRange(all[i]);
		}
		return runs;
	}

	/// <summary>Runs one after another, each list's.</summary>
	public static List<CWikiRun> Join(params List<CWikiRun>[] parts) => parts.SelectMany(p => p).ToList();

	/// <summary>Countries one under another, as an infobox lists them.</summary>
	public static List<CWikiRun> Lines(CWikiRecord r, IEnumerable<string> tags) =>
		tags.Select((tag, i) => i == 0 ? Country(r, tag) : Join(Plain("\n"), Country(r, tag))).SelectMany(x => x).ToList();

	/// <summary>A leader's trait by its key, named as the game names it, a link to its page.</summary>
	public static List<CWikiRun> Trait(CWikiRecord r, string key) => new() { new CWikiRun(r.Words.TraitName(key), CWikiTraitPage.Address(key)) };

	/// <summary>A leader's traits, each a link, with <paramref name="between"/> between them: a line each, or ", ".</summary>
	public static List<CWikiRun> Traits(CWikiRecord r, IEnumerable<OpenHOI3.Sim.Leaders.CTrait> traits, string between) =>
		traits.Select((trait, i) => i == 0 ? Trait(r, trait.Key) : Join(Plain(between), Trait(r, trait.Key))).SelectMany(x => x).ToList();
}
