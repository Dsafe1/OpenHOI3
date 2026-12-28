using System;
using System.Collections.Generic;

namespace OpenHOI3.Content.Launch;

/// <summary>
/// What the launcher remembers between runs (<c>docs/launcher.md</c>, section 6): the install, the mods ticked,
/// whether the player plays on the launcher's own engine whatever the mods name, and what the game is drawn through.
/// </summary>
/// <param name="Install">The install last played, or null where none was chosen.</param>
/// <param name="Mods">The mods ticked, by virtual path.</param>
/// <param name="OwnEngine">Whether the choice is played on the launcher's own engine over any a mod names (<see cref="CEngineChoice"/>).</param>
/// <param name="Driver">What the engine is told to draw through (<see cref="CGraphicsDrivers"/>).</param>
public sealed record CLauncherSettings(string? Install, IReadOnlyList<string> Mods, bool OwnEngine = false,
	EGraphicsDriver Driver = EGraphicsDriver.Automatic)
{
	/// <summary>Nothing remembered: a first run.</summary>
	public static CLauncherSettings Empty { get; } = new(null, Array.Empty<string>());
}
