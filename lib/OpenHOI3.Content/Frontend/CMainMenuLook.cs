using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Content.Frontend;

/// <summary>
/// A mod's main menu, <c>main_menu</c> of <c>interface/openhoi/frontend.txt</c>: whether the Quick Start panel may be shown,
/// the elements hidden, the scene drawn in the backdrop's place and the entrance. See
/// <c>docs/mechanics/frontendlook.md</c>, sections 4 and 5.
/// </summary>
public sealed record CMainMenuLook
{
	public bool QuickStart { get; init; } = true;
	public IReadOnlyList<string> Hide { get; init; } = new List<string>();
	public CMenuSceneLook? Scene { get; init; }

	/// <summary>The scenes that say a <c>theme</c>: each shown in place of <see cref="Scene"/> under that theme of the declared interface.</summary>
	public IReadOnlyList<CMenuSceneLook> Themed { get; init; } = new List<CMenuSceneLook>();

	/// <summary>The scene under a theme, its chain given nearest first: the first that has one of its own, else the one that says none.</summary>
	public CMenuSceneLook? SceneFor(IEnumerable<string> themes) =>
		themes.Select(theme => Themed.FirstOrDefault(scene => scene.Theme.Equals(theme, StringComparison.OrdinalIgnoreCase))).FirstOrDefault(scene => scene is not null) ?? Scene;

	public CEntranceLook? Entrance { get; init; }
}
