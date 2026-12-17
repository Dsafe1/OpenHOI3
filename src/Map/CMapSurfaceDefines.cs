using System.Collections.Generic;
using Godot;
using OpenHOI3.Content.Shaders;
using OpenHOI3.Gfx;

namespace OpenHOI3.Map;

/// <summary>
/// The ways of drawing the land made again under the effect files' names as they now stand - the Daltonic map colours
/// switched, which the terrain's file may read (<c>docs/mechanics/shaders.md</c>, section 2): each material of a way
/// already made given the new shader and its parameters again, where it stands, so that nothing else is made anew.
/// </summary>
public partial class CMapSurface
{
	/// <summary>The effects' names the ways were made under, as <see cref="CEffectShaders.DefinesVersion"/> counts them.</summary>
	private int _definesMade = -1;

	public override void _EnterTree()
	{
		_gui.Effects.DefinesChanged += FollowDefines;
		if (_definesMade < 0)
		{
			_definesMade = _gui.Effects.DefinesVersion;
		}
		FollowDefines();
	}

	public override void _ExitTree()
	{
		_gui.Effects.DefinesChanged -= FollowDefines;
	}

	/// <summary>
	/// Whether the map's colours carry what the player knows of each province in their alpha, as an enhanced game's
	/// effect files take them under <see cref="CEngineDefines.MapColours"/> - their own brightness kept - rather than
	/// dimmed to half as the original's are (<c>docs/mechanics/shaders.md</c>, section 2).
	/// </summary>
	public bool KnowledgeInAlpha => System.Linq.Enumerable.Contains(_gui.Effects.Defines, CEngineDefines.MapColours);

	/// <summary>The effects' names the ways now draw under, as counted: the map view makes its colours again when it moves.</summary>
	public int DefinesMade => _definesMade;

	private void FollowDefines()
	{
		if (_gui.Effects.DefinesVersion == _definesMade)
		{
			return;
		}
		_definesMade = _gui.Effects.DefinesVersion;
		for (int way = 0; way < CSurfaceTile.Ways; way++)
		{
			if (_wayNodes[way] is null)
			{
				continue;
			}
			(string landTechnique, string beachTechnique, _, _) = Way(way);
			var land = Terrain(landTechnique, LandStates);
			var beach = Terrain(beachTechnique, BeachStates);
			CGodotShader?[] translations = { land.Translation, beach.Translation };
			_wayTranslations[way] = translations;
			foreach (CSurfaceTile part in _parts)
			{
				if (part.Land[way] is { } landMaterial)
				{
					landMaterial.Shader = land.Shader;
				}
				if (part.Beach[way] is { } beachMaterial)
				{
					beachMaterial.Shader = beach.Shader;
				}
				SetWayMaterials(part, way, translations);
			}
		}
		// The sea's techniques, each where made.
		foreach (string technique in new List<string>(_seaWays.Keys))
		{
			(ShaderMaterial material, _, uint layer) = _seaWays[technique];
			var effect = _gui.Effects.Get(WaterFile, technique, EShaderTarget.Spatial, device: WaterStates);
			material.Shader = effect.Shader;
			CGodotShader?[] translations = { effect.Translation };
			_seaWays[technique] = (material, translations, layer);
			SetSeaMaterial(material, translations);
			if (_camera is { } camera)
			{
				SetSeaCamera(material, translations, camera);
			}
		}
	}
}
