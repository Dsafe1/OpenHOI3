using System;
using System.Collections.Generic;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Economy;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// What a convoy between two harbours would be, or why there can be none: what the map shows with the pointer on the
/// second. See <c>docs/mechanics/ownconvoys.md</c>, section 7.
/// </summary>
public sealed record CConvoyLook
{
	public required int From { get; init; }

	public required int To { get; init; }

	/// <summary>Supplies and fuel out to the harbour, or its land's resources home.</summary>
	public required bool Supplies { get; init; }

	/// <summary>Why the two may not be joined.</summary>
	public EOwnConvoyRefusal Refusal { get; init; }

	/// <summary>The provinces of its way, the harbours the first and the last; empty where none was found or none was looked for.</summary>
	public IReadOnlyList<int> Path { get; init; } = Array.Empty<int>();

	/// <summary>The transports it would have.</summary>
	public int Needed { get; init; }

	/// <summary>The escorts it would have with those; none at peace.</summary>
	public int Escorts { get; init; }

	/// <summary>What the harbour can land of each good in a day.</summary>
	public CFixedPoint Lands { get; init; }

	/// <summary>How many seas of its way its owner avoids.</summary>
	public int Avoided { get; init; }

	/// <summary>How many are known to be dangerous, and how much the worst of them.</summary>
	public int Dangerous { get; init; }

	public EConvoyDanger Danger { get; init; }

	/// <summary>The automatic convoy whose place it takes, which goes and hands its ships over; null where there is none.</summary>
	public CConvoy? Replaces { get; init; }

	/// <summary>Whether the two harbours may be joined and no way leads from the one to the other.</summary>
	public bool HasNoWay => Refusal == EOwnConvoyRefusal.None && Path.Count < 2;

	/// <summary>Whether a click makes it.</summary>
	public bool MayMake => Refusal == EOwnConvoyRefusal.None && !HasNoWay;
}
