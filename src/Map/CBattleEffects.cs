using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Map;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Map;

/// <summary>
/// Ours, where a mod's map look asks (<c>docs/mechanics/mapbattles.md</c>): the battles the player sees shown on the ground -
/// tracers, shells and smoke between the counters, ships, bombers, fighters - under the names, the counters and the markers. All
/// of them are one drawing of many quads that MapBattle.gdshader works out from each battle's figures and a clock; a frame sets
/// the clock, and the figures only as they change or the camera moves. With no battle in view it is hidden. The game is read
/// where the markers read it, and never in a frame's own step: it goes on while the game's hours run beside the frame.
/// </summary>
public partial class CBattleEffects : Node2D
{
	/// <summary>The quads of a fight, the shader's <c>per_lane</c>.</summary>
	private const int QuadsEach = 118;

	/// <summary>Farther out than this, screen pixels to a map pixel, nothing is drawn: the light has gone by then.</summary>
	private const float LeastZoom = 0.5f;

	/// <summary>The shader's parameters, each name made once (<c>frontendlook.md</c>, section 10).</summary>
	private static class Names
	{
		public static readonly StringName Lanes = "lanes", Clock = "clock", Drift = "drift", Breath = "breath", Zoom = "zoom", Smoke = "smoke",
			PerLane = "per_lane", Origin = "lean_origin", Eye = "lean_eye", Right = "lean_right", Up = "lean_up", Forward = "lean_forward",
			Tan = "lean_tan", Centre = "lean_centre", Screen = "lean_screen", MapSize = "lean_map", Fire = "fire_colour", Glow = "glow_colour",
			Own = "own_tracer", Enemy = "enemy_tracer", SmokeColour = "smoke_colour", Dust = "dust_colour", Water = "water_colour",
			LightDay = "light_day",
			LightNight = "light_night", Strength = "smoke_strength", Paused = "paused_light";
	}

	private static readonly int StepSection = Debug.CFrameSections.Register("battles on the map");

	/// <summary>The smoke's picture, made once on a worker, and the same for every game.</summary>
	private static Task<byte[]>? _noise;
	private static ImageTexture? _noiseTexture;

	private readonly CBattleStage _stage = new();
	private readonly List<CBattleScene> _scenes = new();
	private readonly System.Numerics.Vector4[] _written = new System.Numerics.Vector4[CBattleEffectsLook.Greatest * CBattleStage.VectorsEach];
	private readonly Vector4[] _lanes = new Vector4[CBattleEffectsLook.Greatest * CBattleStage.VectorsEach];
	private CMap _map = null!;
	private ShaderMaterial? _material;
	private MultiMesh? _quads;
	private CBattleEffectsLook? _look;
	private int _shown;
	private float _breath = -1f;

	/// <summary>How the camera last stood, and whether what is in view is to be worked out again.</summary>
	private (Vector2 Centre, float Zoom, Vector2 Screen, float Tilt, float Turn) _stands = (Vector2.Zero, 1f, Vector2.One, 0f, 0f);
	private CLeanView? _lean;
	private bool _viewMoved = true;

	/// <summary>Whether the game stands still: paused, or its clock stopped.</summary>
	public Func<bool> Paused { get; set; } = () => false;

	/// <summary>How the mod's look has the battles; null, none is drawn.</summary>
	public CBattleEffectsLook? Look
	{
		get => _look;
		set
		{
			_look = value;
			if (On)
			{
				Prepare();
			}
			else
			{
				Stop();
			}
			TakeLook();
		}
	}

	private bool On => _look is { Most: > 0 } && Gui.CInterfaceMotion.Battles;

	public void Setup(CMap map)
	{
		_map = map;
		Visible = false;
		// It draws nothing of the game's and keeps its own time.
		ProcessMode = ProcessModeEnum.Always;
	}

	/// <summary>The fights there are now, read where the markers are: the game stands still for it.</summary>
	/// <param name="placeOf">Where a unit's counter stands, on the middle copy of the map.</param>
	/// <param name="pointOf">Where a province's units stand.</param>
	public void Refresh(CGameState state, CCountryTag? player, Func<CUnit, Vector2> placeOf, Func<int, Vector2> pointOf)
	{
		if (!On)
		{
			Stop();
			return;
		}
		CBattleScenes.Read(state, player, unit => Told(placeOf(unit)), province => Told(pointOf(province)), IsWater, _map.Width, _scenes, Gui.CInterfaceMotion.Allies);
		Prepare();
		_stage.Take(_scenes, Paused());
	}

	private bool IsWater(System.Numerics.Vector2 at)
	{
		int x = Mathf.PosMod((int)at.X, _map.Width), y = (int)at.Y;
		return y >= 0 && y < _map.Height && _map.IsSea(_map.ProvinceAt(x, _map.DisplayRow(y)));
	}

