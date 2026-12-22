using System.Collections.Generic;
using OpenHOI3.Content.Ui.Kinds;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Registry;

/// <summary>
/// The kinds of a style's layer (<c>docs/mechanics/uilanguage.md</c>, section 9.2), each with its keys; every layer also
/// takes <see cref="Common"/>. Drawn in the order written, under the node's content.
/// </summary>
public static class CUiLayerKinds
{
	private static readonly string[] Sides = { "top", "bottom", "left", "right", "all" };

	private static readonly string[] Blends = { "mix", "add", "multiply", "overlay", "mask" };

	/// <summary>The ways of blending laid on by mixing, not built (src/Ui): overlay needs a shader, mask a buffer.</summary>
	private static readonly Dictionary<string, CUiVersion> BlendsLater = new() { ["overlay"] = CUiVersion.Later, ["mask"] = CUiVersion.Later };

	/// <summary>Every layer's: its kind, its own snap, and an alpha multiplied into what it draws (section 7).</summary>
	public static IReadOnlyList<CUiKey> Common { get; } = new[]
	{
		CUiKeys.Name("kind"),
		CUiKeys.Word("snap", "pixel", "unit", "none"),
		CUiKeys.Number("alpha", 0, 1) with { Default = "1" },
	};

	public static readonly CUiSchema Gradient = new("a gradient", new[]
	{
		CUiKeys.Colour("from") with { Bindable = true, Doc = "at the starting point: the bottom at nought degrees" },
		CUiKeys.Colour("to") with { Bindable = true },
		CUiKeys.Number("angle") with { Default = "180", Doc = "degrees, nought pointing up, clockwise" },
	});

	public static IReadOnlyList<CUiVariant> All { get; } = new[]
	{
		new CUiVariant("fill", new CUiSchema("fill", new[]
		{
			CUiKeys.Colour("colour") with { Bindable = true },
			CUiKeys.Block("gradient", _ => Gradient),
			CUiKeys.Name("material"),
			CUiKeys.Word("blend", Blends) with { Default = "mix", WordSince = BlendsLater },
		})) { Doc = "the shape filled" },
		new CUiVariant("line", new CUiSchema("line", new[]
		{
			CUiKeys.Word("side", Sides) with { Default = "all" },
			CUiKeys.Colour("colour") with { Bindable = true },
			CUiKeys.Length("width") with { Default = "1" },
			CUiKeys.Length("inset"),
			CUiKeys.Length("length") with { Doc = "a length, or a share drawn from one end" },
		})) { Doc = "a line along one side or all of the shape" },
		new CUiVariant("shadow", new CUiSchema("shadow", new[]
		{
			CUiKeys.Pair("offset"),
			CUiKeys.Length("blur") with { Least = 0 },
			CUiKeys.Length("spread"),
			CUiKeys.Colour("colour"),
			CUiKeys.Bool("inner"),
		})) { Doc = "the shape's shadow, as CSS's box shadow" },
		new CUiVariant("glow", new CUiSchema("glow", new[]
		{
			CUiKeys.Word("side", Sides) with { Default = "all" },
			CUiKeys.Length("reach"),
			CUiKeys.Colour("colour"),
		})) { Doc = "light from the shape outward or from one side" },
		new CUiVariant("bar", new CUiSchema("bar", new[]
		{
			CUiKeys.Word("side", Sides),
			CUiKeys.Length("width"),
			CUiKeys.Length("inset"),
			CUiKeys.Length("ends") with { Doc = "how far short of the side's ends it stops; its inset where not given" },
			CUiKeys.Colour("colour") with { Bindable = true },
		})) { Doc = "a mark: a filled rectangle at one side" },
		new CUiVariant("picture", new CUiSchema("picture", CUiPictureKind.Own)
			.With(CUiKeys.Word("blend", Blends) with { Default = "mix", WordSince = BlendsLater },
				CUiKeys.Edges("pad") with { Doc = "how far in from the node's edges it is fitted" })) { Doc = "a sprite or a mask" },
		new CUiVariant("none", new CUiSchema("none", System.Array.Empty<CUiKey>())) { Doc = "nothing: a state taking a layer away" },
	};
}
