namespace OpenHOI3.Interface.Map;

/// <summary>
/// What a custom map source shades by, which is also which map mode's button lists it: a building's level on the
/// infrastructure button, a resource's amount on the resources button, a supply figure on the supply button, a figure of the weather on the weather button, the factions on the political button. See
/// <c>docs/mechanics/custommapmodes.md</c>.
/// </summary>
public enum ECustomMapKind
{
	Buildings,
	Resources,
	Supply,

	/// <summary>A figure of the weather, on the weather button.</summary>
	Weather,

	/// <summary>Whose land it is told another way, on the political button: by faction.</summary>
	Political,
}
