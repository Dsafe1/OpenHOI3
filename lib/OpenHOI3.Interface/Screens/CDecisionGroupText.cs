using System;
using System.Text;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Tooltips;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// What a group header of an enhanced game's decision list says (<see cref="CDecisionGroup"/>). The header is a window
/// of the mod's own, <see cref="WindowName"/>, declared in its <c>interface/openhoi</c> folder - which the original
/// never opens - and put above each group by the screen: a button that folds the group, a text with its name and
/// counts, and an alert field that quietens or wakes every decision in it at once. A mod that declares none has a list
/// that is not folded. A category is named by the mod's localisation, <see cref="CategoryKeyPrefix"/> and its id.
/// </summary>
public static class CDecisionGroupText
{
	/// <summary>The window put above each group.</summary>
	public const string WindowName = "openhoi_decision_group";

	/// <summary>Its button that folds and unfolds the group.</summary>
	public const string ToggleButtonName = "toggle";

	/// <summary>Optional highlighted fold button shown in place of <see cref="ToggleButtonName"/> when <see cref="CDecisionGroup.HasActiveAvailable"/> is true.</summary>
	public const string ToggleAvailableButtonName = "toggle_available";

	/// <summary>Its text: <see cref="HeaderLabel"/>.</summary>
	public const string NameTextName = "name";

	/// <summary>Optional highlighted text shown in place of <see cref="NameTextName"/> when <see cref="CDecisionGroup.HasActiveAvailable"/> is true.</summary>
	public const string NameAvailableTextName = "name_available";

	/// <summary>Optional separate text box for <see cref="CountLabel"/>, so long titles truncate without hiding counts.</summary>
	public const string CountTextName = "count";

	/// <summary>Optional highlighted count text shown in place of <see cref="CountTextName"/> when <see cref="CDecisionGroup.HasActiveAvailable"/> is true.</summary>
	public const string CountAvailableTextName = "count_available";

	/// <summary>Optional indicator element shown only when <see cref="CDecisionGroup.HasActiveAvailable"/> is true.</summary>
	public const string AvailableIconName = "available_icon";

	/// <summary>Its field that shows <see cref="AlertMark"/> and quietens or wakes the whole group.</summary>
	public const string AlertButtonName = "alert";

	/// <summary>The id of the group of quietened decisions at the bottom.</summary>
	public const string QuietCategoryId = "__quiet__";

	public const string CategoryKeyPrefix = "OPENHOI_DECISION_CAT_";
	public const string QuietCategoryKey = "OPENHOI_DECISION_GROUP_QUIET";
	public const string GroupAlertOnKey = "OPENHOI_DECISION_GROUP_ALERT_ON";
	public const string GroupAlertOffKey = "OPENHOI_DECISION_GROUP_ALERT_OFF";
	public const string GroupAlertMixedKey = "OPENHOI_DECISION_GROUP_ALERT_MIXED";
	public const string GroupAlertHintKey = "OPENHOI_DECISION_GROUP_ALERT_HINT";
	public const string GroupToggleHintKey = "OPENHOI_DECISION_GROUP_TOGGLE_HINT";

	/// <summary>The place in the alert's texts the group's number of decisions fills.</summary>
	public const string CountPlace = "COUNT";

	/// <summary>
	/// A category's name: its key in the localisation - the id in capitals, then as written - or, where neither is
	/// localised, the id with its underscores and dashes as spaces, which is the mod's own word. The group of quietened
	/// decisions has no word of the mod's but its key's text, <see cref="QuietCategoryKey"/>, and where that is missing
	/// it shows the key as any missing text does: the engine words nothing.
	/// </summary>
	public static string CategoryTitle(Func<string, string> localise, string categoryId, bool? isQuietGroup = null)
	{
		if (isQuietGroup ?? categoryId == QuietCategoryId)
		{
			return Localised(localise, QuietCategoryKey) ?? QuietCategoryKey;
		}
		string upper = CategoryKeyPrefix + categoryId.ToUpperInvariant();
		string asWritten = CategoryKeyPrefix + categoryId;
		return Localised(localise, upper)
			?? (asWritten != upper ? Localised(localise, asWritten) : null)
			?? Prettify(categoryId);
	}

