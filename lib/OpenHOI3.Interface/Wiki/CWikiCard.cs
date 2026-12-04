using System.Collections.Generic;
using OpenHOI3.Sim;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// What a page's card says (<c>docs/mechanics/wiki.md</c>, section 5, <i>Cards and squares</i>): the window draws its
/// infobox as the page does, then the lead's first sentence - the one that names the page in bold - and a footer of the
/// page's address and the game's day. Nothing on it that the page does not state.
/// </summary>
public static class CWikiCard
{
	/// <summary>
	/// The lead's first sentence: its runs up to the first stop that ends a sentence - a stop, a question mark or an
	/// exclamation mark followed by a space and a capital, or by the lead's end. Only a plain run is cut: a link's or a
	/// bold run's words - "12. Panzer-Division", "St. Vith" - are a name, never a sentence's end. The whole lead where no
	/// stop ends it.
	/// </summary>
	public static List<CWikiRun> LeadSentence(IReadOnlyList<CWikiRun> lead)
	{
		var sentence = new List<CWikiRun>();
		for (int i = 0; i < lead.Count; i++)
		{
			CWikiRun run = lead[i];
			if (run.Link is null && !run.Bold && run.Detail is null && !run.FlagOnly)
			{
				string text = run.Text;
				for (int c = 0; c < text.Length; c++)
				{
					if (text[c] is not ('.' or '?' or '!'))
					{
						continue;
					}
					if (EndsSentence(lead, i, c))
					{
						sentence.Add(run with { Text = text[..(c + 1)] });
						return sentence;
					}
				}
			}
			sentence.Add(run);
		}
		return sentence;
	}

	/// <summary>Whether the stop at a run's letter ends its sentence: what follows, across the runs, is a space and a capital, or nothing.</summary>
	private static bool EndsSentence(IReadOnlyList<CWikiRun> lead, int run, int at)
	{
		// What follows the stop, read on across the runs after it.
		var after = new System.Text.StringBuilder(lead[run].Text[(at + 1)..]);
		for (int i = run + 1; i < lead.Count && after.Length < 2; i++)
		{
			after.Append(lead[i].Text);
		}
		string next = after.ToString();
		if (next.Trim().Length == 0)
		{
			return true;
		}
		return next.Length >= 2 && char.IsWhiteSpace(next[0]) && (char.IsUpper(next[1]) || char.IsWhiteSpace(next[1]));
	}

	/// <summary>The card's footer: the page's address and the game's day it was made on, "wiki://war/5 · 1 January 1940".</summary>
	public static string Footer(CWikiWords w, CWikiAddress address, CDate date) =>
		w.Text("WIKI_CARD_FOOTER", "$ADDRESS$ · $DATE$", ("ADDRESS", address.ToString()), ("DATE", w.Date(date)));

	/// <summary>Whether a page has a card: one with an infobox.</summary>
	public static bool Has(CWikiPage page) => page.HasInfobox && page.ModPage is null;
}
