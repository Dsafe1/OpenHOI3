using System.Collections.Generic;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// One folding group of an enhanced game's decision list: a category's decisions as the list offers them, in its
/// order, or the decisions the player has quietened, gathered at the bottom. Made by <see cref="CDecisionGrouping"/>,
/// worded by <see cref="CDecisionGroupText"/>.
/// </summary>
public sealed class CDecisionGroup
{
	public CDecisionGroup(string id, bool isQuietGroup, bool defaultCollapsed,
		IReadOnlyList<(CDecision Decision, bool MayTake)> items, EDecisionGroupAlert alertState, int availableCount,
		int activeAvailableCount = 0)
	{
		Id = id;
		IsQuietGroup = isQuietGroup;
		DefaultCollapsed = defaultCollapsed;
		Items = items;
		AlertState = alertState;
		AvailableCount = availableCount;
		ActiveAvailableCount = activeAvailableCount;
	}

	/// <summary>The category's id; <see cref="CDecisionGroupText.QuietCategoryId"/> for the quietened ones.</summary>
	public string Id { get; }

	/// <summary>Whether it is the group of quietened decisions at the bottom.</summary>
	public bool IsQuietGroup { get; }

	/// <summary>Whether it starts folded.</summary>
	public bool DefaultCollapsed { get; }

	/// <summary>Its decisions, each with whether it may be taken now, in the list's order.</summary>
	public IReadOnlyList<(CDecision Decision, bool MayTake)> Items { get; }

	/// <summary>Whether its decisions count for the alert: all, some or none.</summary>
	public EDecisionGroupAlert AlertState { get; }

	/// <summary>How many of its decisions may be taken now.</summary>
	public int AvailableCount { get; }

	/// <summary>How many of its decisions may be taken now and are not quietened.</summary>
	public int ActiveAvailableCount { get; }

	/// <summary>Whether the group holds at least one takeable, non-quietened decision to highlight.</summary>
	public bool HasActiveAvailable => ActiveAvailableCount > 0;

	public int TotalCount => Items.Count;

	/// <summary>
	/// What a click on the group's alert does: makes every decision in it count again where none does now, and
	/// quietens them all otherwise.
	/// </summary>
	public bool NextCountsOnClick => AlertState == EDecisionGroupAlert.AllQuiet;
}
