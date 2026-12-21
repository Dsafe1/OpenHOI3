using System;
using System.Collections.Generic;
using System.IO;
using OpenHOI3.Content.Mods;
using OpenHOI3.Content.Rules;

namespace OpenHOI3.Content.Saves;

/// <summary>
/// The folders of saves of the earlier versions a mod says it loads, by its <c>.mod</c> file's
/// <c>openhoi_save_compat</c> lines - an enhanced game's alone, the original having no such thing. Each is the player's
/// folder the selected mods would have with that mod's <c>user_dir</c> the earlier one, and below it the enhanced game's
/// folder of saves; the lobby lists their saves below its own, each with a mark (<c>docs/mechanics/frontend.md</c>,
/// section 3). The mod's word is all there is: nothing here tests that such a save loads.
/// </summary>
public static class CSaveCompat
{
	/// <summary>
	/// The folders, the frontmost mod's first and each mod's in its file's order; none where the game is not enhanced. A
	/// folder that is the game's own, or one already given, is left out; one that is not there is kept, and lists nothing.
	/// </summary>
	public static IReadOnlyList<CSaveCompatFolder> Folders(CDirectorySettings directories)
	{
		var found = new List<CSaveCompatFolder>();
		if (!CRulesReader.IsEnhanced(directories))
		{
			return found;
		}
		string saves = CSaveFiles.EnhancedFolderName.Replace('/', Path.DirectorySeparatorChar);
		var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { Path.GetFullPath(directories.UserFolder) };
		foreach (CMod mod in directories.Mods)
		{
			foreach (string userDir in mod.SaveCompatible ?? Array.Empty<string>())
			{
				string userFolder = Path.GetFullPath(directories.UserFolderWith(mod, userDir));
				if (seen.Add(userFolder))
				{
					found.Add(new CSaveCompatFolder(userDir, CPathCase.Correct(Path.Combine(userFolder, saves))));
				}
			}
		}
		return found;
	}
}
