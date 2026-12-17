using System;
using System.Collections.Generic;

namespace OpenHOI3.Content.Frontend;

/// <summary>The window motions a game's layers declare, by the window each is for, the name taken as the .gui files take it.</summary>
public sealed class CWindowMotions
{
	public static readonly CWindowMotions None = new(new Dictionary<string, CWindowMotionLook>());

	private readonly IReadOnlyDictionary<string, CWindowMotionLook> _byWindow;

	public CWindowMotions(IReadOnlyDictionary<string, CWindowMotionLook> byWindow)
	{
		_byWindow = byWindow;
	}

	public int Count => _byWindow.Count;

	/// <summary>The motion of the window of that name; null where none is declared.</summary>
	public CWindowMotionLook? Find(string window)
	{
		return window.Length > 0 && _byWindow.TryGetValue(window, out CWindowMotionLook? look) ? look : null;
	}

	internal static Dictionary<string, CWindowMotionLook> NewTable() => new(StringComparer.OrdinalIgnoreCase);
}
