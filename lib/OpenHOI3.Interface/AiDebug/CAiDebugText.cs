using System.Globalization;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.AiDebug;

/// <summary>
/// The AI debugger's words and figures (<c>docs/aidebug.md</c>, section 3). A developer's tool, in English and not the
/// localisation's: no player sees it.
/// </summary>
public static class CAiDebugText
{
	/// <summary>A land plan's stance by its number (<see cref="CUnitPlan"/>).</summary>
	public static string Stance(int stance) => stance switch
	{
		CUnitPlan.Withdraw => "Withdraw",
		CUnitPlan.Prepare => "Prepare",
		CUnitPlan.Defensive => "Defensive",
		CUnitPlan.Attacking => "Attacking",
		CUnitPlan.Blitzing => "Blitzing",
		_ => "Stance " + stance.ToString(CultureInfo.InvariantCulture),
	};

	/// <summary>An air or naval stance by its number.</summary>
	public static string AirOrNavalStance(int stance) => stance == CUnitPlan.Offensive ? "Offensive" : "Defensive";

	/// <summary>A figure in thousandths with three places, a nought's places left off: 1.25, 3, 0.5.</summary>
	public static string Thousandths(long value)
	{
		return (value / 1000m).ToString("0.###", CultureInfo.InvariantCulture);
	}

	/// <summary>Our power over theirs, to two places, or "-" where theirs is nought.</summary>
	public static string Ratio(long ours, long theirs)
	{
		return theirs <= 0 ? "-" : ((decimal)ours / theirs).ToString("0.00", CultureInfo.InvariantCulture);
	}

	/// <summary>
	/// A position's label on the map: its score, then the line's want, have and cap - <c>120  W3 H2 C4</c>. A position the
	/// small-front rule stops wants -1000, written so.
	/// </summary>
	public static string PositionLabel(CAiDebugPosition position)
	{
		return Thousandths(position.Score) + "  W" + position.Want.ToString(CultureInfo.InvariantCulture)
			+ " H" + position.Have.ToString(CultureInfo.InvariantCulture)
			+ " C" + position.Cap.ToString(CultureInfo.InvariantCulture);
	}

	/// <summary>Whether a position on the map is short of divisions, has too many, or as many as it wants.</summary>
	public static int PositionBalance(CAiDebugPosition position)
	{
		if (position.Want < 0)
		{
			return 0;
		}
		return position.Have.CompareTo(position.Want);
	}

	/// <summary>The short tag a unit's counter gets on the map: L, HB, G, HQ, ?; nothing for a unit under no agent.</summary>
	public static string RoleTag(EAiDebugRole role) => role switch
	{
		EAiDebugRole.Command => "HQ",
		EAiDebugRole.Committed => "L",
		EAiDebugRole.Waiting => "W",
		EAiDebugRole.HeldBack => "HB",
		EAiDebugRole.Garrison => "G",
		EAiDebugRole.Other => "?",
		_ => "",
	};

	/// <summary>Each tag of <see cref="RoleTag"/> with what it means, one a line, for the Map tab's legend.</summary>
	public static string RoleLegend()
	{
		return "L   holds a place of the line, is on its way to one, or attacks\n"
			+ "W   waits behind the line, which has no place for it\n"
			+ "HB  held back\n"
			+ "G   garrison\n"
			+ "?   under an agent but neither committed nor held back: reserved for a sealift, or not sorted yet";
	}

	/// <summary>What Freeze does, for its tooltip.</summary>
	public const string FreezeTip = "Stops taking a new copy of the country's AI once a second, so the window and the map keep "
		+ "showing the hour they show now while the game runs on. Untick it to follow the game again.";

	/// <summary>A role in words, for the unit tab.</summary>
	public static string Role(EAiDebugRole role) => role switch
	{
		EAiDebugRole.Command => "headquarters",
		EAiDebugRole.Committed => "on the line",
		EAiDebugRole.Waiting => "waits behind the line, which has no place for it",
		EAiDebugRole.HeldBack => "held back",
		EAiDebugRole.Garrison => "garrison",
		EAiDebugRole.Other => "under an agent, neither committed nor held back",
		_ => "under no agent",
	};

	/// <summary>A theatre's name in the list: its headquarters' name, or the theatre's number where it has none yet.</summary>
	public static string TheatreName(CAiDebugTheatre theatre)
	{
		if (theatre.HeadquartersName.Length > 0)
		{
			return theatre.HeadquartersName;
		}
		return theatre.Theatre == 0 ? "(agent below a theatre)" : "Theatre " + theatre.Theatre.ToString(CultureInfo.InvariantCulture) + " (unbound)";
	}

	/// <summary>A province by its number, or "-" for none.</summary>
	public static string Province(int province)
	{
		return province > 0 ? province.ToString(CultureInfo.InvariantCulture) : "-";
	}
}
