using System.Collections.Generic;
using OpenHOI3.Content.Settings;

namespace OpenHOI3.Content.Shaders;

/// <summary>
/// The names this engine defines before an effect file's first line, which the original's compiler never does: a file
/// keeps a part for this engine in <c>#ifdef</c>, the original reading the other (<c>docs/mechanics/shaders.md</c>,
/// section 2). Only in an enhanced game - a faithful one is drawn as the original draws it.
/// </summary>
public static class CEngineDefines
{
	/// <summary>
	/// The map in a mod's own colours: defined in an enhanced game unless the player has chosen the Daltonic map colours,
	/// which keep what the file draws without it.
	/// </summary>
	public const string MapColours = "OPENHOI3_MAP_COLOURS";

	/// <summary>The names defined for a game, by whether it is enhanced and the player's settings.</summary>
	public static IReadOnlyList<string> For(bool enhanced, CEnhancedSettings settings)
	{
		var names = new List<string>();
		if (enhanced && !settings.DaltonicMapColours)
		{
			names.Add(MapColours);
		}
		return names;
	}
}
