namespace OpenHOI3.Interface.Screens;

/// <summary>The danger a country knows of a sea in a word. See <c>docs/mechanics/ownconvoys.md</c>, section 7.</summary>
public enum EConvoyDanger
{
	/// <summary>None worth the name: under half of what the AI goes round.</summary>
	None,

	/// <summary>Some: from half of that.</summary>
	Some,

	/// <summary>High: what the AI goes round, or more.</summary>
	High,
}
