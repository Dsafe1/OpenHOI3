using System;
using Godot;
using OpenHOI3.Interface.Ui.Layout;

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
uniform vec3 into = vec3(0.0);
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
	COLOR = vec4(c * (1.0 - dark) + into * dark, COLOR.a);
}";

	private static Shader? _shader;

	private readonly ShaderMaterial _material;
	private float _dark;
	private Color _into = Colors.Black;

	/// <summary>What a press on it does; nothing where the declaration says nothing.</summary>
	public Action? Pressed { get; set; }

	/// <summary>What a click of the right button on it does, a press that became a drag being none; nothing where the declaration says nothing.</summary>
	public Action? RightPressed { get; set; }

	private readonly CUiGrip _right = new();

	/// <summary>What it covers: <c>screen</c>, <c>host</c> or <c>view</c>.</summary>
	public string Covers { get; private set; } = "screen";

	/// <summary>Its blur in canvas units, as written: a Gaussian's figure, read back at the screen's halving that matches it.</summary>
	public double Blur { get; private set; }

	/// <summary>What draws the blur; none where it has none.</summary>
	private ColorRect? _face;

	public CUiVeil()
	{
		Name = "UiVeil";
		MouseFilter = MouseFilterEnum.Stop;
		_shader ??= new Shader { Code = Code };
		_material = new ShaderMaterial { Shader = _shader };
	}

	/// <summary>
	/// All of it as a declaration has it, a theme's own after another's too: what it covers, its blur, how far what lies under it is
	/// taken towards a colour, and which - black, but where the theme gives another.
	/// </summary>
	public void Take(string covers, double blur, double dark, Color into)
	{
		(Covers, Blur) = (covers, blur);
		if (blur > 0 != _face is not null)
		{
			// The screen as it is where the veil comes to be drawn: read back once a frame by whatever asked first - a country
			// screen's backdrop - it would be the map, and not the page the veil lies on. The copy is this item's and the blur a
			// child's: the renderer halves a fresh copy again only for an item after the one that made it.
			RenderingServer.CanvasItemSetCopyToBackbuffer(GetCanvasItem(), blur > 0, new Rect2());
			_face?.QueueFree();
			_face = null;
			if (blur > 0)
			{
				_face = new ColorRect { Name = "Face", Color = Colors.White, Material = _material, MouseFilter = MouseFilterEnum.Ignore };
				_face.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
				AddChild(_face);
			}
		}
		_dark = (float)Math.Clamp(dark, 0, 1);
		_into = into;
		_material.SetShaderParameter("dark", _dark);
		_material.SetShaderParameter("into", new Vector3(into.R, into.G, into.B));
		QueueRedraw();
	}

	/// <summary>The blur set for the screen's pixels: the halving of the screen whose texel is about the blur's deviation.</summary>
	public void SetPixelScale(double scale)
	{
		double pixels = Blur * scale;
		_material.SetShaderParameter("lod", pixels <= 0.5 ? 0f : (float)Math.Log2(1 + pixels / 2));
	}

	public override void _Draw()
	{
		if (Blur <= 0)
		{
			DrawRect(new Rect2(Vector2.Zero, Size), new Color(_into, _dark));
		}
	}

	public override void _GuiInput(InputEvent @event)
	{
		if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false })
		{
			Pressed?.Invoke();
		}
		else if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Right } right)
		{
			if (right.Pressed)
			{
				_right.Press((int)MouseButton.Right, right.Position.X, right.Position.Y);
			}
			else if (_right.Release((int)MouseButton.Right, right.Position.X, right.Position.Y))
			{
				RightPressed?.Invoke();
			}
		}
		else if (@event is InputEventMouseMotion moved)
		{
			_right.Move(moved.Position.X, moved.Position.Y);
		}
		AcceptEvent();
	}
}
