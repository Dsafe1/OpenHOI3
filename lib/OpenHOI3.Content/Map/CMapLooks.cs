using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Content.Map;

/// <summary>
/// A mod's map look and what each theme of its declared interface has otherwise: <c>interface/openhoi/maplook.txt</c>'s
/// <c>map_look</c> and its further ones with a <c>theme</c> (<c>docs/mechanics/mapdraw.md</c>, section 9). A theme's block is
/// laid over the plain one's values, and over those of the themes it descends from; what it does not write stays. The same
/// theme is answered with the same object, so that who draws by it can tell whether anything changed.
/// </summary>
public sealed class CMapLooks
{
	private readonly Dictionary<string, Func<CMapLook, CMapLook>> _themes;
	private readonly Dictionary<string, CMapLook> _made = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>Nothing declared: the map as <c>default.map</c> says, under every theme.</summary>
	public static CMapLooks None => new(CMapLook.None, Array.Empty<KeyValuePair<string, Func<CMapLook, CMapLook>>>());

	/// <param name="themes">Each theme's block as what it makes of the look it is laid over.</param>
	public CMapLooks(CMapLook plain, IEnumerable<KeyValuePair<string, Func<CMapLook, CMapLook>>> themes)
	{
		Plain = plain;
		_themes = new Dictionary<string, Func<CMapLook, CMapLook>>(themes, StringComparer.OrdinalIgnoreCase);
	}

	/// <summary>The look under a theme that has no block of its own, and where there is no declared interface.</summary>
	public CMapLook Plain { get; }

	/// <summary>The look under a theme.</summary>
	/// <param name="themes">The theme and those it descends from, the theme itself first (<c>CUiLook.Themes</c>).</param>
	public CMapLook For(IEnumerable<string> themes)
	{
		// The farthest forebear's laid first, the theme's own last.
		string[] chain = themes.Where(_themes.ContainsKey).Reverse().ToArray();
		if (chain.Length == 0)
		{
			return Plain;
		}
		string key = string.Join('\n', chain);
		if (!_made.TryGetValue(key, out CMapLook? look))
		{
			look = Plain;
			foreach (string theme in chain)
			{
				look = _themes[theme](look);
			}
			_made[key] = look;
		}
		return look;
	}

	/// <summary>Whether the look is so under any theme: for what is made once and only used where it is.</summary>
	public bool Any(Func<CMapLook, bool> asks) => asks(Plain) || _themes.Keys.Any(theme => asks(For(new[] { theme })));
}
