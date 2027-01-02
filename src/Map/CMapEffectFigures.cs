using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Godot;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.Shaders;
using OpenHOI3.Gui;

namespace OpenHOI3.Map;

/// <summary>
/// The map look's <c>effect_figures</c> (<c>docs/mechanics/mapdraw.md</c>, section 9) given to what stands on the map and is
/// drawn through an effect file of the install's: the small pictures through <c>billboard.fx</c>, the counters' plates
/// through <c>counter.fx</c>. The surface gives its own (<see cref="CMapSurface"/>). A material whose effect has no parameter
/// a mod named is never kept here, so a look without such figures costs nothing; one kept is followed weakly and given the
/// figures again as the look changes.
/// </summary>
public sealed class CMapEffectFigures
{
	private static readonly ConditionalWeakTable<CGuiContext, CMapEffectFigures> Of = new();

	private readonly CGuiContext _gui;
	private readonly List<(WeakReference<ShaderMaterial> Material, CShaderUniform[] Own)> _followed = new();

	private CMapEffectFigures(CGuiContext gui)
	{
		_gui = gui;
		gui.MapLookChanged += GiveAll;
	}

	/// <summary>The figures of the look in force given to a material of the map's now, and of each look to come.</summary>
	public static void Follow(CGuiContext gui, ShaderMaterial material, CGodotShader translation)
	{
		CShaderUniform[] own = translation.Uniforms
			.Where(u => !u.Shared && u.FxName.StartsWith(CMapLookReader.FigurePrefix, StringComparison.Ordinal))
			.ToArray();
		if (own.Length == 0)
		{
			return;
		}
		CMapEffectFigures figures = Of.GetValue(gui, g => new CMapEffectFigures(g));
		figures._followed.Add((new WeakReference<ShaderMaterial>(material), own));
		Give(material, own, gui.MapLook.EffectFigures);
	}

	private void GiveAll()
	{
		_followed.RemoveAll(entry => !entry.Material.TryGetTarget(out ShaderMaterial? material) || !GodotObject.IsInstanceValid(material));
		foreach ((WeakReference<ShaderMaterial> reference, CShaderUniform[] own) in _followed)
		{
			if (reference.TryGetTarget(out ShaderMaterial? material))
			{
				Give(material, own, _gui.MapLook.EffectFigures);
			}
		}
	}

	/// <summary>Each parameter given its figure, or - with none in this look - left to the effect file's own value.</summary>
	private static void Give(ShaderMaterial material, CShaderUniform[] own, IReadOnlyDictionary<string, IReadOnlyList<float>> figures)
	{
		foreach (CShaderUniform uniform in own)
		{
			material.SetShaderParameter(uniform.Name, figures.TryGetValue(uniform.FxName, out IReadOnlyList<float>? values)
				? CMapSurface.Figure(values)
				: default);
		}
	}
}
