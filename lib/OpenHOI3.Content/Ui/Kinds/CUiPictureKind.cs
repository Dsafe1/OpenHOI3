using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary>
/// <c>picture</c>: a sprite, a mask or a file (<c>docs/mechanics/uilanguage.md</c>, sections 8.5, 9.2 and 10.2); fitted as
/// CSS's <c>object-fit</c>, or tiled, or as the original's cornered border.
/// </summary>
public static class CUiPictureKind
{
	/// <summary>The keys a <c>picture</c> part and a <c>picture</c> layer share.</summary>
	internal static CUiKey[] Own => new[]
	{
		CUiKeys.Name("sprite") with { Bindable = true, Doc = "a sprite's name, as the .gfx files give it" },
		CUiKeys.Text("file") with { Bindable = true, Doc = "a picture file of the mod's" },
		CUiKeys.Word("source", "own") with { Doc = "in an icon's style: the picture its screen gave it" },
		CUiKeys.Name("flag_of") with { Doc = "an element of the window's: the flag of the country it shows, as its file draws it" },
		CUiKeys.Integer("frame", least: 1) with { Bindable = true, Default = "1" },
		CUiKeys.Integer("frames", least: 1) with { Doc = "how many a `file` holds side by side; a sprite's own say theirs" },
		CUiKeys.Word("fit", "stretch", "contain", "cover", "none", "scale_down", "tile", "nine") with { Default = "stretch" },
		CUiKeys.Pair("at") with { Doc = "where a fitted picture is set, as shares: `{ 0.5 0.5 }`" },
		CUiKeys.Edges("crop") with { Doc = "how much of its own edges is left out before it is fitted: its pixels, or shares of it - `4`, `{ 3% 12% 37% 12% }`" },
		CUiKeys.Colour("tint") with { Bindable = true, Doc = "a mask's red channel's colour" },
		CUiKeys.Colour("tint2") with { Bindable = true, Doc = "a mask's green channel's colour" },
		CUiKeys.Name("material"),
	};

	public static readonly CUiKind Kind = new("picture", EUiKindFamily.Part, CUiSharedKeys.Of("picture", false,
		CUiSharedKeys.NodeKeys, CUiSharedKeys.ChildKeys, Own))
	{
		Doc = "a sprite, a mask or a file",
	};
}
