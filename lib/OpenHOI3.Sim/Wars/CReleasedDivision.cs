using System.Collections.Generic;

namespace OpenHOI3.Sim.Wars;

/// <summary>A division of a <see cref="CReleasedArmyEntry"/>: a template of the country's, or brigades named one by one.</summary>
public sealed class CReleasedDivision
{
	/// <summary>The template's name in the country's <c>default_templates</c>; empty where the brigades are named.</summary>
	public string Template { get; set; } = "";

	/// <summary>The unit types of its brigades, by key, where no template is named.</summary>
	public List<string> Brigades { get; } = new();

	/// <summary>How many of it are raised beside the entry's others.</summary>
	public int Weight { get; set; } = 1;
}
