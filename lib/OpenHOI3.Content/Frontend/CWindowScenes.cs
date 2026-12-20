using System;
using System.Collections.Generic;

namespace OpenHOI3.Content.Frontend;

/// <summary>
/// The windows a mod draws with scenes of its own (<c>docs/mechanics/frontendlook.md</c>, section 10), by window name
/// without case, as the <c>.gui</c> files name them. Every other window keeps its declaration.
/// </summary>
public sealed class CWindowScenes
{
	/// <summary>No window replaced: a faithful game, or a mod that declares none.</summary>
	public static readonly CWindowScenes None = new(new Dictionary<string, CWindowScene>(StringComparer.OrdinalIgnoreCase));

	private readonly Dictionary<string, CWindowScene> _scenes;

	public CWindowScenes(Dictionary<string, CWindowScene> scenes)
	{
		_scenes = scenes;
	}

	/// <summary>How many windows are replaced.</summary>
	public int Count => _scenes.Count;

	/// <summary>Every window's scene, one entry a window.</summary>
	public IEnumerable<CWindowScene> All => _scenes.Values;

	/// <summary>The scene a window is drawn with, or null where it keeps its <c>.gui</c> declaration.</summary>
	public CWindowScene? Find(string window) => _scenes.GetValueOrDefault(window);

	/// <summary>
	/// The scene of a window made inside another: one declared for <c>parent/window</c> first, so a mod can tell apart two
	/// windows the files give one name in different screens, else the window's own.
	/// </summary>
	public CWindowScene? Find(string? within, string window) =>
		within is { Length: > 0 } && _scenes.GetValueOrDefault(within + "/" + window) is { } inner ? inner : Find(window);
}
