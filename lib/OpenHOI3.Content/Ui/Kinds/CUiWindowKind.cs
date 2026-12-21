using System.Collections.Generic;
using OpenHOI3.Content.Ui.Registry;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary>
/// <c>window</c>: a window inside a window (<c>docs/mechanics/uilanguage.md</c>, sections 10.3 and 11.2), placed like any
/// element; what is inside it is its own declaration, or its <c>.gui</c> children. Its keys, and a declared window's at
/// the top level, are section 11.3's.
/// </summary>
public static class CUiWindowKind
{
	public static readonly CUiSchema Place = new("a window's place", new[]
	{
		CUiKeys.Length("left"), CUiKeys.Length("right"), CUiKeys.Length("top"), CUiKeys.Length("bottom"),
		CUiKeys.Length("width"), CUiKeys.Length("height"),
		CUiKeys.Either(CUiKeys.Bool("centre"), CUiKeys.Pair("centre")),
	});

	public static readonly CUiSchema Veil = new("a veil", new[]
	{
		CUiKeys.Name("covers") with { Doc = "`screen`, `host`, or a window's name" },
		CUiKeys.Number("dark", 0, 1),
		CUiKeys.Length("blur"),
		CUiSharedKeys.Press("press"),
	});

	/// <summary>A window's own keys (section 11.3).</summary>
	public static IReadOnlyList<CUiKey> WindowKeys { get; } = new[]
	{
		CUiKeys.Block("place", _ => Place) with { Doc = "where it stands; where not given, its host rectangle" },
		CUiKeys.Word("layer", "as_made", "over_bar", "top") with { Default = "as_made", Since = CUiVersion.Later },
		CUiKeys.List("omit", CUiValueTypes.Name) with { Doc = "names of the type's left out on purpose" },
		// Computed (CUiAnimationPlay), not yet played as a window is shown, hidden or shows other things (src/Ui).
		Animation("enter") with { Since = CUiVersion.Later },
		Animation("leave") with { Since = CUiVersion.Later },
		Animation("change") with { Since = CUiVersion.Later },
		CUiKeys.Block("veil", _ => Veil) with { Since = CUiVersion.Later },
		CUiKeys.Name("grip") with { Doc = "the named part a moveable window is dragged by", Since = CUiVersion.Later },
		CUiKeys.Word("tilt", "with_hud", "none") with { Default = "none", Since = CUiVersion.Later },
		CUiKeys.Word("tooltips", "at_pointer", "aside") with { Default = "at_pointer", Since = CUiVersion.Later },
		CUiKeys.Word("prepare", "at_load", "when_opened") with { Default = "when_opened", Since = CUiVersion.Later },
		CUiKeys.Name("controller") with { Since = CUiVersion.Later },
	};

	/// <summary>An animation, or a named one's name (section 14).</summary>
	public static CUiKey Animation(string name) => CUiKeys.Either(
		CUiKeys.Block(name, r => r.AnimationSchema),
		CUiKeys.Name(name));

	public static readonly CUiKind Kind = CUiElements.Make("window", "CGuiWindow", new[] { "windowtype", "eu3dialogtype" },
		"a window of the .gui files, inside this one", WindowKeys);
}
