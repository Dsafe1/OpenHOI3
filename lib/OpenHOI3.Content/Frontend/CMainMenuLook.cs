using System.Collections.Generic;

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
	public CEntranceLook? Entrance { get; init; }
}
