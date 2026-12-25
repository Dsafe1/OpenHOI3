using System;
using System.Collections.Generic;
using System.IO;

namespace OpenHOI3.Content.Frontend;

/// <summary>
/// A mod's loading slideshow, <c>loading_slideshow</c> of <c>interface/openhoi/frontend.txt</c>: the folder of its
/// pictures, the seconds from one picture's start to the next's, the seconds of each crossfade, and whether the order is
/// drawn afresh for each loading screen; and where the line is written, null where it is the original's, on the strip; and
/// the mod's Godot scene laid over the pictures, which draws the line itself, null where it has none. See
/// <c>docs/mechanics/frontendlook.md</c>, section 2.
/// </summary>
public sealed record CLoadingSlideshowLook(string Folder, float Hold, float Fade, bool Shuffled, CLoadingLineLook? Line = null,
	string? Scene = null)
{
	/// <summary>The theme of the declared interface it is shown under in place of the slideshow that says none; empty for that one.</summary>
	public string Theme { get; init; } = "";

	/// <summary>
	/// <c>groups</c>: the pictures of one kind, each kind's by their files' names, which a shuffled order keeps apart
	/// (<c>CSlideshow</c>). None where the mod gives none.
	/// </summary>
	public IReadOnlyList<CLoadingSlideGroup> Groups { get; init; } = Array.Empty<CLoadingSlideGroup>();

	/// <summary><c>carry_on</c>: whether a loading screen goes on in the order of the one before it, from the picture after its last.</summary>
	public bool CarryOn { get; init; }

	/// <summary>
	/// The group of each of the folder's pictures, a number from nought, or -1 where it is in none: a name matches a file's,
	/// case aside, with its extension or without. A name no picture has is reported, and so is a picture given two groups,
	/// whose first is taken.
	/// </summary>
	public int[] GroupsOf(IReadOnlyList<string> files, Action<string>? warn = null)
	{
		var of = new int[files.Count];
		Array.Fill(of, -1);
		for (int group = 0; group < Groups.Count; group++)
		{
			foreach (string name in Groups[group].Pictures)
			{
				int at = -1;
				for (int i = 0; i < files.Count && at < 0; i++)
				{
					if (name.Equals(Path.GetFileName(files[i]), StringComparison.OrdinalIgnoreCase)
						|| name.Equals(Path.GetFileNameWithoutExtension(files[i]), StringComparison.OrdinalIgnoreCase))
					{
						at = i;
					}
				}
				if (at < 0)
				{
					warn?.Invoke($"{CFrontEndLookReader.SlideshowKey}'s group {Groups[group].Name} names '{name}', which is no picture of {Folder}");
				}
				else if (of[at] >= 0)
				{
					warn?.Invoke($"{CFrontEndLookReader.SlideshowKey}'s '{name}' is in two groups, {Groups[of[at]].Name} and {Groups[group].Name}; the first is taken");
				}
				else
				{
					of[at] = group;
				}
			}
		}
		return of;
	}

	public const string DefaultFolder = "gfx/loadingscreens/openhoi";
	public const float DefaultHold = 2f;
	public const float DefaultFade = 0.7f;
	public const float MinimumHold = 0.25f;
}
