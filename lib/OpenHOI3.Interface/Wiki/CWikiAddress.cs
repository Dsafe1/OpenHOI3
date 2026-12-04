using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A page's address, <c>wiki://battle/2206</c>: its kind and its id - a war's or a battle's number, a leader's or a unit's
/// id, a country's tag - the record's own, the same in every copy of a playthrough, so that a link one player copies opens
/// the same page for another in the same game (<c>docs/mechanics/wiki.md</c>, section 3).
/// </summary>
public readonly record struct CWikiAddress(EWikiKind Kind, string Id)
{
	public const string Scheme = "wiki://";

	/// <summary>The main page.</summary>
	public static readonly CWikiAddress Main = new(EWikiKind.Main, "");

	/// <summary>
	/// The kinds by their names, case aside, and nothing else: <c>Enum.TryParse</c> takes a number (<c>12</c> is the list of
	/// countries), a signed one (<c>+5</c>) and names apart by commas (<c>main,pages</c>, the two values joined), and a
	/// number typed into the address box is a search, not a page.
	/// </summary>
	private static readonly Dictionary<string, EWikiKind> Kinds =
		Enum.GetNames<EWikiKind>().ToDictionary(name => name, Enum.Parse<EWikiKind>, StringComparer.OrdinalIgnoreCase);

	public override string ToString() => Id.Length == 0 ? $"{Scheme}{Kind.ToString().ToLowerInvariant()}" : $"{Scheme}{Kind.ToString().ToLowerInvariant()}/{Id}";

	/// <summary>An address typed or pasted - with or without its scheme - or null where it names no kind.</summary>
	public static CWikiAddress? Parse(string text)
	{
		string t = text.Trim();
		if (t.StartsWith(Scheme, StringComparison.OrdinalIgnoreCase))
		{
			t = t[Scheme.Length..];
		}
		int slash = t.IndexOf('/');
		// The main page needs no id: wiki://main.
		if (slash < 0 && Kinds.TryGetValue(t, out EWikiKind alone) && alone is EWikiKind.Main or EWikiKind.Countries or EWikiKind.Pages or EWikiKind.Lists or EWikiKind.Traits or EWikiKind.Shipwrecks or EWikiKind.Records or EWikiKind.Stories)
		{
			return new CWikiAddress(alone, "");
		}
		if (slash <= 0 || slash == t.Length - 1 || !Kinds.TryGetValue(t[..slash], out EWikiKind kind))
		{
			return null;
		}
		string id = t[(slash + 1)..].Trim('/');
		// A search's text is kept as typed, its spaces too, and the name a disambiguation or a redirect is of; one escaped as
		// a link escapes it is read the same.
		return new CWikiAddress(kind, kind is EWikiKind.Search or EWikiKind.Disambiguation or EWikiKind.Redirect or EWikiKind.Note or EWikiKind.Mod ? Uri.UnescapeDataString(id).Trim() : id);
	}

	/// <summary>A year's page: <c>wiki://year/1940</c>.</summary>
	public static CWikiAddress OfYear(int year) => new(EWikiKind.Year, year.ToString(System.Globalization.CultureInfo.InvariantCulture));

	/// <summary>
	/// A page reached by a name it had before: <c>wiki://redirect/battle-2206/Battle of Pinerolo</c> - its kind and id, and
	/// the old name.
	/// </summary>
	public static CWikiAddress RedirectTo(CWikiAddress target, string from) =>
		new(EWikiKind.Redirect, $"{target.Kind.ToString().ToLowerInvariant()}-{target.Id}/{from}");

	/// <summary>
	/// What a redirect's address names: the page it leads to and the name it was reached by; null where it is not a
	/// redirect's, or names no kind.
	/// </summary>
	public (CWikiAddress Target, string From)? Redirected()
	{
		if (Kind != EWikiKind.Redirect)
		{
			return null;
		}
		int slash = Id.IndexOf('/'), dash = Id.IndexOf('-');
		if (slash <= 0 || dash <= 0 || dash > slash || !Kinds.TryGetValue(Id[..dash], out EWikiKind kind) || kind == EWikiKind.Redirect)
		{
			return null;
		}
		return (new CWikiAddress(kind, Id[(dash + 1)..slash]), Id[(slash + 1)..].Trim());
	}
}
