using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A mod's text as the Wiki draws it (<c>docs/mechanics/wiki.md</c>, section 6): plain words, and a link written as an
/// encyclopedia's source writes one - <c>[[wiki://leader/272|von Arnim]]</c>, or <c>[[wiki://country/GER]]</c> where the
/// page's own name will do. An address that names nothing is drawn as its words.
/// </summary>
public static class CWikiMarkup
{
	private static readonly Regex Link = new(@"\[\[([^\]|]+)(?:\|([^\]]*))?\]\]", RegexOptions.Compiled);

	public static List<CWikiRun> Runs(string text, CWikiRecord? r = null)
	{
		var runs = new List<CWikiRun>();
		int at = 0;
		foreach (Match m in Link.Matches(text))
		{
			if (m.Index > at)
			{
				runs.Add(CWikiRun.Plain(text[at..m.Index]));
			}
			string words = m.Groups[2].Success && m.Groups[2].Value.Length > 0 ? m.Groups[2].Value : m.Groups[1].Value;
			if (CWikiAddress.Parse(m.Groups[1].Value) is { } address)
			{
				// Where the words are the address itself, the page's own name where the record knows it.
				if (!m.Groups[2].Success && r is not null)
				{
					words = Named(r, address) ?? words;
				}
				// Marked as the mod's: a URL command it names saves only through the save dialog (CWikiCommands.Saving).
				runs.Add(new CWikiRun(words, address) { ByMod = true });
			}
			else
			{
				runs.Add(CWikiRun.Plain(words));
			}
			at = m.Index + m.Length;
		}
		if (at < text.Length)
		{
			runs.Add(CWikiRun.Plain(text[at..]));
		}
		return runs;
	}

	/// <summary>A page's own name where the record gives one: a country's, a commander's, a unit's, a province's, a war's, a battle's; else null.</summary>
	internal static string? Named(CWikiRecord r, CWikiAddress address) => address.Kind switch
	{
		EWikiKind.Country => r.Country(address.Id),
		EWikiKind.Leader when int.TryParse(address.Id, out int id) => r.Leader(id),
		EWikiKind.Unit when int.TryParse(address.Id, out int id) => r.UnitName(id),
		EWikiKind.Province when int.TryParse(address.Id, out int id) => r.Province(id),
		EWikiKind.War when int.TryParse(address.Id, out int id) => r.WarName(id),
		EWikiKind.Battle when int.TryParse(address.Id, out int id) && r.IsEngagement(id) => r.BattleName(id),
		_ => null,
	};
}
