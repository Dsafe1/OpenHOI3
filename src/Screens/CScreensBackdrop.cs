using Godot;

namespace OpenHOI3.Screens;

/// <summary>
/// Ours, where a mod's map look asks for it (<c>screens_blur</c>, <c>docs/mechanics/countryviews.md</c>, section 6): in
/// place of the picture behind a country screen, what is drawn under it - the map, the log, the minimap, the outliner -
/// read back blurred and darkened, easing in as a screen opens and out as the last one closes. It takes the clicks the
/// picture took, so the map and what lies over it answer none while a screen is up. It reads nothing of the game.
/// </summary>
public partial class CScreensBackdrop : Control
{
	/// <summary>Seconds it takes to come in and to go.</summary>
	private const float InTime = 0.28f;
	private const float OutTime = 0.22f;

	private const string Code = @"shader_type canvas_item;
uniform sampler2D screen_tex : hint_screen_texture, filter_linear_mipmap;
uniform float blur = 2.5;
uniform float dark = 0.35;
uniform float amount = 1.0;
uniform vec3 into = vec3(0.0);
void fragment() {
	float lod = blur * amount;
	vec2 step = SCREEN_PIXEL_SIZE * exp2(lod) * 0.6;
	vec3 c = textureLod(screen_tex, SCREEN_UV, lod).rgb * 0.4;
	c += textureLod(screen_tex, SCREEN_UV + vec2(step.x, step.y), lod).rgb * 0.15;
	c += textureLod(screen_tex, SCREEN_UV + vec2(-step.x, step.y), lod).rgb * 0.15;
	c += textureLod(screen_tex, SCREEN_UV + vec2(step.x, -step.y), lod).rgb * 0.15;
	c += textureLod(screen_tex, SCREEN_UV + vec2(-step.x, -step.y), lod).rgb * 0.15;
	COLOR = vec4(c * (1.0 - dark * amount) + into * (dark * amount), 1.0);
}";

	private static readonly StringName AmountName = "amount";

	private ShaderMaterial _material = null!;
	private bool _wanted;

	/// <summary>Whether the map look now in force asks for it at all.</summary>
	public bool Wanted { get; private set; }

	/// <summary>How far it has come in, 0 to 1, eased.</summary>
	public float Amount { get; private set; }

	/// <summary>What the map is taken towards under a page: black, but where the theme of a declared interface gives its veils another colour.</summary>
	public void TakeInto(Color into) => _material.SetShaderParameter("into", new Vector3(into.R, into.G, into.B));

	/// <summary>Has to be called before the node enters the tree.</summary>
	public void Setup(float blur, float dark)
	{
		_material = new ShaderMaterial { Shader = new Shader { Code = Code } };
		TakeLook(blur, dark);
		_material.SetShaderParameter(AmountName, 0f);
	}

	/// <summary>How far it is blurred and darkened, as the map look now in force has it.</summary>
	public void TakeLook(float blur, float dark)
	{
		Wanted = blur > 0f;
		if (!Wanted)
		{
			// Gone at once: the original's picture stands behind the screens from now on.
			_wanted = false;
			_t = 0f;
			Amount = 0f;
			Visible = false;
			SetProcess(false);
		}
		_material.SetShaderParameter("blur", blur);
		_material.SetShaderParameter("dark", dark);
	}

	public override void _Ready()
	{
		Name = "ScreensBackdrop";
		MouseFilter = MouseFilterEnum.Stop;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		Material = _material;
		Visible = false;
		// Its easing goes on while the game's hours run beside the frame, as the screens' own motions do.
		ProcessMode = ProcessModeEnum.Always;
		SetProcess(false);
	}

	public override void _Draw()
	{
		DrawRect(new Rect2(Vector2.Zero, Size), Colors.White);
	}

	/// <summary>Asked in or out; it eases there by itself.</summary>
	public void SetShown(bool shown)
	{
		if (shown == _wanted)
		{
			return;
		}
		_wanted = shown;
		if (shown)
		{
			Visible = true;
		}
		SetProcess(true);
		if (!Gui.CInterfaceMotion.Animations)
		{
			_Process(Mathf.Max(InTime, OutTime));           // there, or gone, at once
		}
	}

	private float _t;

	public override void _Process(double delta)
	{
		float step = (float)Gui.CInterfaceMotion.Step(delta) / (_wanted ? InTime : OutTime);
		_t = Mathf.Clamp(_t + (_wanted ? step : -step), 0f, 1f);
		// Out of the dark quickly and settling, into it the same way back.
		Amount = 1f - (1f - _t) * (1f - _t) * (1f - _t);
		_material.SetShaderParameter(AmountName, Amount);
		if (_t <= 0f && !_wanted)
		{
			Visible = false;
			SetProcess(false);
		}
		else if (_t >= 1f && _wanted)
		{
			SetProcess(false);
		}
	}
}
