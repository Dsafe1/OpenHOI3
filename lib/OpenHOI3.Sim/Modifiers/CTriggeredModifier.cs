using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Sim.Modifiers;

/// <summary>
/// One of <c>common/triggered_modifiers.txt</c>'s entries: a modifier a country has while its <c>potential</c> and its
/// <c>trigger</c> both hold, and the frame of the strip it is shown with. See <c>docs/mechanics/modifiers.md</c>,
/// section 5.
/// </summary>
public sealed class CTriggeredModifier
{
	public CTriggeredModifier(string name)
	{
		Name = name;
		Modifier = new CModifier(name);
	}

	/// <summary>Its key, which is also the key of its name and, after <c>desc_</c>, of its description.</summary>
	public string Name { get; }

	/// <summary>Every key of its block that is not one of its own.</summary>
	public CModifier Modifier { get; }

	/// <summary>
	/// An enhanced game's <c>scale_by</c>: the variable of the country's that <see cref="Curves"/> go with; empty for none.
	/// See <c>docs/mechanics/modifiers.md</c>, section 5.1.
	/// </summary>
	public string ScaleBy { get; set; } = "";

	/// <summary>The kinds whose value goes with <see cref="ScaleBy"/>, in file order.</summary>
	public List<CModifierCurve> Curves { get; } = new();

	/// <summary>What the kinds that scale go by for a country: its variable now, nought where it was never set.</summary>
	public CFixedPoint ScaleOf(CCountry country)
	{
		return Curves.Count == 0 ? CFixedPoint.Zero : country.Variables.GetValueOrDefault(ScaleBy);
	}

	/// <summary>
	/// What it gives a country now: <see cref="Modifier"/> itself where nothing of it scales; else that and each scaled kind
	/// at the variable's value, one that comes to nought left out.
	/// </summary>
	public CModifier For(CCountry country)
	{
		if (Curves.Count == 0)
		{
			return Modifier;
		}
		CFixedPoint scale = ScaleOf(country);
		var made = new CModifier(Name);
		made.Add(Modifier);
		foreach (CModifierCurve curve in Curves)
		{
			CFixedPoint value = curve.ValueAt(scale);
			if (value.Raw != 0)
			{
				made.Set(curve.Kind, value);
			}
		}
		return made;
	}

	/// <summary>The frame of the Strategic Effects window's strip, nought where its block gives none.</summary>
	public int Icon { get; set; }

	/// <summary>Whether it may be had at all: what the Strategic Effects window lists by.</summary>
	public CTrigger Potential { get; } = CTrigger.All();

	/// <summary>Whether it is had, where <see cref="Potential"/> holds.</summary>
	public CTrigger Trigger { get; } = CTrigger.All();
}
