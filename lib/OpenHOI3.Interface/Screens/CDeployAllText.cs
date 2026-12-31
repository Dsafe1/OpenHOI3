using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Interface.Text;
using OpenHOI3.Sim.Construction;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// The deploy menu's three keys that place all the land, air or sea units waiting in one province, ours, where a mod
/// declares them: which units are of a kind, and what the keys and the line of those that stayed say, all of it in the
/// mod's words. See <c>docs/mechanics/mapunits.md</c>, section 6.
/// </summary>
public static class CDeployAllText
{
	private const string Prefix = "OPENHOI_DEP_";

	/// <summary>The waiting units of one kind, in the order they wait. A unit's kind is its first brigade's type's.</summary>
	public static List<CUnit> Of(IEnumerable<CUnit> waiting, EUnitBranch kind)
	{
		return waiting.Where(unit => CDeployment.Service(unit) == kind).ToList();
	}

	/// <summary>What is being placed, by its number.</summary>
	public static string Placing(Func<string, string> localise, EUnitBranch kind, int count)
	{
		return Fill(localise(Prefix + "ALL_" + Name(kind)), count);
	}

	/// <summary>A key's tooltip: what a press does, or why it does nothing - none of its kind waits, or no province takes one.</summary>
	public static string Tip(Func<string, string> localise, EUnitBranch kind, int count, bool anywhere)
	{
		string says = count == 0 ? "NONE_" : anywhere ? "ALL_TIP_" : "NOWHERE_";
		return Fill(localise(Prefix + says + Name(kind)), count);
	}

	/// <summary>How many units stayed waiting and why, a line for each reason; nothing where none did.</summary>
	public static string Stayed(Func<string, string> localise, IEnumerable<EDeployRefusal> refusals)
	{
		return string.Join("\n", refusals.Where(refusal => refusal != EDeployRefusal.None)
			.GroupBy(refusal => refusal).OrderBy(reason => reason.Key)
			.Select(reason => Fill(localise(Prefix + "STAYED_" + Name(reason.Key)), reason.Count())));
	}

	private static string Fill(string text, int count)
	{
		return CTextTemplate.Fill(text, ("COUNT", count.ToString(CultureInfo.InvariantCulture)));
	}

	private static string Name(EUnitBranch kind) => kind switch
	{
		EUnitBranch.Naval => "SEA",
		EUnitBranch.Air => "AIR",
		_ => "LAND",
	};

	private static string Name(EDeployRefusal refusal) => refusal switch
	{
		EDeployRefusal.NoNavalBase => "NO_PORT",
		EDeployRefusal.NoAirBase => "NO_AIRFIELD",
		_ => "NOT_HOME",
	};
}