	private static System.Numerics.Vector2 Told(Vector2 point) => new(point.X, point.Y);

	/// <summary>The camera as it stands, told each time it may have moved.</summary>
	/// <param name="lean">The leant view, or null where the camera looks straight down.</param>
	public void ViewChanged(Vector2 centre, float zoom, Vector2 screen, CLeanView? lean)
	{
		var stands = (centre, zoom, screen, lean?.Camera.Tilt ?? 0f, lean?.Camera.Turn ?? 0f);
		if (stands == _stands)
		{
			return;
		}
		_stands = stands;
		_lean = lean;
		_viewMoved = true;
	}

	public override void _Process(double delta)
	{
		if (!_stage.Any)
		{
			if (!_drawnOnce && _material is not null && SmokeReady())
			{
				DrawOnce();
			}
			else if (Visible)
			{
				Visible = false;
			}
			return;
		}
		var started = Debug.CFrameSections.Start();
		StepFrame((float)delta);
		Debug.CFrameSections.Stop(StepSection, started);
	}

	private void StepFrame(float seconds)
	{
		if (!On)
		{
			Stop();
			return;
		}
		_stage.Step(seconds, Paused());
		if (_material is null || !SmokeReady())
		{
			return;
		}
		if (_viewMoved || _stage.Moved)
		{
			Lay();
		}
		if (_shown == 0)
		{
			return;
		}
		_material.SetShaderParameter(Names.Clock, _stage.Clock);
		_material.SetShaderParameter(Names.Drift, _stage.Drift);
		if (_breath != _stage.Breath)
		{
			_breath = _stage.Breath;
			_material.SetShaderParameter(Names.Breath, _breath);
		}
	}

	/// <summary>
	/// Drawn for one frame with a single quad that is nothing, so that the renderer has made what it needs for the shader while a
	/// game opens and not in the frame the first battle of it is seen.
	/// </summary>
	private void DrawOnce()
	{
		_drawnOnce = true;
		Array.Clear(_lanes);
		_material!.SetShaderParameter(Names.Lanes, _lanes);
		_quads!.VisibleInstanceCount = 1;
		Visible = true;
	}

	private bool _drawnOnce;

	/// <summary>The fights in view given to the shader, and with them the camera, where it has moved.</summary>
	private void Lay()
	{
		Vector2 half = _stands.Screen / _stands.Zoom / 2f;
		(System.Numerics.Vector2 least, System.Numerics.Vector2 greatest) = _lean?.Seen()
			?? (Told(_stands.Centre - half), Told(_stands.Centre + half));
		_shown = _stands.Zoom < LeastZoom ? 0 : _stage.Write(least, greatest, _map.Width, _look!.Most, _written);
		if (_shown != 0)
		{
			for (int index = 0; index < _shown * CBattleStage.VectorsEach; index++)
			{
				System.Numerics.Vector4 at = _written[index];
				_lanes[index] = new Vector4(at.X, at.Y, at.Z, at.W);
			}
			_material!.SetShaderParameter(Names.Lanes, _lanes);
			_quads!.VisibleInstanceCount = _shown * QuadsEach;
			if (_viewMoved || _cameraOwed)
			{
				LayCamera();
			}
		}
		// With nothing in view the shader is told where the camera is as the next fight comes into it.
		_cameraOwed = _shown == 0;
		_viewMoved = false;
		if (Visible != (_shown != 0))
		{
			Visible = _shown != 0;
		}
	}

	/// <summary>Whether the camera may have moved while nothing was in view, and the shader has not been told.</summary>
	private bool _cameraOwed = true;

	/// <summary>The camera as MapLean.gdshader is given it, straight down where it does not lean.</summary>
	private void LayCamera()
	{
		(Vector2 centre, float zoom, Vector2 screen, float tilt, float turn) = _stands;
		float tan = Mathf.Tan(CMapSurfaceCamera.FieldOfView / 2f), height = screen.Y / zoom / (2f * tan);
		var eye = new Vector3(-height * Mathf.Sin(tilt) * Mathf.Sin(turn), height * Mathf.Cos(tilt), -height * Mathf.Sin(tilt) * Mathf.Cos(turn));
		Vector3 forward = -eye.Normalized();
		Vector3 right = new Vector3(0f, 0f, 1f).Cross(forward).Normalized();
		_material!.SetShaderParameter(Names.Origin, new Vector2(centre.X - 0.5f, _map.Height - 0.5f - centre.Y));
		_material.SetShaderParameter(Names.Eye, eye);
		_material.SetShaderParameter(Names.Forward, forward);
		_material.SetShaderParameter(Names.Right, right);
		_material.SetShaderParameter(Names.Up, forward.Cross(right));
		_material.SetShaderParameter(Names.Tan, new Vector2(tan * screen.X / screen.Y, tan));
		_material.SetShaderParameter(Names.Centre, centre);
		_material.SetShaderParameter(Names.Screen, screen);
		_material.SetShaderParameter(Names.Zoom, zoom);
	}

