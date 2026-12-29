using Godot;

namespace OpenHOI3.Map;

/// <summary>
/// The battle plans' arrows and icons over the counters: the picture <see cref="CMapSurface.PlanPicture"/> holds, laid on
/// the screen as it is, wherever the map's camera stands (<c>docs/mechanics/battleplans.md</c>, section 11).
/// </summary>
public partial class CBattlePlanPicture : Node2D
{
	/// <summary>
	/// The picture is in linear light and multiplied by its alpha, so it is divided and converted, and is blended as the 2D
	/// is: in gamma space, as the original blends. The Compatibility renderer converts nothing.
	/// </summary>
	private const string Code = @"
		shader_type canvas_item;
		render_mode unshaded;
		uniform sampler2D plans : filter_linear, repeat_disable;
		void fragment() {
			vec4 seen = texture(plans, SCREEN_UV);
			vec3 ink = seen.a > 0.0 ? clamp(seen.rgb / seen.a, 0.0, 1.0) : vec3(0.0);
#if CURRENT_RENDERER != RENDERER_COMPATIBILITY
			ink = mix(1.055 * pow(ink, vec3(1.0 / 2.4)) - 0.055, ink * 12.92, lessThan(ink, vec3(0.0031308)));
#endif
			COLOR = vec4(ink, seen.a);
		}";

	private Rect2 _cover;

	/// <param name="map">The map's size: what is covered is several of it, so that no camera sees past it.</param>
	public void Setup(Texture2D picture, Vector2 map)
	{
		var material = new ShaderMaterial { Shader = new Shader { Code = Code } };
		material.SetShaderParameter("plans", picture);
		Material = material;
		_cover = new Rect2(-map * 2f, map * 5f);
	}

	public override void _Draw() => DrawRect(_cover, Colors.White);
}
