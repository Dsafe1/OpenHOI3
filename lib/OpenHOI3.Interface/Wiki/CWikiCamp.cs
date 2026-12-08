using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A battle's camp as the words name it (<see cref="CWikiCampName"/>). <see cref="Adjective"/> before a noun - "German",
/// "German and Slovak", "Axis" where the game's localisation gives the faction an <c>_ADJ</c>; <see cref="Name"/> as a
/// heading or a cell names it - "Allies", "Germany", "Germany and Slovakia"; <see cref="Noun"/> as running text names it -
/// "the Allies" (<c>WIKI_THE_FACTION</c>), "Germany". <see cref="NounOnly"/> for a faction the localisation gives no
/// adjective: a sentence about it is phrased around its name - "troops of the Allies", never "Allies troops" - except a
/// victory, which takes its name where an adjective would stand, as an encyclopedia words one: "Axis victory", "a
/// decisive Axis victory" (<see cref="Victor"/>).
/// </summary>
public sealed record CWikiCamp(string Adjective, string Name, string Noun, bool NounOnly)
{
	/// <summary>Whether a sentence about these camps is phrased around their names: where any of them has no adjective.</summary>
	public static bool Nouns(params CWikiCamp[] camps) => camps.Any(c => c.NounOnly);

	/// <summary>The camp in running text: its noun where the sentence is phrased so, else its adjective.</summary>
	public string Word(bool noun) => noun ? Noun : Adjective;

	/// <summary>
	/// The camp before "victory": its adjective, or for a faction with no adjective its name - "German victory", "Axis
	/// victory", "Decisive Axis victory".
	/// </summary>
	public string Victor => NounOnly ? Name : Adjective;

	/// <summary>The camp in a heading, a column or a cell: its name where the page's sentences are phrased around names, else its adjective.</summary>
	public string Label(bool noun) => noun ? Name : Adjective;

	/// <summary>
	/// A phrase about camps in the form <paramref name="noun"/> asks for: <paramref name="key"/> with their adjectives, or
	/// <paramref name="key"/><c>_NOUN</c> phrased around their names - each a key a mod may word anew.
	/// </summary>
	public static string Text(CWikiWords w, bool noun, string key, string english, string nounEnglish, params (string Name, string Value)[] values) =>
		noun ? w.Text(key + "_NOUN", nounEnglish, values) : w.Text(key, english, values);

	/// <summary>The same as runs (<see cref="CWikiWords.Runs"/>).</summary>
	public static List<CWikiRun> Runs(CWikiWords w, bool noun, string key, string english, string nounEnglish, params (string Name, IReadOnlyList<CWikiRun> Runs)[] values) =>
		noun ? w.Runs(key + "_NOUN", nounEnglish, values) : w.Runs(key, english, values);

	/// <summary>Its noun as an owner: "the Allies'", "Germany's" (<see cref="CWikiWords.Possessive(string)"/>).</summary>
	public string Possessive(CWikiWords w) => w.Possessive(Noun);
}
