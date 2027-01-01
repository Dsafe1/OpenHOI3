namespace OpenHOI3.Sim.Convoys;

/// <summary>
/// Why an order about an own convoy is refused, each for the map and the windows to say in a line of its own. See
/// <c>docs/mechanics/ownconvoys.md</c>, section 5.
/// </summary>
public enum EOwnConvoyRefusal
{
	/// <summary>It is not refused.</summary>
	None,

	/// <summary>The game is not played with the choice <see cref="Rules.EChoice.OwnConvoys"/>, or has no such country.</summary>
	NotInThisGame,

	/// <summary>The Arcade game mode has no supply convoys.</summary>
	Arcade,

	/// <summary>A number of ships that is neither "as needed" nor from 0 to 999.</summary>
	Number,

	/// <summary>The start is no harbour: no sea beside it, or no naval base.</summary>
	StartNoHarbour,

	/// <summary>The start is held by somebody else, a friend's and a puppet's too.</summary>
	StartNotOurs,

	/// <summary>A supply convoy has to start in the block of land the capital stands on.</summary>
	StartNotHome,

	/// <summary>A resource convoy has to start out of the block of land the capital stands on.</summary>
	StartAtHome,

	/// <summary>An own resource convoy loads in the start's block of land already.</summary>
	BlockHasOne,

	/// <summary>The end is no harbour: no sea beside it, or no naval base.</summary>
	EndNoHarbour,

	/// <summary>The end is held by somebody else, a friend's and a puppet's too.</summary>
	EndNotOurs,

	/// <summary>The end is the start.</summary>
	EndIsStart,

	/// <summary>A supply convoy may end in the block the capital stands on only far enough from its depot.</summary>
	EndTooNearHome,

	/// <summary>A resource convoy has to end in the block of land the capital stands on.</summary>
	EndNotHome,

	/// <summary>An own supply convoy ends in that harbour already.</summary>
	HarbourHasOne,

	/// <summary>There is no such convoy any more, or it is another country's.</summary>
	NoSuchConvoy,

	/// <summary>A trade or a lend-lease convoy, which what it serves makes and ends.</summary>
	ServesAnother,

	/// <summary>The convoy is not an own one, and only those keep a number.</summary>
	NotOwn,
}
