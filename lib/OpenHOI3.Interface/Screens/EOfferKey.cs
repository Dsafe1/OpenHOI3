namespace OpenHOI3.Interface.Screens;

/// <summary>What Enter or Escape is to the offers that stand open as popups (<see cref="COfferKeys"/>).</summary>
public enum EOfferKey
{
	/// <summary>Not theirs: it goes on to whatever else has a use for it.</summary>
	GoesOn,

	/// <summary>Taken, and nothing done: what is on top has only just come there.</summary>
	Held,

	/// <summary>It answers the offer on top.</summary>
	Answers,
}
