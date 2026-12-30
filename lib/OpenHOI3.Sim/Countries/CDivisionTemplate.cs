using System.Collections.Generic;

namespace OpenHOI3.Sim.Countries;

/// <summary>
/// A division a country keeps ready to order: a name and the brigades it is made of.
/// A country's file gives it some under <c>default_templates</c>, the rest of its twelve are
/// empty ones for the player to fill, and the division designer shows a button for each. See
/// <c>docs/mechanics/builders.md</c>, section 5.
/// </summary>
public sealed class CDivisionTemplate
{
	/// <summary>How many templates every country has: its file's, and empty ones after them.</summary>
	public const int Slots = 12;

	public CDivisionTemplate(string name)
	{
		Name = name;
	}

	/// <summary>The name of the empty template the original puts at a place of the list, counted from nought: <c>PW_TEMPLATE_10</c>.</summary>
	public static string EmptyName(int place) => "PW_TEMPLATE_" + place.ToString(System.Globalization.CultureInfo.InvariantCulture);

	/// <summary>
	/// A country's templates made up to twelve, as the original makes them as it reads the country: an empty one
	/// for each place its file left, named by that place. A list of twelve or more is left as it is.
	/// </summary>
	public static void Pad(List<CDivisionTemplate> templates)
	{
		for (int place = templates.Count; place < Slots; place++)
		{
			templates.Add(new CDivisionTemplate(EmptyName(place)));
		}
	}

	/// <summary>The key its file gives it, which is also the key of its text: <c>GER_panzer_1936</c>.</summary>
	public string Name { get; }

	/// <summary>The unit types of its brigades, by key, in order.</summary>
	public List<string> Brigades { get; } = new();

	/// <summary>
	/// An enhanced game's: how the player has the divisions of this design named, or nothing for the country's own names
	/// (<c>docs/mechanics/builders.md</c>, section 14).
	/// </summary>
	public string NameScheme { get; set; } = "";

	public override string ToString()
	{
		return Name;
	}
}
