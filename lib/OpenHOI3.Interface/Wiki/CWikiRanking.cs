using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// Which countries the Wiki ranks against the world (<c>docs/mechanics/wiki.md</c>, section 4, <i>A country's figures</i>):
/// every country but one whose files declare no minister at all. Such a country has no government - the original's
/// politics screen shows "???" in every post of it - and is a mod's helper, kept for its scripts, not a nation: BlackICE's
/// <c>OMG</c>, which holds two provinces. The declared pool is the files', the same on every day and after a load; a real
/// country's posts may stand empty a while, its pool never. Asked by every ranking of countries: a country's figures
/// beside the world's, the neutral countries and the mobilisation race. The list of countries keeps it.
/// </summary>
public static class CWikiRanking
{
	public static bool Ranked(CWikiRecord r, string tag) =>
		string.IsNullOrEmpty(tag) || r.State.Country(new CCountryTag(tag)) is not { Ministers.Count: 0 };

	/// <summary>
	/// The sentence that names the countries a ranking left out and why, with a space before it - "BlackICE is not
	/// counted: its files declare no minister, so it has no government." - by name; empty where none was.
	/// </summary>
	public static string NotCounted(CWikiRecord r, IEnumerable<string> tags)
	{
		var names = tags.Select(r.Country).OrderBy(n => n, StringComparer.Ordinal).ToList();
		CWikiWords w = r.Words;
		return names.Count == 0 ? ""
			: names.Count == 1 ? " " + w.Text("WIKI_NOTE_ONE_NOT_COUNTED", "$LEFT$ is not counted: its files declare no minister, so it has no government.", ("LEFT", names[0]))
			: " " + w.Text("WIKI_NOTE_NOT_COUNTED", "$LEFT$ are not counted: their files declare no minister, so they have no government.", ("LEFT", w.And(names)));
	}
}
