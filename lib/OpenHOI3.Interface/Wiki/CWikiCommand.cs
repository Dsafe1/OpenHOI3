using System.Collections.Generic;
using System.Globalization;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A URL command read and checked (<see cref="CWikiCommands.Parse"/>): which it is, the page it saves from - null only for
/// a video asked for without one - and its parameters as given, by their names in lower case.
/// </summary>
public sealed record CWikiCommand(CWikiCommandInfo Info, CWikiAddress? Page, IReadOnlyDictionary<string, string> Values)
{
	public string Name => Info.Name;

	/// <summary>A parameter's value as given, or null where it was not.</summary>
	public string? Value(string name) => Values.TryGetValue(name, out string? value) ? value : null;

	/// <summary>A number's value, checked as one from 1 when read; null where it was not given.</summary>
	public int? Number(string name) => Value(name) is { } text && int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int n) ? n : null;
}
