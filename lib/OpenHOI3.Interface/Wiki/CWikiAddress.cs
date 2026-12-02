using System;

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
		if (slash < 0 && Enum.TryParse(t, ignoreCase: true, out EWikiKind alone) && alone is EWikiKind.Main or EWikiKind.Countries or EWikiKind.Pages)
		{
			return new CWikiAddress(alone, "");
		}
		if (slash <= 0 || slash == t.Length - 1 || !Enum.TryParse(t[..slash], ignoreCase: true, out EWikiKind kind)
			|| int.TryParse(t[..slash], out _))
		{
			return null;
		}
		string id = t[(slash + 1)..].Trim('/');
		// A search's text is kept as typed, its spaces too; one escaped as a link escapes it is read the same.
		return new CWikiAddress(kind, kind == EWikiKind.Search ? Uri.UnescapeDataString(id).Trim() : id);
	}
}