	private void Stop()
	{
		_stage.Clear();
		_shown = 0;
		Visible = false;
	}

	/// <summary>The drawing made as a game that has the mod's look is, or as the player's box is ticked: the quads, all of them the same, and the shader's material.</summary>
	private void Prepare()
	{
		if (_material is not null)
		{
			return;
		}
		_noise ??= Task.Run(CSmokeNoise.Make);
		_material = new ShaderMaterial { Shader = GD.Load<Shader>("res://src/Map/MapBattle.gdshader") };
		_material.SetShaderParameter(Names.PerLane, QuadsEach);
		_material.SetShaderParameter(Names.MapSize, new Vector2(_map.Width, _map.Height));
		TakeLook();
		var arrays = new Godot.Collections.Array();
		arrays.Resize((int)Mesh.ArrayType.Max);
		Vector2[] corners = { Vector2.Zero, new(1f, 0f), Vector2.One, new(0f, 1f) };
		arrays[(int)Mesh.ArrayType.Vertex] = corners;
		arrays[(int)Mesh.ArrayType.TexUV] = corners;
		arrays[(int)Mesh.ArrayType.Index] = new[] { 0, 1, 2, 0, 2, 3 };
		var quad = new ArrayMesh();
		quad.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
		const int Quads = CBattleEffectsLook.Greatest * QuadsEach;
		// A quad's place is the shader's, from its number: every instance stands where the map does.
		var places = new float[Quads * 8];
		for (int index = 0; index < Quads; index++)
		{
			places[index * 8] = places[index * 8 + 5] = 1f;
		}
		_quads = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform2D, Mesh = quad, InstanceCount = Quads, Buffer = places };
		_quads.VisibleInstanceCount = 0;
		Material = _material;
		// The quads all stand on one another until the shader has placed them, so the item is never left out for where they are.
		RenderingServer.CanvasItemSetCustomRect(GetCanvasItem(), true, new Rect2(-1e6f, -1e6f, 2e6f, 2e6f));
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (_quads is not null)
		{
			DrawMultimesh(_quads, null);
		}
	}

	/// <summary>Whether the smoke's picture is made; it is given to the shader in the frame it is.</summary>
	private bool SmokeReady()
	{
		if (_smokeGiven)
		{
			return true;
		}
		if (_noiseTexture is null)
		{
			if (_noise is not { IsCompletedSuccessfully: true } made)
			{
				if (_noise is { IsFaulted: true } failed && !_smokeFailed)
				{
					_smokeFailed = true;
					GD.PushError($"The battle effects' smoke could not be made, and none of them are drawn: {failed.Exception!.GetBaseException().Message}");
				}
				return false;
			}
			Image image = Image.CreateFromData(CSmokeNoise.Side, CSmokeNoise.Side, false, Image.Format.Rg8, made.Result);
			image.GenerateMipmaps();
			_noiseTexture = ImageTexture.CreateFromImage(image);
		}
		_material!.SetShaderParameter(Names.Smoke, _noiseTexture);
		_smokeGiven = true;
		return true;
	}

	private bool _smokeGiven;
	private bool _smokeFailed;

	private void TakeLook()
	{
		if (_material is null || _look is not { } look)
		{
			return;
		}
		_material.SetShaderParameter(Names.Fire, Colour(look.Fire));
		_material.SetShaderParameter(Names.Glow, Colour(look.Glow));
		_material.SetShaderParameter(Names.Own, Colour(look.OwnTracer));
		_material.SetShaderParameter(Names.Enemy, Colour(look.EnemyTracer));
		_material.SetShaderParameter(Names.SmokeColour, Colour(look.SmokeColour));
		_material.SetShaderParameter(Names.Dust, Colour(look.Dust));
		_material.SetShaderParameter(Names.Water, Colour(look.Water));
		_material.SetShaderParameter(Names.LightDay, look.LightDay);
		_material.SetShaderParameter(Names.LightNight, look.LightNight);
		_material.SetShaderParameter(Names.Strength, look.Smoke);
		_material.SetShaderParameter(Names.Paused, look.Paused);
	}

	private static Vector3 Colour(System.Numerics.Vector3 colour) => new(colour.X, colour.Y, colour.Z);
}
