namespace OpenHOI3.Sim.Convoys;

/// <summary>Why a convoy does not sail, or sails empty, as <see cref="CConvoyStop"/> finds it by the rules the day goes by.</summary>
public enum EConvoyStop
{
	/// <summary>It sails and carries something, however little.</summary>
	None,

	/// <summary>The trade it served was called off: it is taken away with the day.</summary>
	TradeOver,

	/// <summary>Nobody holds one of its harbours.</summary>
	PortNobodys,

	/// <summary>A harbour is another country's, where it would have to be its owner's or a puppet's.</summary>
	PortLost,

	/// <summary>A harbour is held by a country its owner is at war with.</summary>
	PortEnemys,

	/// <summary>An own one's harbours are no longer one on the capital's land and one off it.</summary>
	Ends,

	/// <summary>Both harbours are on one block of land, between which nothing is brought home by ship.</summary>
	SameLand,

	/// <summary>It has no way, and there is one: it is taken with the day it next looks.</summary>
	WayOpenAgain,

	/// <summary>Every way, from every harbour it may use, goes through a sea its owner marked never to be entered.</summary>
	Never,

	/// <summary>Every way goes through a canal or strait an enemy of its owner closes.</summary>
	ClosedWater,

	/// <summary>No water joins its harbours.</summary>
	NoWay,

	/// <summary>An own one was told to keep no transports.</summary>
	KeepsNone,

	/// <summary>The land it loads in yields nothing, and it is given no ships for that.</summary>
	NothingToLoad,

	/// <summary>It has no transports, and nobody but the player gives it any.</summary>
	ShipsByHand,

	/// <summary>It has no transports, and there are none free.</summary>
	NoShipsFree,

	/// <summary>It has no transports yet; the day's sharing gives it some.</summary>
	ShipsToCome,

	// From here on it has ships and a way, and carries nothing.

	/// <summary>Nothing of what it carries lies where it loads, and nothing is brought there.</summary>
	NothingThere,

	/// <summary>What the land it loads in yields is brought to another of its harbours, where another convoy loads.</summary>
	LoadedElsewhere,

	/// <summary>The land it supplies has no room for more.</summary>
	EnoughThere,

	/// <summary>It was made today, after the day's sailing.</summary>
	JustMade,

	/// <summary>It carried nothing today, and why cannot be told for certain.</summary>
	CarriedNothing,
}
