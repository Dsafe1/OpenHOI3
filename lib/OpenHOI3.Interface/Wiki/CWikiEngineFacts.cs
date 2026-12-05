namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// What the Wiki's page about itself (<see cref="CWikiSpecialPage"/>) is told of the software it runs on, by whoever makes
/// the Wiki: the client asks its engine, the savegame tool says what it knows. Each is shown as given, and one not given is
/// left out - never guessed.
/// </summary>
/// <param name="EngineVersion">The engine's version as its <c>engine.txt</c> names it (<c>openhoi3-…</c>); empty for one run from its sources, null where not asked.</param>
/// <param name="PlayChecksum">The play checksum as the main menu shows it (<c>FBB3-AB63</c>); null where it was not worked out.</param>
/// <param name="FileChecksum">The original's file checksum of the install, whose four letters its main menu shows; null where not worked out.</param>
/// <param name="Godot">The Godot engine's version as it states it; null outside the client.</param>
/// <param name="Lua">The Lua interpreter the install's scripts run on, by its name; null where not asked.</param>
public sealed record CWikiEngineFacts(string? EngineVersion = null, string? PlayChecksum = null, int? FileChecksum = null,
	string? Godot = null, string? Lua = null);
