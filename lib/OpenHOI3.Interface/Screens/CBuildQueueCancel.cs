using System;
using System.Collections.Generic;
using System.Globalization;
using OpenHOI3.Interface.Text;
using OpenHOI3.Sim.Construction;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// What a build queue line's <c>cancel</c> asks before it cancels, as the original's
/// (<c>docs/mechanics/productionscreen.md</c>, section 6; <c>reversing/findings/FINDINGS-buildingqueue.md</c>, section
/// A.5.1). A plain press asks "Cancel Construction?" of the one line. **With Ctrl** it takes every line of the queue of
/// the same kind with no more progress than the one pressed - for a building line the same building, for a convoy line
/// the same of transports or escorts, for a unit line the same brigade types in the same order - and where that is two
/// or more asks once for them all, with no title; where it is the line alone it asks as a plain press does [exe].
/// </summary>
public static class CBuildQueueCancel
{
	/// <summary>
	/// The lines a Ctrl press on <paramref name="pressed"/>'s cancel takes, in the queue's order: the pressed line among
	/// them, its progress being its own.
	/// </summary>
	public static List<CConstruction> Matching(IEnumerable<CConstruction> queue, CConstruction pressed)
	{
		var matching = new List<CConstruction>();
		foreach (CConstruction line in queue)
		{
			if (line.Progress.Raw <= pressed.Progress.Raw && SameKind(line, pressed))
			{
				matching.Add(line);
			}
		}
		return matching;
	}

	/// <summary>
	/// Whether two lines are of one kind as the Ctrl press asks it: both buildings of one building, both convoys of
	/// transports or both of escorts, or both units of the same brigade types in the same order.
	/// </summary>
	public static bool SameKind(CConstruction a, CConstruction b)
	{
		if (a.IsBuilding || b.IsBuilding)
		{
			return a.Building is { } first && b.Building is { } second
				&& string.Equals(first.Key, second.Key, StringComparison.Ordinal);
		}
		if (a.IsConvoy || b.IsConvoy)
		{
			return a.IsConvoy && b.IsConvoy && a.IsEscorts == b.IsEscorts;
		}
		if (a.Brigades.Count != b.Brigades.Count)
		{
			return false;
		}
		for (int index = 0; index < a.Brigades.Count; index++)
		{
			if (!string.Equals(a.Brigades[index].Type.Key, b.Brigades[index].Type.Key, StringComparison.Ordinal))
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>The one line's dialog's title: <c>CONFIRM_CANCEL_CONSTRUCTION_TITLE</c>, "Cancel Construction?".</summary>
	public static string ConfirmTitle(Func<string, string> localise) => localise("CONFIRM_CANCEL_CONSTRUCTION_TITLE");

	/// <summary>
	/// The one line's dialog's question: <c>CONFIRM_CANCEL_CONSTRUCTION_DESC</c>, "Are you sure you wish to cancel this
	/// construction?".
	/// </summary>
	public static string ConfirmDescription(Func<string, string> localise) => localise("CONFIRM_CANCEL_CONSTRUCTION_DESC");

	/// <summary>
	/// The several lines' question: <c>CANCEL_MULTI_CONSTRUCTIONS_PROMPT</c> with <c>$NUM$</c> how many, "Are you sure
	/// that you want to cancel §Y4§! constructions?".
	/// </summary>
	public static string MultiPrompt(Func<string, string> localise, int count)
	{
		return CTextTemplate.Fill(localise("CANCEL_MULTI_CONSTRUCTIONS_PROMPT"),
			("NUM", count.ToString(CultureInfo.InvariantCulture)));
	}
}
