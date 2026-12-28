using System.Collections.Generic;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// Where in the outliner's list a row of a fleet, an air unit or a group of them lands when it is let go over another
/// row. By headquarters a unit lands among those of its own alone, since nothing here changes who commands it. See
/// <c>docs/mechanics/outliner.md</c>, section 10.
/// </summary>
public static class COutlinerDrop
{
	/// <summary>How much of a group's row, at its top and at its foot, is beside the group and not in it.</summary>
	private const float Edge = 0.25f;

	/// <summary>
	/// The landing place, or none where it may not land there: outside its own section. The section's title is its top, and
	/// the row after the section - the number of rows, where it is the last - is its end.
	/// </summary>
	/// <param name="row">The row under the mouse.</param>
	/// <param name="part">How far down that row the mouse is, from nought to one.</param>
	public static COutlinerDropTarget? Find(IReadOnlyList<COutlinerRow> rows, COutlinerRow dragged, int row, float part)
	{
		int title = -1;
		int end = rows.Count;
		for (int index = 0; index < rows.Count; index++)
		{
			if (rows[index].Section != dragged.Section)
			{
				if (title >= 0)
				{
					end = index;
					break;
				}
			}
			else if (rows[index].IsTitle)
			{
				title = index;
			}
		}
		if (title < 0 || row < title || row > end || title + 1 >= end)
		{
			return null;
		}
		if (rows[title].ByHeadquarters && dragged is { IsGroup: false, GroupId: > 0 })
		{
			return UnderHeadquarters(rows, dragged.GroupId, end, row, part);
		}
		if (row == end)
		{
			return new COutlinerDropTarget(default, end);
		}
		if (row == title)
		{
			return new COutlinerDropTarget(Before(rows[title + 1]), title + 1);
		}
		// A unit under no headquarters goes under none.
		return dragged.IsGroup || rows[title].ByHeadquarters ? ForGroup(rows, end, row, part) : ForUnit(rows, end, row, part);
	}

	/// <summary>A unit under a headquarters: over that one's own row it lands first, past the section's end last.</summary>
	private static COutlinerDropTarget? UnderHeadquarters(IReadOnlyList<COutlinerRow> rows, int headquarters, int end, int row, float part)
	{
		if (row == end)
		{
			row--;
			part = 1f;
		}
		if (rows[row].GroupId != headquarters)
		{
			return null;
		}
		return rows[row].IsGroup ? InGroup(rows, end, row + 1, headquarters) : ForUnit(rows, end, row, part);
	}

	/// <summary>A group goes between the things of the main list: over an open group's units it is that group it stands beside.</summary>
	private static COutlinerDropTarget ForGroup(IReadOnlyList<COutlinerRow> rows, int end, int row, float part)
	{
		int first = row;
		while (!StartsItem(rows[first]))
		{
			first--;
		}
		int after = NextItem(rows, end, row);
		return row - first + part < (after - first) / 2f
			? new COutlinerDropTarget(Before(rows[first]), first)
			: AtItem(rows, end, after);
	}

	private static COutlinerDropTarget ForUnit(IReadOnlyList<COutlinerRow> rows, int end, int row, float part)
	{
		// Over a subordinate it lands after the unit the subordinate is listed under.
		while (rows[row].Depth > 0)
		{
			row--;
			part = 1f;
		}
		COutlinerRow over = rows[row];
		if (over.IsGroup)
		{
			if (part < Edge)
			{
				return new COutlinerDropTarget(Before(over), row);
			}
			if (part <= 1f - Edge)
			{
				return new COutlinerDropTarget(new COutlinerPlace(over.GroupId), row, IsOnGroup: true);
			}
			return over.IsGroupOpen ? InGroup(rows, end, row + 1, over.GroupId) : AtItem(rows, end, NextItem(rows, end, row));
		}
		if (part >= 0.5f)
		{
			do
			{
				row++;
			}
			while (row < end && rows[row].Depth > 0);
		}
		return over.GroupId > 0 ? InGroup(rows, end, row, over.GroupId) : AtItem(rows, end, row);
	}

	/// <summary>In an open group before the unit of a row, or last in it where the row is no longer the group's.</summary>
	private static COutlinerDropTarget InGroup(IReadOnlyList<COutlinerRow> rows, int end, int row, int group)
	{
		int before = row < end && !rows[row].IsGroup && rows[row].GroupId == group ? rows[row].Unit!.Id : 0;
		return new COutlinerDropTarget(new COutlinerPlace(group, BeforeUnit: before), row, IsInside: true);
	}

	/// <summary>In the main list before the unit or the group of a row, or last where the section ends there.</summary>
	private static COutlinerDropTarget AtItem(IReadOnlyList<COutlinerRow> rows, int end, int row)
	{
		return new COutlinerDropTarget(row < end ? Before(rows[row]) : default, row);
	}

	private static COutlinerPlace Before(COutlinerRow row)
	{
		return row.IsGroup ? new COutlinerPlace(BeforeGroup: row.GroupId) : new COutlinerPlace(BeforeUnit: row.Unit!.Id);
	}

	/// <summary>Whether a row begins a thing of the main list: a group, or a unit in none.</summary>
	private static bool StartsItem(COutlinerRow row) => row.IsGroup || row.GroupId == 0 && row.Depth == 0;

	private static int NextItem(IReadOnlyList<COutlinerRow> rows, int end, int row)
	{
		do
		{
			row++;
		}
		while (row < end && !StartsItem(rows[row]));
		return row;
	}
}
