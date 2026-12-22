using System;
using System.Globalization;
using System.Linq;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Interface.Ui.Bindings;

/// <summary>
/// What an <c>each</c> repeats over (<c>docs/mechanics/uilanguage.md</c>, section 13.3): the lists of the data the window's page
/// gathered. An <c>each</c>'s path may hold bindings of its own - <c>"data.topics.[fact.topic].body"</c> - written out here as
/// they stand. Nothing before the page has gathered: no entries.
/// </summary>
public sealed class CUiEntries
{
	private readonly CUiPageData? _data;
	private readonly IUiSources? _sources;
	private readonly CUiLook? _look;

	public CUiEntries(CUiPageData? data, IUiSources? sources = null, CUiLook? look = null)
	{
		_data = data;
		_sources = sources;
		_look = look;
	}

	/// <summary>A window whose page has gathered nothing, or that has none.</summary>
	public static CUiEntries None { get; } = new(null);

	/// <summary>An <c>each</c>'s path as it stands now, its bindings written out and <c>data.</c> before it taken off.</summary>
	public string Path(string each)
	{
		string path = each.Contains('[') && _sources is not null && _look is not null ? CUiBindingEval.Text(each, _sources, _look) : each;
		return path.StartsWith("data.", StringComparison.OrdinalIgnoreCase) ? path["data.".Length..] : path;
	}

	/// <summary>How many entries stand at a path.</summary>
	public int Count(string path) => _data?.Count(path) ?? 0;

	/// <summary>What tells an entry from the others, counted from one: what its <c>key</c> reads - <c>item.tag</c> - or its place where there is none.</summary>
	public string KeyOf(string path, int at, string key)
	{
		string place = at.ToString(CultureInfo.InvariantCulture);
		if (key.Length == 0)
		{
			return place;
		}
		string within = key.StartsWith("item", StringComparison.OrdinalIgnoreCase) ? key["item".Length..] : "." + key;
		return _data?.Value($"{path}.{place}{within}") ?? place;
	}

	/// <summary>An <c>each</c>'s list as one text - where it is, and its entries' keys in their order: another, and the tree is made again.</summary>
	public string Signature(string each, string key)
	{
		string path = Path(each);
		return path + "\u001f" + string.Join('\u001f', Enumerable.Range(1, Count(path)).Select(at => KeyOf(path, at, key)));
	}
}