	/// <summary>The header's fold prefix and category title alone: <c>[-] Economy</c>, <c>[+] Ignored</c>.</summary>
	public static string TitleLabel(Func<string, string> localise, CDecisionGroup group, bool collapsed)
	{
		string prefix = collapsed ? "+" : "-";
		return $"[{prefix}] {CategoryTitle(localise, group.Id, group.IsQuietGroup)}";
	}

	/// <summary>The group's counts alone: <c>(2/5)</c> for a category, <c>(3)</c> for the quietened group.</summary>
	public static string CountLabel(CDecisionGroup group) => Counts(group);

	/// <summary>
	/// The header's text: whether it is folded, the category's name, and how many of its decisions may be taken of how
	/// many it has - only how many, for the quietened group: <c>[-] Economy (2/5)</c>, <c>[+] Ignored (3)</c>.
	/// </summary>
	public static string HeaderLabel(Func<string, string> localise, CDecisionGroup group, bool collapsed)
	{
		return $"{TitleLabel(localise, group, collapsed)} {CountLabel(group)}";
	}

	/// <summary>What the group's alert field shows: the mark where all count, a dash where some do, nothing where none.</summary>
	public static string AlertMark(EDecisionGroupAlert alertState)
	{
		return alertState switch
		{
			EDecisionGroupAlert.AllActive => "X",
			EDecisionGroupAlert.Mixed => "-",
			_ => "",
		};
	}

	/// <summary>The group's alert tooltip: where it stands, with the group's number filled in, and under the dashes what a click does.</summary>
	public static CTooltip AlertTooltip(Func<string, string> localise, EDecisionGroupAlert alertState, int totalCount)
	{
		string key = alertState switch
		{
			EDecisionGroupAlert.AllActive => GroupAlertOnKey,
			EDecisionGroupAlert.Mixed => GroupAlertMixedKey,
			_ => GroupAlertOffKey,
		};
		string? text = Localised(localise, key);
		if (text is null)
		{
			return CTooltip.Empty;
		}
		return new CTooltip
		{
			Text = CTextTemplate.Fill(text, (CountPlace, totalCount.ToString(System.Globalization.CultureInfo.InvariantCulture))),
			Delayed = Localised(localise, GroupAlertHintKey) ?? "",
		};
	}

	/// <summary>The fold button's tooltip: the category's name and counts, and under the dashes what a click does.</summary>
	public static CTooltip ToggleTooltip(Func<string, string> localise, CDecisionGroup group, bool collapsed)
	{
		return new CTooltip
		{
			Text = $"{CategoryTitle(localise, group.Id, group.IsQuietGroup)} {Counts(group)}",
			Delayed = Localised(localise, GroupToggleHintKey) ?? "",
		};
	}

	/// <summary>An id made readable: underscores and dashes as single spaces, trimmed.</summary>
	public static string Prettify(string categoryId)
	{
		var text = new StringBuilder(categoryId.Length);
		bool space = false;
		foreach (char c in categoryId)
		{
			if (c is '_' or '-' || char.IsWhiteSpace(c))
			{
				space = text.Length > 0;
				continue;
			}
			if (space)
			{
				text.Append(' ');
				space = false;
			}
			text.Append(c);
		}
		return text.ToString();
	}

	private static string Counts(CDecisionGroup group)
	{
		return group.IsQuietGroup ? $"({group.TotalCount})" : $"({group.AvailableCount}/{group.TotalCount})";
	}

	/// <summary>A key's text, or null where the localisation gives the key back or nothing.</summary>
	private static string? Localised(Func<string, string> localise, string key)
	{
		string text = localise(key);
		return string.IsNullOrWhiteSpace(text) || text == key ? null : text;
	}
}
