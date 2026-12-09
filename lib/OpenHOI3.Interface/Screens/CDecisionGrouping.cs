using System;
using System.Collections.Generic;
using OpenHOI3.Content.Gui;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// Folds an enhanced game's decision list into groups (<see cref="CDecisionGroup"/>): each decision under the category
/// <see cref="CDecisionCategoryConfig.Resolve"/> gives it, the declared categories in their order and the rest after
/// them by name, and - where the mod keeps them there - the decisions the player has quietened in one folded group at
/// the bottom. Within a group the list's own order is kept.
/// </summary>
public static class CDecisionGrouping
{
	public static List<CDecisionGroup> Build(CDecisionCategoryConfig config,
		IReadOnlyList<(CDecision Decision, bool MayTake)> offered, IReadOnlySet<string> quietSet)
	{
		var byId = new Dictionary<string, List<(CDecision Decision, bool MayTake)>>(StringComparer.OrdinalIgnoreCase);
		var quiet = new List<(CDecision Decision, bool MayTake)>();
		foreach ((CDecision Decision, bool MayTake) item in offered)
		{
			if (config.GroupQuietAtBottom && quietSet.Contains(item.Decision.Name))
			{
				quiet.Add(item);
				continue;
			}
			string id = config.Resolve(item.Decision);
			id = config.Find(id)?.Id ?? id;
			if (!byId.TryGetValue(id, out List<(CDecision Decision, bool MayTake)>? items))
			{
				items = new List<(CDecision Decision, bool MayTake)>();
				byId[id] = items;
			}
			items.Add(item);
		}

		var groups = new List<CDecisionGroup>();
		var declared = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (CDecisionCategoryDefinition category in config.Categories)
		{
			if (declared.Add(category.Id) && byId.TryGetValue(category.Id, out List<(CDecision Decision, bool MayTake)>? items))
			{
				groups.Add(Group(category.Id, isQuiet: false, category.DefaultCollapsed, items, quietSet));
			}
		}

		var rest = new List<string>();
		foreach (string id in byId.Keys)
		{
			if (!declared.Contains(id))
			{
				rest.Add(id);
			}
		}
		rest.Sort(StringComparer.OrdinalIgnoreCase);
		foreach (string id in rest)
		{
			groups.Add(Group(id, isQuiet: false, config.IsDefaultCollapsed(id), byId[id], quietSet));
		}

		if (quiet.Count > 0)
		{
			groups.Add(new CDecisionGroup(CDecisionGroupText.QuietCategoryId, isQuietGroup: true, defaultCollapsed: true,
				quiet, EDecisionGroupAlert.AllQuiet, Available(quiet), activeAvailableCount: 0));
		}
		return groups;
	}

	/// <summary>Whether no decision offered has been quietened or woken between the two sets.</summary>
	public static bool SameQuietState(IReadOnlyList<(CDecision Decision, bool MayTake)> offered,
		IReadOnlySet<string> previousQuiet, IReadOnlySet<string> currentQuiet)
	{
		foreach ((CDecision Decision, bool MayTake) item in offered)
		{
			if (previousQuiet.Contains(item.Decision.Name) != currentQuiet.Contains(item.Decision.Name))
			{
				return false;
			}
		}
		return true;
	}

	private static CDecisionGroup Group(string id, bool isQuiet, bool defaultCollapsed,
		List<(CDecision Decision, bool MayTake)> items, IReadOnlySet<string> quietSet)
	{
		int quiet = 0;
		int available = 0;
		int activeAvailable = 0;
		foreach ((CDecision Decision, bool MayTake) item in items)
		{
			bool isMuted = quietSet.Contains(item.Decision.Name);
			if (isMuted)
			{
				quiet++;
			}
			if (item.MayTake)
			{
				available++;
				if (!isMuted)
				{
					activeAvailable++;
				}
			}
		}
		EDecisionGroupAlert alert = quiet == 0 ? EDecisionGroupAlert.AllActive
			: quiet == items.Count ? EDecisionGroupAlert.AllQuiet
			: EDecisionGroupAlert.Mixed;
		return new CDecisionGroup(id, isQuiet, defaultCollapsed, items, alert, available, activeAvailable);
	}

	private static int Available(List<(CDecision Decision, bool MayTake)> items)
	{
		int available = 0;
		foreach ((CDecision Decision, bool MayTake) item in items)
		{
			if (item.MayTake)
			{
				available++;
			}
		}
		return available;
	}
}
