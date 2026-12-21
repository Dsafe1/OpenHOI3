using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Ui.Kinds;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Registry;

/// <summary>
/// The token groups (<c>docs/mechanics/uilanguage.md</c>, section 8.1), each with how its tokens are written. Every
/// token may instead name another token, of its group or another, followed once every layer is merged.
/// </summary>
public static class CUiTokenGroups
{
	/// <summary>A typeface: the mod's own file, or a font the <c>.gfx</c> files declare.</summary>
	public static readonly CUiSchema Font = new("a font token", new[]
	{
		CUiKeys.Text("file") with { Doc = "a typeface file of the mod's" },
		CUiKeys.Name("gui") with { Doc = "a font the .gfx files declare" },
	});

	/// <summary>A way of writing: a typeface and every key of a text (section 9.4) but the node's own.</summary>
	public static CUiSchema Text => new("a text token", CUiSharedKeys.TextKeys
		.Where(key => key.Name is not ("as" or "change" or "sample"))
		.Append(CUiKeys.Name("font") with { Doc = "a font token's name" }));

	public static readonly CUiSchema Spring = new("a spring", new[]
	{
		CUiKeys.Number("stiffness", least: 0),
		CUiKeys.Number("damping", least: 0),
	});

	/// <summary>A way of moving: a time through an ease, or an approach (sections 9.3 and 14).</summary>
	public static readonly CUiSchema Motion = new("a motion", new[]
	{
		CUiKeys.Time("time"),
		CUiKeys.Ease("ease") with { Default = "linear" },
		CUiKeys.Time("delay"),
		CUiKeys.Number("approach", least: 0) with { Doc = "each frame 1 - exp(-rate x dt) of the distance still to go" },
		CUiKeys.Block("spring", _ => Spring) with { Doc = "a real spring, which may overshoot" },
	});

	public static IReadOnlyList<CUiTokenGroup> All { get; } = new[]
	{
		new CUiTokenGroup("colour", CUiKeys.Colour("token")) { Doc = "a colour" },
		new CUiTokenGroup("size", CUiKeys.Length("token")) { Doc = "a length: gaps, pads, row heights, column widths, cuts, edge widths" },
		new CUiTokenGroup("font", CUiKeys.Block("token", _ => Font)) { Doc = "a typeface: `{ file = ... }` or `{ gui = ... }`" },
		new CUiTokenGroup("text", CUiKeys.Block("token", _ => Text)) { Doc = "a way of writing" },
		new CUiTokenGroup("motion", CUiKeys.Motion("token")) { Doc = "a way of moving" },
		new CUiTokenGroup("sound", CUiKeys.Sound("token")) { Doc = "a sound of the game's or a file of the mod's" },
		new CUiTokenGroup("number", CUiKeys.Number("token")) { Doc = "a bare number: an alpha, a share, a count" },
	};
}
