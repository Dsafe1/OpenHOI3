using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Interface.Pedia;

/// <summary>The runs a page names things by: a country with its flag, a battle, a leader, a unit, a war - each a link to its page.</summary>
public static class CPediaLinks
{
	public static List<CPediaRun> Country(CPediaRecord r, string tag) => string.IsNullOrEmpty(tag)
		? new List<CPediaRun>()
		: new List<CPediaRun> { new CPediaRun(r.Country(tag), new CPediaAddress(EPediaKind.Country, tag), Flag: tag) };

	public static List<CPediaRun> Battle(CPediaRecord r, int battle) =>
		new() { new CPediaRun(r.BattleName(battle), new CPediaAddress(EPediaKind.Battle, r.BattleOf(battle).ToString())) };

	public static List<CPediaRun> Leader(CPediaRecord r, int leader) =>
		new() { new CPediaRun(r.Leader(leader), new CPediaAddress(EPediaKind.Leader, leader.ToString())) };

	public static List<CPediaRun> Unit(CPediaRecord r, int unit) =>
		new() { new CPediaRun(r.UnitName(unit), new CPediaAddress(EPediaKind.Unit, unit.ToString())) };

	public static List<CPediaRun> War(CPediaRecord r, int war) =>
		new() { new CPediaRun(r.WarName(war), new CPediaAddress(EPediaKind.War, war.ToString())) };

	public static List<CPediaRun> Province(CPediaRecord r, int province) => province <= 0
		? new List<CPediaRun>()
		: new List<CPediaRun> { new CPediaRun(r.Province(province), new CPediaAddress(EPediaKind.Province, province.ToString())) };

	public static List<CPediaRun> Ship(CPediaRecord r, int ship) =>
		new() { new CPediaRun(r.ShipName(ship), new CPediaAddress(EPediaKind.Ship, ship.ToString())) };

	public static List<CPediaRun> Minister(CPediaRecord r, string tag, int minister) =>
		r.State.Country(new OpenHOI3.Sim.Countries.CCountryTag(tag))?.Ministers.TryGetValue(minister, out var m) == true
			? new() { new CPediaRun(m!.Name, CPediaMinisterPage.Address(tag, minister)) }
			: new() { CPediaRun.Plain($"#{minister}") };

	/// <summary>A country as running text names it: a link with no flag, "the" before a name that takes one.</summary>
	public static List<CPediaRun> Prose(CPediaRecord r, string tag) => string.IsNullOrEmpty(tag)
		? new List<CPediaRun>()
		: r.TakesThe(tag)
			? new List<CPediaRun> { CPediaRun.Plain(r.Words.Text("OHP_THE", "the") + " "), new CPediaRun(r.Country(tag), new CPediaAddress(EPediaKind.Country, tag)) }
			: new List<CPediaRun> { new CPediaRun(r.Country(tag), new CPediaAddress(EPediaKind.Country, tag)) };

	public static List<CPediaRun> Plain(string text) => new() { CPediaRun.Plain(text) };

	public static List<CPediaRun> Bold(string text) => new() { new CPediaRun(text, Bold: true) };

	/// <summary>Several things in a list: "A, B and C", each its own runs.</summary>
	public static List<CPediaRun> List(CPediaWords w, IEnumerable<List<CPediaRun>> items)
	{
		List<List<CPediaRun>> all = items.ToList();
		var runs = new List<CPediaRun>();
		for (int i = 0; i < all.Count; i++)
		{
			if (i > 0)
			{
				runs.Add(CPediaRun.Plain(i == all.Count - 1 ? w.Text("OHP_LIST_AND", " and ") : ", "));
			}
			runs.AddRange(all[i]);
		}
		return runs;
	}

	/// <summary>Runs one after another, each list's.</summary>
	public static List<CPediaRun> Join(params List<CPediaRun>[] parts) => parts.SelectMany(p => p).ToList();

	/// <summary>Countries one under another, as an infobox lists them.</summary>
	public static List<CPediaRun> Lines(CPediaRecord r, IEnumerable<string> tags) =>
		tags.Select((tag, i) => i == 0 ? Country(r, tag) : Join(Plain("\n"), Country(r, tag))).SelectMany(x => x).ToList();
}
