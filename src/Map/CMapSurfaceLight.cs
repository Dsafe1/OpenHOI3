using System;
using System.Threading.Tasks;
using Godot;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.Shaders;
using OpenHOI3.Interface.Map;

namespace OpenHOI3.Map;

/// <summary>
/// Ours, for an enhanced mod's map look with a <c>lamp</c> (<c>docs/mechanics/mapdraw.md</c>, section 9): the light on the
/// land (<see cref="CMapLight"/>), given to a land effect as <see cref="LightTexture"/>, run out softly over the map, and
/// <see cref="LightOfTexture"/>, each province's own, laid out as the lookups. Each holds two, the light so far and the light
/// to come to, and <c>OpenhoiLightShare</c>, a global uniform, says how far it has come. Made on a worker, and only where a
/// province's light is another than it was.
/// </summary>
public partial class CMapSurface
{
	/// <summary>The textures' names in an effect file.</summary>
	public const string LightTexture = "OpenhoiLight";
	public const string LightOfTexture = "OpenhoiLightOf";

	/// <summary>How far the light has come, by its name in an effect file.</summary>
	public const string LightShareName = "OpenhoiLightShare";

	private const string SharedLight = "fx_map_light";

	private static readonly StringName SharedLightName = SharedLight;

	private CMapLight? _lightMaker;
	private ImageTexture? _lightTexture, _lightOfTexture;
	private byte[]? _light, _lightPairs, _lightOfPairs;
	private Task<(byte[] Soft, byte[] Of)>? _lightTask;
	private (byte[] Light, CMapLampLook Lamp)? _lightAgain;
	private float _lightShare = 1f, _lightTime;
	private int _lightGeneration;

	/// <summary>The light forgotten, as the surface goes to another view: the next is there at once.</summary>
	private void ClearLight()
	{
		_lightGeneration++;
		_lightAgain = null;
		_light = null;
		_lightPairs = _lightOfPairs = null;
	}

	/// <summary>The one texture or the other, everything lit until a light is made.</summary>
	private ImageTexture LightTextureOf(string name)
	{
		return name == LightTexture ? _lightTexture ??= AllLit() : _lightOfTexture ??= AllLit();
	}

	private static ImageTexture AllLit() => ImageTexture.CreateFromImage(Image.CreateFromData(1, 1, false, Image.Format.Rg8, new byte[] { 255, 255 }));

	/// <summary>Each province's light, a byte each: nothing where it is as it was, the last asked for followed once a run is done.</summary>
	public void SetLight(byte[] light, CMapLampLook lamp)
	{
		if (_light is { } now && now.AsSpan().SequenceEqual(light))
		{
			return;
		}
		light = (byte[])light.Clone();
		_light = light;
		if (_lightTask is not null)
		{
			_lightAgain = (light, lamp);
			return;
		}
		bool[] land = new bool[_map.ProvinceCount];
		if (_lightMaker is null)
		{
			for (int id = 1; id < land.Length; id++)
			{
				land[id] = !_map.IsSea(id);
			}
		}
		int generation = _lightGeneration;
		_lightTask = Task.Run(() =>
		{
			CMapLight maker = _lightMaker ??= new CMapLight(_map.Width, _map.Height, _map.Raster, id => id < land.Length && land[id]);
			var of = new byte[LookupSize * LookupSize];
			Array.Copy(light, of, Math.Min(light.Length, of.Length));
			return (maker.Soft(light, lamp.Spread), of);
		});
		_lightTask.ContinueWith(_ => Callable.From(() => LightDone(generation, lamp.Time)).CallDeferred());
	}

	private void LightDone(int generation, float time)
	{
		Task<(byte[] Soft, byte[] Of)>? task = _lightTask;
		_lightTask = null;
		if (!IsInstanceValid(this) || task is null)
		{
			return;
		}
		if (task.IsFaulted)
		{
			GD.PushError($"Map light: {task.Exception?.GetBaseException().Message}");
		}
		else if (generation == _lightGeneration && _lightMaker is { } maker)
		{
			bool first = _lightPairs is null;
			_lightPairs = CMapLight.Pairs(_lightPairs, Eased, task.Result.Soft);
			_lightOfPairs = CMapLight.Pairs(_lightOfPairs, Eased, task.Result.Of);
			Give(LightTextureOf(LightTexture), _lightPairs, maker.Width, maker.Height);
			Give(LightTextureOf(LightOfTexture), _lightOfPairs, LookupSize, LookupSize);
			_lightTime = time;
			ShowLight(first || time <= 0f ? 1f : 0f);
		}
		if (_lightAgain is { } again)
		{
			_lightAgain = null;
			_light = null;
			SetLight(again.Light, again.Lamp);
		}
	}

	/// <summary>A texture given its bytes in place, so that every material that has it draws them.</summary>
	private static void Give(ImageTexture texture, byte[] pairs, int width, int height)
	{
		using Image made = Image.CreateFromData(width, height, false, Image.Format.Rg8, pairs);
		if (texture.GetWidth() == width && texture.GetHeight() == height)
		{
			texture.Update(made);
		}
		else
		{
			texture.SetImage(made);
		}
	}

	private void ShowLight(float share)
	{
		_lightShare = share;
		RenderingServer.GlobalShaderParameterSet(SharedLightName, Eased);
		// The sea's few materials take no shared parameter.
		foreach ((ShaderMaterial material, CGodotShader?[] translations, _) in _seaWays.Values)
		{
			Set(material, translations, LightShareName, Eased);
		}
	}

	/// <summary>How far the light has come, slow at both ends.</summary>
	private float Eased => _lightShare * _lightShare * (3f - 2f * _lightShare);

	/// <summary>A frame of the light's way to where it belongs; nothing once it is there.</summary>
	public void StepLight(double delta)
	{
		if (_lightShare < 1f)
		{
			ShowLight(Mathf.Min(1f, _lightShare + Mathf.Min((float)delta, 1f / 30f) / Mathf.Max(_lightTime, 0.001f)));
		}
	}
}
