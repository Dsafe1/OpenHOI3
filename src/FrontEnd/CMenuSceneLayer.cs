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
	/// <summary>The shader parameters this file sets, each name made once: a name given as text is a new tracked
	/// StringName at every call, and set every frame they kept the collector busy (frontendlook.md, section 10).</summary>
	private static class ShaderNamesMenuSceneLayer
	{
		public static readonly Godot.StringName N_alpha = "alpha";
		public static readonly Godot.StringName N_clip_picture = "clip_picture";
		public static readonly Godot.StringName N_darken = "darken";
		public static readonly Godot.StringName N_drift = "drift";
		public static readonly Godot.StringName N_flash = "flash";
		public static readonly Godot.StringName N_flicker = "flicker";
		public static readonly Godot.StringName N_flicker_speed = "flicker_speed";
		public static readonly Godot.StringName N_flow = "flow";
		public static readonly Godot.StringName N_flow_cycle = "flow_cycle";
		public static readonly Godot.StringName N_flow_turbulence = "flow_turbulence";
		public static readonly Godot.StringName N_glitch = "glitch";
		public static readonly Godot.StringName N_has_clip = "has_clip";
		public static readonly Godot.StringName N_has_mask = "has_mask";
		public static readonly Godot.StringName N_lit = "lit";
		public static readonly Godot.StringName N_lit_alpha = "lit_alpha";
		public static readonly Godot.StringName N_lit_tint = "lit_tint";
		public static readonly Godot.StringName N_mask = "mask";
		public static readonly Godot.StringName N_picture = "picture";
		public static readonly Godot.StringName N_seconds = "seconds";
		public static readonly Godot.StringName N_warp = "warp";
		public static readonly Godot.StringName N_warp_scale = "warp_scale";
		public static readonly Godot.StringName N_warp_speed = "warp_speed";
	}

	private const string ShaderPath = "res://src/FrontEnd/MenuSceneLayer.gdshader";

	private Texture2D _picture = null!;
	private ShaderMaterial _material = null!;
	private bool _byHeight;
	private System.Numerics.Vector2 _cropStart, _cropShare;

	/// <summary>Has to be called before the node enters the tree.</summary>
	public void Setup(CMenuLayerLook look, Texture2D picture, Texture2D? mask, Texture2D? clip, float darken)
	{
		_picture = picture;
		_byHeight = look.ByHeight;
		_cropStart = look.CropStart;
		_cropShare = look.CropEnd - look.CropStart;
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
		_material.SetShaderParameter(ShaderNamesMenuSceneLayer.N_picture, picture);
		_material.SetShaderParameter(ShaderNamesMenuSceneLayer.N_has_mask, mask is not null);
		if (mask is not null)
		{
			_material.SetShaderParameter(ShaderNamesMenuSceneLayer.N_mask, mask);
		}
		_material.SetShaderParameter(ShaderNamesMenuSceneLayer.N_has_clip, clip is not null);
		if (clip is not null)
		{
			_material.SetShaderParameter(ShaderNamesMenuSceneLayer.N_clip_picture, clip);
		}
		_material.SetShaderParameter(ShaderNamesMenuSceneLayer.N_flicker, look.Flicker);
		_material.SetShaderParameter(ShaderNamesMenuSceneLayer.N_flicker_speed, look.FlickerSpeed);
		_material.SetShaderParameter(ShaderNamesMenuSceneLayer.N_alpha, look.Alpha);
		_material.SetShaderParameter(ShaderNamesMenuSceneLayer.N_lit_alpha, look.LitAlpha);
		_material.SetShaderParameter(ShaderNamesMenuSceneLayer.N_lit, look.Lit);
		_material.SetShaderParameter(ShaderNamesMenuSceneLayer.N_darken, darken);
		_material.SetShaderParameter(ShaderNamesMenuSceneLayer.N_lit_tint, new Vector3(look.LitTint.X, look.LitTint.Y, look.LitTint.Z));
		_material.SetShaderParameter(ShaderNamesMenuSceneLayer.N_drift, new Vector2(look.Drift.X, look.Drift.Y));
		_material.SetShaderParameter(ShaderNamesMenuSceneLayer.N_flow, new Vector2(look.Flow.X, look.Flow.Y));
		_material.SetShaderParameter(ShaderNamesMenuSceneLayer.N_flow_cycle, look.FlowCycle);
		_material.SetShaderParameter(ShaderNamesMenuSceneLayer.N_flow_turbulence, look.FlowTurbulence);
		_material.SetShaderParameter(ShaderNamesMenuSceneLayer.N_warp, look.Warp);
		_material.SetShaderParameter(ShaderNamesMenuSceneLayer.N_warp_speed, look.WarpSpeed);
		_material.SetShaderParameter(ShaderNamesMenuSceneLayer.N_warp_scale, look.WarpScale);
		_material.SetShaderParameter(ShaderNamesMenuSceneLayer.N_glitch, look.Glitch);
		Material = _material;
	}

	/// <summary>The scene's clock and the lightning's flash, each frame.</summary>
	public void Set(float seconds, float flash)
	{
		_material.SetShaderParameter(ShaderNamesMenuSceneLayer.N_seconds, seconds);
		_material.SetShaderParameter(ShaderNamesMenuSceneLayer.N_flash, flash);
	}

	/// <summary>
	/// Where its picture lies in a rectangle of a size: covering it, or as high as it and in its middle - by the part of it that is
	/// shown (<c>crop_start</c>, <c>crop_end</c>), what is cut off standing outside.
	/// </summary>
	public (System.Numerics.Vector2 At, System.Numerics.Vector2 Size) Lies(Vector2 room)
	{
		Vector2 own = _picture.GetSize();
		float wide = own.X * _cropShare.X, high = own.Y * _cropShare.Y;
		(System.Numerics.Vector2 at, System.Numerics.Vector2 size) = _byHeight ? CLoadingLayout.ByHeight(room.X, room.Y, wide, high) : CLoadingLayout.Cover(room.X, room.Y, wide, high);
		size /= _cropShare;
		return (at - _cropStart * size, size);
	}

	public override void _Draw()
	{
		(System.Numerics.Vector2 at, System.Numerics.Vector2 size) = Lies(Size);
		DrawTextureRect(_picture, new Rect2(at.X, at.Y, size.X, size.Y), tile: false);
	}
}
