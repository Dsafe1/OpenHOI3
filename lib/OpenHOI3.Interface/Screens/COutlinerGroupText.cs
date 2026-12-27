using System;
using System.Globalization;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Tooltips;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// The mod's windows of the player's groups in the outliner, what is in them, and what they say: an enhanced game's.
/// Without <see cref="GroupWindow"/> the list is the original's. See <c>docs/mechanics/outliner.md</c>, section 10.
/// </summary>
public static class COutlinerGroupText
{
	/// <summary>A group's row.</summary>
	public const string GroupWindow = "openhoi_outliner_group";

	/// <summary>Its button, the whole row.</summary>
	public const string RowName = "group_row";

	/// <summary>Its picture of two frames: closed and open.</summary>
	public const string ArrowName = "group_arrow";

	/// <summary>Its name, its count of units and of ships or wings.</summary>
	public const string NameName = "group_name";
	public const string CountName = "group_count";

	/// <summary>Its picture of two frames, moving and fighting: on a closed group alone.</summary>
	public const string MarkName = "group_mark";

	/// <summary>
	/// What makes a fleets' or an air units' section title a button that closes the section: put under the title's text, with
	/// an arrow as a group's, and while it is closed the section's count and mark.
	/// </summary>
	public const string SectionWindow = "openhoi_outliner_section";
	public const string SectionRow = "section_row";
	public const string SectionArrow = "section_arrow";
	public const string SectionCount = "section_count";
	public const string SectionMark = "section_mark";

	/// <summary>What is put under the text of a selected unit's row.</summary>
	public const string SelectedWindow = "openhoi_outliner_selected";

	/// <summary>What is put over a fleets' or an air units' section title, with the button of a new group.</summary>
	public const string NewWindow = "openhoi_outliner_new_group";
	public const string NewButton = "new_group";

	/// <summary>
	/// What is put over the same titles to change between the player's own groups and the headquarters, with a picture of
	/// two frames that shows which of them the section is in.
	/// </summary>
	public const string SwitchWindow = "openhoi_outliner_switch";
	public const string SwitchButton = "switch_list";
	public const string SwitchPicture = "switch_mode";

	/// <summary>The box a name is typed in, put over the row it is for.</summary>
	public const string NamingWindow = "openhoi_outliner_naming";
	public const string NamingBox = "group_name";

	/// <summary>What a right click on a group opens, and on a headquarters, which has the two of sorting alone.</summary>
	public const string MenuWindow = "openhoi_outliner_menu";
	public const string HeadquartersMenuWindow = "openhoi_outliner_hq_menu";
	public const string RenameButton = "rename_group";
	public const string DeleteButton = "delete_group";
	public const string SortNameButton = "sort_group_name";
	public const string SortSizeButton = "sort_group_size";

	/// <summary>The line where a dragged row would land, and the row that follows the mouse.</summary>
	public const string LineWindow = "openhoi_outliner_line";
	public const string DragWindow = "openhoi_outliner_drag";
	public const string DragName = "drag_name";

	public const string NewKey = "OPENHOI_OUTLINER_NEW_GROUP";
	public const string RenameKey = "OPENHOI_OUTLINER_RENAME_GROUP";
	public const string DeleteKey = "OPENHOI_OUTLINER_DELETE_GROUP";
	public const string SortNameKey = "OPENHOI_OUTLINER_SORT_NAME";
	public const string SortSizeKey = "OPENHOI_OUTLINER_SORT_SIZE";
	public const string SectionKey = "OPENHOI_OUTLINER_SECTION";
	public const string MovingKey = "OPENHOI_OUTLINER_MOVING";
	public const string FightingKey = "OPENHOI_OUTLINER_FIGHTING";
	public const string NamingKey = "OPENHOI_OUTLINER_NAMING";
	public const string FleetsKey = "OPENHOI_OUTLINER_FLEETS";
	public const string AirUnitsKey = "OPENHOI_OUTLINER_AIR_UNITS";
	public const string FleetsUnderKey = "OPENHOI_OUTLINER_HQ_FLEETS";
	public const string AirUnitsUnderKey = "OPENHOI_OUTLINER_HQ_AIR_UNITS";

	/// <summary>The switch's tooltip, by what the section is in.</summary>
	public const string InGroupsKey = "OPENHOI_OUTLINER_IN_GROUPS";
	public const string InHeadquartersKey = "OPENHOI_OUTLINER_IN_HEADQUARTERS";

	/// <summary>The places of a group's name, its two counts and what its units are doing in its tooltip, and of a number.</summary>
	public const string NamePlace = "NAME";
	public const string UnitsPlace = "UNITS";
	public const string PartsPlace = "PARTS";
	public const string StatusPlace = "STATUS";
	public const string NumberPlace = "NUM";

	/// <summary>How many units a group or a section has, and how many ships or wings they have.</summary>
	public static string Count(COutlinerUnits held) => Number(held.Count) + " · " + Number(held.Parts);

	private static string Number(int number) => number.ToString(CultureInfo.InvariantCulture);

	/// <summary>The mark's frame for units whose rows are not shown: 2 where one fights, else 1 where one moves, else none.</summary>
	public static int Mark(COutlinerUnits held) => held.Fighting > 0 ? 2 : held.Moving > 0 ? 1 : 0;

	/// <summary>A line each for how many of the units fight and how many move, where any do.</summary>
	private static string Status(Func<string, string> localise, COutlinerUnits held)
	{
		string text = "";
		foreach ((string key, int number) in new[] { (FightingKey, held.Fighting), (MovingKey, held.Moving) })
		{
			if (number > 0)
			{
				text += "\n" + CTextTemplate.Fill(localise(key), (NumberPlace, Number(number)));
			}
		}
		return text;
	}

	/// <summary>A section's title: what its units are doing, and what a click does.</summary>
	public static CTooltip Section(Func<string, string> localise, COutlinerRow row)
	{
		return new CTooltip { Text = (localise(SectionKey) + Status(localise, row.Held!)).Trim('\n') };
	}

	/// <summary>The switch's tooltip: how the section is arranged, and what a click makes of it.</summary>
	public static CTooltip Switch(Func<string, string> localise, bool byHeadquarters)
	{
		return new CTooltip { Text = localise(byHeadquarters ? InHeadquartersKey : InGroupsKey) };
	}

	/// <summary>A group's or a headquarters' tooltip: its whole name, what its two figures are, and what may be done with it.</summary>
	public static CTooltip Group(Func<string, string> localise, COutlinerRow row)
	{
		bool isFleets = row.Section == EOutlinerSection.NavalUnits;
		string key = row.Headquarters is null ? isFleets ? FleetsKey : AirUnitsKey : isFleets ? FleetsUnderKey : AirUnitsUnderKey;
		return new CTooltip
		{
			Text = CTextTemplate.Fill(localise(key),
				(NamePlace, row.GroupName), (UnitsPlace, Number(row.Held!.Count)), (PartsPlace, Number(row.Held.Parts)),
				(StatusPlace, Status(localise, row.Held))),
		};
	}

	/// <summary>The kind of unit a section's layout is of; none for a section the player cannot arrange.</summary>
	public static Sim.Units.EUnitKind? KindOf(EOutlinerSection section) => section switch
	{
		EOutlinerSection.NavalUnits => Sim.Units.EUnitKind.Navy,
		EOutlinerSection.AirUnits => Sim.Units.EUnitKind.Air,
		_ => null,
	};
}
