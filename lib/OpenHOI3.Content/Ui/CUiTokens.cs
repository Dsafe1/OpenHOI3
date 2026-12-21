using System;
using System.Collections.Generic;
using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Content.Ui;

/// <summary>
/// A theme's or a density's tokens, as written (<c>docs/mechanics/uilanguage.md</c>, section 8): by group, then by name,
/// each value as read - a token naming a token kept as a reference, followed by <c>Interface/Ui</c> once every layer is
/// merged. Groups are the registry's; names are compared without regard to case.
/// </summary>
public sealed class CUiTokens
{
	public static readonly CUiTokens Empty = new();

	private readonly Dictionary<string, Dictionary<string, (CUiValue Value, int Line)>> _groups = new(StringComparer.OrdinalIgnoreCase);

	public IEnumerable<string> Groups => _groups.Keys;

	public int Count
	{
		get
		{
			int count = 0;
			foreach (Dictionary<string, (CUiValue, int)> group in _groups.Values)
			{
				count += group.Count;
			}
			return count;
		}
	}

	/// <summary>A token's value as written, or null where this set does not give it.</summary>
	public CUiValue? Get(string group, string name)
	{
		return _groups.TryGetValue(group, out var tokens) && tokens.TryGetValue(name, out var token) ? token.Value : null;
	}

	public bool Has(string group, string name) => Get(group, name) is not null;

	/// <summary>The tokens of a group, by name, each with its line.</summary>
	public IEnumerable<(string Name, CUiValue Value, int Line)> In(string group)
	{
		if (!_groups.TryGetValue(group, out var tokens))
		{
			yield break;
		}
		foreach (KeyValuePair<string, (CUiValue Value, int Line)> token in tokens)
		{
			yield return (token.Key, token.Value.Value, token.Value.Line);
		}
	}

	/// <summary>Adds a token; false where the set already gives one of that group and name.</summary>
	internal bool Add(string group, string name, CUiValue value, int line)
	{
		if (!_groups.TryGetValue(group, out var tokens))
		{
			tokens = new Dictionary<string, (CUiValue, int)>(StringComparer.OrdinalIgnoreCase);
			_groups[group] = tokens;
		}
		return tokens.TryAdd(name, (value, line));
	}
}
