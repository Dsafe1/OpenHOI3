using Godot;

namespace OpenHOI3.Ui;

/// <summary>
/// The engine's own ways of drawing a surface's items that are no material of the language's
/// (<c>docs/mechanics/uilanguage.md</c>, section 19.1): the shadow and the glow, the mask, and a fill or a picture laid on
/// by adding or multiplying. Made once for the run and shared by every surface; each node's values are the item's own.
/// </summary>
public static class CUiEngineShaders
{
	private static ShaderMaterial? _shadow;
	private static ShaderMaterial? _mask;
	private static CanvasItemMaterial? _add;
	private static CanvasItemMaterial? _multiply;

	public static ShaderMaterial Shadow => _shadow ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://src/Ui/UiShadow.gdshader") };

	public static ShaderMaterial Mask => _mask ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://src/Ui/UiMask.gdshader") };

	private static ShaderMaterial? _squeeze;

	/// <summary>The fills and the lines of a marker's plate that is narrowed between its two views.</summary>
	public static ShaderMaterial Squeeze => _squeeze ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://src/Ui/UiSqueeze.gdshader") };

	private static Shader? _lean;
	private static Shader? _raise;
	private static Shader? _lights;

	/// <summary>A plate standing up off a lean group's plane, each its own material of it.</summary>
	public static Shader Raise => _raise ??= GD.Load<Shader>("res://src/Ui/UiRaise.gdshader");

	/// <summary>An effect's lights, what stands before them holding them back: each effect's own material.</summary>
	public static Shader Lights => _lights ??= GD.Load<Shader>("res://src/Ui/Effects/UiLights.gdshader");

	/// <summary>A lean group's: its material is each group's own, its buffer and its mapping being so.</summary>
	public static Shader Lean => _lean ??= GD.Load<Shader>("res://src/Ui/UiLean.gdshader");

	/// <summary>A way of blending by its word; null for <c>mix</c>, and for <c>overlay</c> and <c>mask</c>, which are not built.</summary>
	public static Material? Blend(string blend) => blend switch
	{
		"add" => _add ??= new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
		"multiply" => _multiply ??= new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Mul },
		_ => null,
	};
}
