using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.Shaders;
using OpenHOI3.Gfx;

namespace OpenHOI3.Map;

/// <summary>
/// The mod's map look as the surface draws by it, and taken anew as another theme of the declared interface is put in force
/// (<c>docs/mechanics/mapdraw.md</c>, section 9): its figures given to every effect that has a parameter of the name, and which
/// view's ways are shown. Set as a material is made and as the look changes, and never otherwise.
/// </summary>
public partial class CMapSurface
{
	/// <summary>The look the materials' figures were last given from.</summary>
	private CMapLook? _lookGiven;

	/// <summary>The figures every material made is given.</summary>
	private IReadOnlyDictionary<string, IReadOnlyList<float>> FiguresGiven => (_lookGiven ??= _gui.MapLook).EffectFigures;

	/// <summary>Figures given to the parameters of their names; one with none keeps the effect file's own value.</summary>
	private void SetFigures(ShaderMaterial material, CGodotShader?[] translations, IReadOnlyDictionary<string, IReadOnlyList<float>> figures)
	{
		foreach ((string name, IReadOnlyList<float> values) in figures)
		{
			if (Names(translations, name, texture: false).Length > 0)
			{
				Set(material, translations, name, Figure(values));
			}
		}
	}

	internal static Variant Figure(IReadOnlyList<float> values) => values.Count switch
	{
		1 => values[0],
		2 => new Vector2(values[0], values[1]),
		3 => new Vector3(values[0], values[1], values[2]),
		_ => new Vector4(values[0], values[1], values[2], values[3]),
	};

	/// <summary>
	/// Another look: the figures it leaves out put back to the effect files' own, its own given, and the ways of its heights
	/// shown. The colours are the view's to make again (<see cref="CMapView"/>).
	/// </summary>
	private void FollowLook()
	{
		CMapLook now = _gui.MapLook;
		if (_lookGiven is not { } before || ReferenceEquals(before, now))
		{
			return;
		}
		_lookGiven = now;
		if (!ReferenceEquals(before.EffectFigures, now.EffectFigures))
		{
			string[] gone = before.EffectFigures.Keys.Where(name => !now.EffectFigures.ContainsKey(name)).ToArray();
			foreach ((ShaderMaterial material, CGodotShader?[] translations) in EffectMaterials())
			{
				foreach (string name in gone)
				{
					Set(material, translations, name, default);
				}
				SetFigures(material, translations, now.EffectFigures);
			}
		}
		if (before.NearAtEveryHeight != now.NearAtEveryHeight)
		{
			ShowTechniques();
			_prepareIn = PrepareGap;                        // the other modes' far views, which this look has and the last had not
		}
		ApplyView();
	}

	/// <summary>Every material of the map's effects made so far, with what it was translated from.</summary>
	private IEnumerable<(ShaderMaterial Material, CGodotShader?[] Translations)> EffectMaterials()
	{
		foreach (CSurfaceTile part in _parts)
		{
			for (int way = 0; way < CSurfaceTile.Ways; way++)
			{
				if (_wayNodes[way] is null || _wayTranslations[way] is not { } translations)
				{
					continue;
				}
				foreach (ShaderMaterial material in part.Materials(way))
				{
					yield return (material, translations);
				}
			}
			if (part.Border is { } border)
			{
				yield return (border, BorderAll);
			}
		}
		foreach ((ShaderMaterial material, CGodotShader?[] translations, _) in _seaWays.Values)
		{
			yield return (material, translations);
		}
		if (_riverBodies is not null || _riverMouths is not null)
		{
			CGodotShader?[] river = { _gui.Effects.Get(RiverFile, RiverTechnique, EShaderTarget.Spatial, device: RiverStates, shared: TimedShared).Translation };
			foreach (ShaderMaterial material in (_riverBodies ?? Array.Empty<ShaderMaterial>()).Concat(_riverMouths ?? Array.Empty<ShaderMaterial>()))
			{
				yield return (material, river);
			}
		}
	}
}
