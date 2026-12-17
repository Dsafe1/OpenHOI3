using System;
using System.Collections.Generic;

namespace OpenHOI3.Content.Frontend;

/// <summary>The window motions a game's layers declare, by the window each is for, the name taken as the .gui files take it.</summary>
public sealed class CWindowMotions
{
	public static readonly CWindowMotions None = new(new Dictionary<string, CWindowMotionLook>());

	private readonly IReadOnlyDictionary<string, CWindowMotionLook> _byWindow;
	private readonly IReadOnlyDictionary<string, CWindowViewLook> _views;

	public CWindowMotions(IReadOnlyDictionary<string, CWindowMotionLook> byWindow,
		IReadOnlyDictionary<string, CWindowViewLook>? views = null)
	{
		_byWindow = byWindow;
		_views = views ?? new Dictionary<string, CWindowViewLook>();
	}

	/// <summary>How many views the layers declare.</summary>
	public int ViewCount => _views.Count;

	/// <summary>The view over part of the window of that name; null where none is declared.</summary>
	public CWindowViewLook? FindView(string window)
	{
		return window.Length > 0 && _views.TryGetValue(window, out CWindowViewLook? look) ? look : null;
	}

	internal static Dictionary<string, CWindowViewLook> NewViewTable() => new(StringComparer.OrdinalIgnoreCase);

	public int Count => _byWindow.Count;

	/// <summary>The motion of the window of that name; null where none is declared.</summary>
	public CWindowMotionLook? Find(string window)
	{
		return window.Length > 0 && _byWindow.TryGetValue(window, out CWindowMotionLook? look) ? look : null;
	}

	internal static Dictionary<string, CWindowMotionLook> NewTable() => new(StringComparer.OrdinalIgnoreCase);
}
