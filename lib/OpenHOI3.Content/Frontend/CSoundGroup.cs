using System;
using System.Collections.Generic;

namespace OpenHOI3.Content.Frontend;

/// <summary>
/// Some of the game's sounds as the options offer them together (<c>docs/mechanics/gameoptions.md</c>, section 3, <i>Audio</i>),
/// declared in a mod's <c>interface/openhoi/sounds.txt</c>.
/// </summary>
/// <param name="Title">The localisation key of its heading.</param>
/// <param name="Sounds">Its sounds, by their names in <c>interface/sound.sfx</c>, in the order shown.</param>
/// <param name="Others">Whether every sound no group names stands in it too - one a mod over this one adds.</param>
/// <param name="Hidden">Whether it is not shown at all: sounds the game never plays, whose volume would do nothing.</param>
public sealed record CSoundGroup(string Title, IReadOnlyList<string> Sounds, bool Others = false, bool Hidden = false)
{
	public static readonly IReadOnlyList<CSoundGroup> None = Array.Empty<CSoundGroup>();
}
