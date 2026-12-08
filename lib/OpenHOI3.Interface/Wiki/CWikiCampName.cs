using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A battle's camp named by one word, as its result and its forces are ("German victory", "the Axis troops"):
/// <c>docs/mechanics/wiki.md</c>, section 4, *Battle*. One country by its adjective; several, all of one faction at the
/// hour - by the record, as a war's sides are named (<see cref="CWikiWarSide.FactionAt"/>) - by that faction: its
/// <c>_ADJ</c> where the game's localisation has one, else its name, a sentence then phrased around it ("troops of the
/// Allies", <see cref="CWikiCamp.NounOnly"/>) but for a victory, "Allies victory", unless a country of the other camp was in it too; else by their adjectives
/// each once, "German and Slovak", or the first's "and allied" for three or more (<see cref="CWikiWords.Side"/>).
/// "Allied" alone would be read as the Allies'.
/// </summary>
public static class CWikiCampName
{
	/// <summary>
	/// A camp at an hour by its countries' adjectives, or by <paramref name="word"/> - a country's name where both camps'
	/// adjectives are alike; <paramref name="against"/> the other camp, whose countries keep a faction they share from naming this one.
	/// </summary>
	public static CWikiCamp Of(CWikiRecord r, IEnumerable<string> camp, long hour, IEnumerable<string>? against = null, Func<string, string>? word = null)
	{
		CWikiWords w = r.Words;
		List<string> tags = camp.Where(t => !string.IsNullOrEmpty(t)).Distinct().ToList();
		string faction = Faction(r, tags, hour, against);
		if (faction.Length > 0)
		{
			string name = CWikiWarSide.FactionName(w, faction);
			string noun = w.Text("WIKI_THE_FACTION", "the $F$", ("F", name));
			return w.Has(faction + "_ADJ") ? new CWikiCamp(w.Game(faction + "_ADJ").Trim(), name, noun, false) : new CWikiCamp(name, name, noun, true);
		}
		// By name, every country once: "Germany", "the United Kingdom and France".
		string names = w.And(tags.Select(r.Country).Where(n => n.Length > 0).Distinct());
		string nouns = w.And(tags.Where(t => r.Country(t).Length > 0)
			.Select(t => r.TakesThe(t) ? w.Text("WIKI_THE_COUNTRY", "the $C$", ("C", r.Country(t))) : r.Country(t)).Distinct());
		return new CWikiCamp(w.Side(tags.Select(word ?? r.Adjective)), names, nouns, false);
	}

	/// <summary>
	/// A battle's two camps, its attackers' and its defenders', as every page names them - its own, the lists', the main
	/// page's, the paper's stories and briefs: at its first engagement's start, each against the other (<see cref="Pair"/>).
	/// </summary>
	public static (CWikiCamp One, CWikiCamp Other) OfBattle(CWikiRecord r, int battle) =>
		Pair(r, r.CampCountries(battle, 1), r.CampCountries(battle, 2), r.Eng(battle).Start);

	/// <summary>
	/// Both camps of a battle at an hour (<see cref="Of"/>), each against the other, so that the two are never named by one
	/// faction; where the two come out alike - a civil war's "Chinese" and "Chinese" - by their countries' names, which tell
	/// them apart. <paramref name="wholeOne"/> and <paramref name="wholeOther"/>, where given, are the whole camps of which
	/// <paramref name="one"/> and <paramref name="other"/> are a part - a map caption's figures being of some of them alone -
	/// each part named against the whole of the other camp.
	/// </summary>
	public static (CWikiCamp One, CWikiCamp Other) Pair(CWikiRecord r, List<string> one, List<string> other, long hour,
		List<string>? wholeOne = null, List<string>? wholeOther = null)
	{
		List<string> vsOne = wholeOther ?? other, vsOther = wholeOne ?? one;
		CWikiCamp a = Of(r, one, hour, vsOne), b = Of(r, other, hour, vsOther);
		return a.Adjective != b.Adjective ? (a, b) : (Of(r, one, hour, vsOne, r.Country), Of(r, other, hour, vsOther, r.Country));
	}

	/// <summary>
	/// The faction a camp is named by at an hour, its key: the one every country of it was in, where it has two countries
	/// or more and no country of <paramref name="against"/> was in it; empty for none.
	/// </summary>
	public static string Faction(CWikiRecord r, IReadOnlyList<string> tags, long hour, IEnumerable<string>? against = null)
	{
		if (tags.Count < 2)
		{
			return "";
		}
		string faction = CWikiWarSide.FactionAt(r, tags[0], hour);
		if (faction.Length == 0 || tags.Skip(1).Any(t => CWikiWarSide.FactionAt(r, t, hour) != faction))
		{
			return "";
		}
		return against is not null && against.Any(t => !string.IsNullOrEmpty(t) && CWikiWarSide.FactionAt(r, t, hour) == faction) ? "" : faction;
	}
}
