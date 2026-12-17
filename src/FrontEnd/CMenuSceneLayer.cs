using Godot;
using OpenHOI3.Content.Frontend;
using OpenHOI3.Interface.Loading;

namespace OpenHOI3.FrontEnd;

/// <summary>
/// A layer of a mod's main menu scene (<c>docs/mechanics/frontendlook.md</c>, section 4.2): its picture covering the layer's
/// rectangle, drawn through <c>MenuSceneLayer.gdshader</c> with the layer's blend; the scene sets the clock and the flash.
/// </summary>
public partial class CMenuSceneLayer : Control
{
	private const string ShaderPath = "res://src/FrontEnd/MenuSceneLayer.gdshader";

	private Texture2D _picture = null!;
	private ShaderMaterial _material = null!;

	/// <summary>Has to be called before the node enters the tree.</summary>
	public void Setup(CMenuLayerLook look, Texture2D picture, Texture2D? mask, Texture2D? clip, float darken)
	{
		_picture = picture;
		MouseFilter = MouseFilterEnum.Ignore;
		string code = GD.Load<Shader>(ShaderPath).Code;
		code = look.Blend switch
		{
			EMenuLayerBlend.Add => code.Replace("//RENDER_MODE", "render_mode blend_add;"),
			// The screen's blend reads what is behind and lays the result over it whole, by the layer's alpha.
			EMenuLayerBlend.Screen => code
				.Replace("//SCREEN_UNIFORM", "uniform sampler2D screen_texture : hint_screen_texture, filter_linear;")
				.Replace("//SCREEN_BLEND", "vec3 back = texture(screen_texture, SCREEN_UV).rgb;\n"
					+ "\tc = vec4(mix(back, 1.0 - (1.0 - back) * (1.0 - clamp(c.rgb, 0.0, 1.0)), c.a), 1.0);"),
			_ => code,
		};
		_material = new ShaderMaterial { Shader = new Shader { Code = code } };
		_material.SetShaderParameter("picture", picture);
		_material.SetShaderParameter("has_mask", mask is not null);
		if (mask is not null)
		{
			_material.SetShaderParameter("mask", mask);
		}
		_material.SetShaderParameter("has_clip", clip is not null);
		if (clip is not null)
		{
			_material.SetShaderParameter("clip_picture", clip);
		}
		_material.SetShaderParameter("flicker", look.Flicker);
		_material.SetShaderParameter("flicker_speed", look.FlickerSpeed);
		_material.SetShaderParameter("alpha", look.Alpha);
		_material.SetShaderParameter("lit_alpha", look.LitAlpha);
		_material.SetShaderParameter("lit", look.Lit);
		_material.SetShaderParameter("darken", darken);
		_material.SetShaderParameter("lit_tint", new Vector3(look.LitTint.X, look.LitTint.Y, look.LitTint.Z));
		_material.SetShaderParameter("drift", new Vector2(look.Drift.X, look.Drift.Y));
		_material.SetShaderParameter("flow", new Vector2(look.Flow.X, look.Flow.Y));
		_material.SetShaderParameter("flow_cycle", look.FlowCycle);
		_material.SetShaderParameter("flow_turbulence", look.FlowTurbulence);
		_material.SetShaderParameter("warp", look.Warp);
		_material.SetShaderParameter("warp_speed", look.WarpSpeed);
		_material.SetShaderParameter("warp_scale", look.WarpScale);
		_material.SetShaderParameter("glitch", look.Glitch);
		Material = _material;
	}

	/// <summary>The scene's clock and the lightning's flash, each frame.</summary>
	public void Set(float seconds, float flash)
	{
		_material.SetShaderParameter("seconds", seconds);
		_material.SetShaderParameter("flash", flash);
	}

	public override void _Draw()
	{
		Vector2 own = _picture.GetSize();
		(System.Numerics.Vector2 at, System.Numerics.Vector2 size) = CLoadingLayout.Cover(Size.X, Size.Y, own.X, own.Y);
		DrawTextureRect(_picture, new Rect2(at.X, at.Y, size.X, size.Y), tile: false);
	}
}
