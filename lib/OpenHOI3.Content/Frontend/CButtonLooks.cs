using System;
using System.Collections.Generic;

namespace OpenHOI3.Content.Frontend;

/// <summary>The button looks a game's layers declare, by the sprite each is for, the sprite's name taken as the .gfx files take it.</summary>
public sealed class CButtonLooks
{
	public static readonly CButtonLooks None = new(new Dictionary<string, CButtonLook>());

	private readonly IReadOnlyDictionary<string, CButtonLook> _bySprite;

	public CButtonLooks(IReadOnlyDictionary<string, CButtonLook> bySprite)
	{
		_bySprite = bySprite;
	}

	public int Count => _bySprite.Count;

	/// <summary>The look of the buttons drawn with this sprite; null where none is declared.</summary>
	public CButtonLook? Find(string sprite)
	{
		return sprite.Length > 0 && _bySprite.TryGetValue(sprite, out CButtonLook? look) ? look : null;
	}

	internal static Dictionary<string, CButtonLook> NewTable() => new(StringComparer.OrdinalIgnoreCase);
}
