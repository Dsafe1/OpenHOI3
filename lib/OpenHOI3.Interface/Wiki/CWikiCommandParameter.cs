using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A parameter of a URL command (<see cref="CWikiCommands"/>): its name in the query, what it takes, whether the command
/// needs it, its choices where it takes one of a few, and what it means - in English, under its key
/// (<c>WIKI_CMD_&lt;COMMAND&gt;_&lt;PARAMETER&gt;</c>) for a translation.
/// </summary>
public sealed record CWikiCommandParameter(string Name, EWikiCommandValue Value, bool Required, string Key, string Meaning, IReadOnlyList<string> Choices)
{
	public CWikiCommandParameter(string name, EWikiCommandValue value, bool required, string key, string meaning)
		: this(name, value, required, key, meaning, System.Array.Empty<string>())
	{
	}
}
