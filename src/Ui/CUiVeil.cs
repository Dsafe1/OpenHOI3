using System;
using Godot;

namespace OpenHOI3.Ui;

/// <summary>
/// A declared window's veil (<c>docs/mechanics/uilanguage.md</c>, section 16): the window's first child, so under all of
/// it, covering the screen or the window's host - what lies under it read back live, blurred and darkened, every frame,
/// no picture of it taken - and taking every press there, so the map and the windows under it answer none while the
/// window is up. Its surface keeps it over what it covers as the window moves, and fades it with the window. A press on
/// it does what the declaration's <c>press</c> says, once the button comes up.
/// </summary>
public partial class CUiVeil : Control
{
	private const string Code = @"shader_type canvas_item;
uniform sampler2D screen_tex : hint_screen_texture, filter_linear_mipmap;
uniform float lod = 0.0;
uniform float dark = 0.5;
void fragment() {
	vec3 c = textureLod(screen_tex, SCREEN_UV, lod).rgb;
	if (lod > 0.0) {
		vec2 step = SCREEN_PIXEL_SIZE * exp2(lod) * 0.6;
		c = c * 0.4;
		c += textureLod(screen_tex, SCREEN_UV + vec2(step.x, step.y), lod).rgb * 0.15;
		c += textureLod(screen_tex, SCREEN_UV + vec2(-step.x, step.y), lod).rgb * 0.15;
		c += textureLod(screen_tex, SCREEN_UV + vec2(step.x, -step.y), lod).rgb * 0.15;
		c += textureLod(screen_tex, SCREEN_UV + vec2(-step.x, -step.y), lod).rgb * 0.15;
	}
	COLOR = vec4(c * (1.0 - dark), COLOR.a);
}";

	private static Shader? _shader;

	private readonly ShaderMaterial _material;

	/// <summary>What a press on it does; nothing where the declaration says nothing.</summary>
	public Action? Pressed { get; set; }

	/// <summary>What it covers: <c>screen</c> or <c>host</c>.</summary>
	public string Covers { get; }

	/// <summary>Its blur in canvas units, as written: a Gaussian's figure, read back at the screen's halving that matches it.</summary>
	public double Blur { get; }

	public CUiVeil(string covers, double dark, double blur)
	{
		Name = "UiVeil";
		Covers = covers;
		Blur = blur;
		MouseFilter = MouseFilterEnum.Stop;
		_shader ??= new Shader { Code = Code };
		_material = new ShaderMaterial { Shader = _shader };
		_material.SetShaderParameter("dark", (float)Math.Clamp(dark, 0, 1));
		Material = _material;
	}

	/// <summary>The blur set for the screen's pixels: the halving of the screen whose texel is about the blur's deviation.</summary>
	public void SetPixelScale(double scale)
	{
		double pixels = Blur * scale;
		_material.SetShaderParameter("lod", pixels <= 0.5 ? 0f : (float)Math.Log2(1 + pixels / 2));
	}

	public override void _Draw()
	{
		DrawRect(new Rect2(Vector2.Zero, Size), Colors.White);
	}

	public override void _GuiInput(InputEvent @event)
	{
		if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false })
		{
			Pressed?.Invoke();
		}
		AcceptEvent();
	}
}
