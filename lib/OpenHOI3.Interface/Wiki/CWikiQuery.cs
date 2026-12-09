using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The query a page's id may carry after a <c>?</c> - <c>wiki://oob/GER?kind=land&amp;name=panzer</c> - the filters a
/// reader chose on it (<c>docs/mechanics/wiki.md</c>, section 4, <i>Filters</i>): read with its keys in lower case and its
/// values unescaped, and written with its keys in order and its values escaped, so that one choice is one address - the
/// same page kept, the same link copied - however it was typed. A key given twice is read as its last.
/// </summary>
public static class CWikiQuery
{
	/// <summary>An id split at its first <c>?</c>: what the page is of, and the query's values by key.</summary>
	public static (string Id, SortedDictionary<string, string> Values) Split(string id)
	{
		var values = new SortedDictionary<string, string>(StringComparer.Ordinal);
		int question = id.IndexOf('?');
		if (question < 0)
		{
			return (id, values);
		}
		foreach (string pair in id[(question + 1)..].Split('&', StringSplitOptions.RemoveEmptyEntries))
		{
			int equals = pair.IndexOf('=');
			string key = Unescape(equals < 0 ? pair : pair[..equals]).Trim().ToLowerInvariant();
			string value = Unescape(equals < 0 ? "" : pair[(equals + 1)..]).Trim();
			if (key.Length > 0)
			{
				values[key] = value;
			}
		}
		return (id[..question], values);
	}

	/// <summary>An id and its query's values written back, a value of none left out; the id alone where none is left.</summary>
	public static string Join(string id, IReadOnlyDictionary<string, string> values)
	{
		var pairs = values.Where(v => v.Value.Length > 0).OrderBy(v => v.Key, StringComparer.Ordinal)
			.Select(v => Uri.EscapeDataString(v.Key) + "=" + Uri.EscapeDataString(v.Value)).ToList();
		return pairs.Count == 0 ? id : id + "?" + string.Join("&", pairs);
	}

	/// <summary>The address with one value of its query set - none for an empty value - and the rest as they were.</summary>
	public static CWikiAddress With(CWikiAddress address, string key, string value)
	{
		(string id, var values) = Split(address.Id);
		values[key] = value.Trim();
		return address with { Id = Join(id, values) };
	}

	/// <summary>The address without its query: the page unfiltered.</summary>
	public static CWikiAddress Without(CWikiAddress address) => address with { Id = Split(address.Id).Id };

	/// <summary>
	/// Whether a kind's id may carry a query of filters: a page of the record's whose id never holds a <c>?</c> of its own,
	/// and that reads one (an order of battle's). Every other kind's id is read whole, a <c>?</c> in it too - a search's
	/// text, an article's name. A page given filters of its own is named here, and its filtered views are then one page to
	/// its notes, its talk, the mods and the hatnotes (<see cref="CWikiAddress.Identity"/>).
	/// </summary>
	public static bool Filters(EWikiKind kind) => kind is EWikiKind.Oob;

	/// <summary>A key or value as a link escapes it read back; one that is not escaped right is taken as it is.</summary>
	private static string Unescape(string text)
	{
		try
		{
			return Uri.UnescapeDataString(text.Replace('+', ' '));
		}
		catch (UriFormatException)
		{
			return text;
		}
	}
}
