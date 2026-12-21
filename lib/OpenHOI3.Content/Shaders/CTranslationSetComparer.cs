using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace OpenHOI3.Content.Shaders;

/// <summary>
/// Ours: what makes two askings for an effect's parameter across a set of translations the same asking - the same
/// translations in the same order, each the very same one, the same name and the same kind - **whatever array they were
/// handed over in**. A table of the engine's names for them is kept by this (the map surface's), and compared by the
/// array itself, as a tuple compares one, an asking with an array made for the call was never found again: every frame
/// added an entry for every parameter of every battle plan on the map, each with a name of the engine's that was never
/// let go, and a game with plans drawn climbed by gigabytes an hour, paused or not.
/// </summary>
public sealed class CTranslationSetComparer : IEqualityComparer<(CGodotShader?[] Translations, string Name, bool Texture)>
{
	public static readonly CTranslationSetComparer Instance = new();

	public bool Equals((CGodotShader?[] Translations, string Name, bool Texture) one,
		(CGodotShader?[] Translations, string Name, bool Texture) other)
	{
		if (one.Texture != other.Texture || one.Translations.Length != other.Translations.Length
			|| !string.Equals(one.Name, other.Name, StringComparison.Ordinal))
		{
			return false;
		}
		for (int index = 0; index < one.Translations.Length; index++)
		{
			if (!ReferenceEquals(one.Translations[index], other.Translations[index]))
			{
				return false;
			}
		}
		return true;
	}

	public int GetHashCode((CGodotShader?[] Translations, string Name, bool Texture) key)
	{
		var hash = new HashCode();
		hash.Add(key.Name, StringComparer.Ordinal);
		hash.Add(key.Texture);
		foreach (CGodotShader? translation in key.Translations)
		{
			// By which translation it is, not by what it holds: a record's own hash walks its lists.
			hash.Add(translation is null ? 0 : RuntimeHelpers.GetHashCode(translation));
		}
		return hash.ToHashCode();
	}
}
