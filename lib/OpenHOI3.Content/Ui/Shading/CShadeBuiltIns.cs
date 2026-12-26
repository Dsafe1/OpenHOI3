using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Content.Ui.Shading;

/// <summary>
/// Every built-in name of the shading language, with its types, its capability and the version that added it - the
/// table of <c>docs/mechanics/uilanguage.md</c>, section 15.4, and the shading entries of the registry (sections 5 and
/// 21): a new input or function is a row here, its line in <see cref="CShadeGodotWriter"/>, a test of each, and a row
/// in the reference. GLSL ES 3.00's standard functions the language keeps are the capability <c>shade</c> itself; the
/// engine's own each name a capability, a family sharing one (<c>shade_screen</c>, <c>shade_noise</c>...).
/// A constant table, not state.
/// </summary>
public static class CShadeBuiltIns
{
	/// <summary>The capability of the language itself: what any file can lean on.</summary>
	public const string Language = "shade";

	private const string G = CShadeSignature.GenType;

	private static CShadeBuiltIn Input(string name, EShadeType type, string capability, string @is, bool screen = false) =>
		new(name, EShadeBuiltInKind.Input, type, Array.Empty<CShadeSignature>(), capability, 1, @is, screen);

	private static CShadeBuiltIn Function(string name, string capability, string @is, params CShadeSignature[] forms) =>
		new(name, EShadeBuiltInKind.Function, EShadeType.Void, forms, capability, 1, @is);

	private static CShadeSignature Form(string returns, params string[] parameters) => new(returns, parameters);

	private static CShadeBuiltIn Standard(string name, params CShadeSignature[] forms) =>
		Function(name, Language, "GLSL ES 3.00's", forms);

	private static readonly string[] States = { "hover", "held", "chosen", "checked", "disabled", "urgent", "focus", "open" };

	/// <summary>Every entry, inputs first, then the engine's functions, then GLSL's.</summary>
	public static IReadOnlyList<CShadeBuiltIn> All { get; } = new List<CShadeBuiltIn>
	{
		Input("uv", EShadeType.Vec2, Language, "where the pixel is in the node's rectangle, nought to one"),
		Input("at", EShadeType.Vec2, Language, "where the pixel is in the node's rectangle, in units of the canvas"),
		Input("size", EShadeType.Vec2, Language, "the node's size in units"),
		Input("pixel", EShadeType.Float, Language, "how many units one pixel of the screen is, here"),
		Input("time", EShadeType.Float, Language, "seconds by the clock on the wall, unheld"),
		Input("base", EShadeType.Vec4, Language,
			"what the layer would draw here without the material: a fill's colour, or the picture's pixel before the layer's tint"),
		Input("seed", EShadeType.Float, "shade_seed", "a number of this node's own, nought to one, the same every frame"),
	}
	.Concat(States.Select(state => Input(state, EShadeType.Float, "shade_states",
		$"the node's state {state}, nought to one as eased by the style's transition")))
	.Concat(new[]
	{
		Input("changed", EShadeType.Float, "shade_changed",
			"one as the node's value changes, falling to nought over its change's time; negative for down"),
		Input("edge", EShadeType.Float, "shade_edge",
			"how far inside the node's shape the pixel is, in units, by the nearest side or cut; negative outside"),
		Input("tint", EShadeType.Vec4, "shade_tint", "the layer's tint, white where it has none"),
		Input("picture_pixel", EShadeType.Vec2, "shade_picture", "one pixel of the layer's picture, in uv"),
		Input("flash", EShadeType.Float, "shade_flash", "how bright the front end's lightning is this frame"),
		Input("lit_for", EShadeType.Float, "shade_lit_for", "seconds since the front end's scene was first lit up; a great many where there is none"),
		Input("woken_for", EShadeType.Float, "shade_woken_for", "seconds since an animation with `wakes = yes` last began; a great many where none has"),
		Input("screen_uv", EShadeType.Vec2, "shade_screen", "where the pixel is on the screen, nought to one", screen: true),

		Function("picture", "shade_picture",
			"the layer's picture at a place, nought to one over the sprite's own frame; clear outside it",
			Form("vec4", "vec2")),
		Function("picture_blurred", "shade_picture", "the same, blurred by so many of the picture's pixels",
			Form("vec4", "vec2", "float")),
		Function("noise", "shade_noise", "value noise, the same on every renderer", Form("float", "vec2")),
		Function("hash", "shade_noise", "a hash nought to one, the same on every renderer",
			Form("float", "vec2"), Form("float", "float")),
		Function("screen", "shade_screen", "what is behind, at a place on the screen nought to one", Form("vec4", "vec2"))
			with { Screen = true },
		Function("screen_blurred", "shade_screen", "the same, blurred by so many units", Form("vec4", "vec2", "float"))
			with { Screen = true },
		Function("content", "shade_group", "what a group's children drew, at another place: for kind group, not yet built",
			Form("vec4", "vec2")) with { Available = false },

		Standard("abs", Form(G, G), Form("int", "int")),
		Standard("sign", Form(G, G), Form("int", "int")),
		Standard("floor", Form(G, G)),
		Standard("ceil", Form(G, G)),
		Standard("fract", Form(G, G)),
		Standard("mod", Form(G, G, G), Form(G, G, "float")),
		Standard("min", Form(G, G, G), Form(G, G, "float"), Form("int", "int", "int")),
		Standard("max", Form(G, G, G), Form(G, G, "float"), Form("int", "int", "int")),
		Standard("clamp", Form(G, G, G, G), Form(G, G, "float", "float"), Form("int", "int", "int", "int")),
		Standard("mix", Form(G, G, G, G), Form(G, G, G, "float")),
		Standard("step", Form(G, G, G), Form(G, "float", G)),
		Standard("smoothstep", Form(G, G, G, G), Form(G, "float", "float", G)),
		Standard("sqrt", Form(G, G)),
		Standard("inversesqrt", Form(G, G)),
		Standard("pow", Form(G, G, G)),
		Standard("exp", Form(G, G)),
		Standard("exp2", Form(G, G)),
		Standard("log", Form(G, G)),
		Standard("log2", Form(G, G)),
		Standard("sin", Form(G, G)),
		Standard("cos", Form(G, G)),
		Standard("tan", Form(G, G)),
		Standard("atan", Form(G, G), Form(G, G, G)),
		Standard("length", Form("float", G)),
		Standard("distance", Form("float", G, G)),
		Standard("dot", Form("float", G, G)),
		Standard("cross", Form("vec3", "vec3", "vec3")),
		Standard("normalize", Form(G, G)),
		Standard("reflect", Form(G, G, G)),
	})
	.ToList();

	private static readonly Dictionary<string, CShadeBuiltIn> ByName = All.ToDictionary(b => b.Name, StringComparer.Ordinal);

	/// <summary>The entry of a name, or null.</summary>
	public static CShadeBuiltIn? Find(string name) => ByName.TryGetValue(name, out CShadeBuiltIn? found) ? found : null;

	/// <summary>The eight states of section 9.3, in the order the writer packs them.</summary>
	public static IReadOnlyList<string> StateNames => States;

	/// <summary>Every capability the table names, each once, in the order first named.</summary>
	public static IReadOnlyList<string> Capabilities { get; } = All.Select(b => b.Capability).Distinct().ToList();
}
