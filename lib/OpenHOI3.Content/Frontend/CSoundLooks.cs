using System;
using System.Collections.Generic;

namespace OpenHOI3.Content.Frontend;

/// <summary>The sounds a game's layers give a way of their own, by the sound's name as <c>interface/sound.sfx</c> takes it.</summary>
public sealed class CSoundLooks
{
	public static readonly CSoundLooks None = new(new Dictionary<string, CSoundLook>());

	private readonly IReadOnlyDictionary<string, CSoundLook> _byName;

	public CSoundLooks(IReadOnlyDictionary<string, CSoundLook> byName)
	{
		_byName = byName;
	}

	public int Count => _byName.Count;

	/// <summary>The way of the sound of that name; null where none is declared.</summary>
	public CSoundLook? Find(string name)
	{
		return name.Length > 0 && _byName.TryGetValue(name, out CSoundLook? look) ? look : null;
	}

	internal static Dictionary<string, CSoundLook> NewTable() => new(StringComparer.OrdinalIgnoreCase);
}
