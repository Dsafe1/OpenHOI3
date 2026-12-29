using System.Collections.Generic;

namespace OpenHOI3.Content.Script;

/// <summary>
/// What the reading of script carries from file to file: the names it checks against, the
/// problems found, and the events referred to by id, which are checked once every file is read.
/// </summary>
public sealed class CScriptContext
{
	public CScriptContext(CScriptNames names, bool enhanced = false)
	{
		Names = names;
		Enhanced = enhanced;
	}

	/// <summary>Whether the files are an enhanced game's, which has effects of its own (<see cref="COwnEffectKeywords"/>).</summary>
	public bool Enhanced { get; }

	public CScriptNames Names { get; }

	public CScriptProblems Problems { get; } = new();

	/// <summary>Each <c>country_event</c> and <c>province_event</c> effect's id, where it was written.</summary>
	public List<(string File, int Line, int Id)> EventReferences { get; } = new();

	/// <summary>Each variable an enhanced game's effect takes a figure from, where it was written.</summary>
	public List<(string File, int Line, string Name)> VariablesRead { get; } = new();

	/// <summary>Every variable an effect gives a value to.</summary>
	public HashSet<string> VariablesSet { get; } = new(System.StringComparer.OrdinalIgnoreCase);
}
