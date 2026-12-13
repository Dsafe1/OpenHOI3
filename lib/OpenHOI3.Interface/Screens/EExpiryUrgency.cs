namespace OpenHOI3.Interface.Screens;

/// <summary>How soon an event modifier runs out, which colours its date (<c>docs/mechanics/strategiceffects.md</c>, section 7).</summary>
public enum EExpiryUrgency
{
	/// <summary>More than a month away, or never.</summary>
	None,

	/// <summary>Within a month: orange.</summary>
	Month,

	/// <summary>Within a week: red.</summary>
	Week,
}
