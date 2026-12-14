using System;
using System.Globalization;
using System.Text;
using OpenHOI3.Content.Gui;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// An enhanced game's restructuring window (<c>docs/mechanics/restructure.md</c>): the names a mod declares it by and
/// what its elements say. The window is the mod's - <c>openhoi_restructure_window</c> and the two kinds of line, in its
/// <c>interface/openhoi</c> folder - and so is every word: the engine writes names the game has, figures, and the mod's
/// own texts with the figures put in.
/// </summary>
public static class CRestructureText
{
	/// <summary>The window. With none declared there is no restructuring, and the reorganise button is the original's.</summary>
	public const string WindowName = "openhoi_restructure_window";

	/// <summary>A line of the left list: <c>select</c>, <c>counter_type</c>, <c>counter_size</c>, <c>name</c>, <c>count</c>.</summary>
	public const string EntryName = "openhoi_restructure_entry";

	/// <summary>A line of the template's list: <c>remove</c> and the same four.</summary>
	public const string TemplateEntryName = "openhoi_restructure_template_entry";

	public const string AvailableList = "available_list";
	public const string TemplateList = "template_list";
	public const string SelectButton = "select";
	public const string RemoveButton = "remove";
	public const string NameText = "name";
	public const string CountText = "count";

	/// <summary>The tick that has the brigades of the combined arms base groups taken group by group.</summary>
	public const string GroupTick = "group_headquarters";

	/// <summary>How many places the template has, over how many a division may.</summary>
	public const string SizeText = "size";

	/// <summary>The combined arms bonus a unit of the template would have.</summary>
	public const string CombinedArmsText = "combined_arms";

	/// <summary>How many units are to be formed, and the three buttons that change it.</summary>
	public const string UnitsText = "units";
	public const string FewerButton = "units_fewer";
	public const string MoreButton = "units_more";
	public const string MostButton = "units_most";

	/// <summary>What the order would do, in the mod's words.</summary>
	public const string SummaryText = "summary";

	/// <summary>
	/// The neighbouring province the units formed are sent to after, and the two buttons that choose it: the one before,
	/// the next, staying where they are among them.
	/// </summary>
	public const string DestinationText = "destination";
	public const string DestinationPrevious = "destination_previous";
	public const string DestinationNext = "destination_next";

	public const string ExecuteButton = "execute";
	public const string CloseButton = "closebutton";

	/// <summary>The elements an air unit's window does not show, air units going nowhere by a way: the province, its two buttons, its label and what lies behind it.</summary>
	public static readonly string[] NotAir =
	{
		DestinationText, DestinationText + "_label", DestinationText + "_bg", DestinationPrevious, DestinationNext,
	};

	/// <summary>What stands for the province while the units formed stay where they are.</summary>
	public const string StayKey = "OPENHOI_RESTRUCTURE_STAY";

	/// <summary>The tooltip of the province and its two buttons.</summary>
	public const string DestinationTipKey = "OPENHOI_RESTRUCTURE_DESTINATION_TIP";

	/// <summary>The elements a land unit's window alone shows: the tick, the size and the bonus, each with its label.</summary>
	public static readonly string[] LandOnly =
	{
		GroupTick, GroupTick + "_label", SizeText, SizeText + "_label", CombinedArmsText, CombinedArmsText + "_label",
	};

	/// <summary>The reorganise button's tooltip with three units or more, where they may be restructured and where not.</summary>
	public const string ButtonTipKey = "OPENHOI_RESTRUCTURE_TIP";
	public const string ButtonNotTipKey = "OPENHOI_RESTRUCTURE_NOT_TIP";

	/// <summary>A line's tooltip in the left list and in the template's.</summary>
	public const string AddTipKey = "OPENHOI_RESTRUCTURE_ADD_TIP";
	public const string RemoveTipKey = "OPENHOI_RESTRUCTURE_REMOVE_TIP";

	/// <summary>
	/// What the order would do: <c>$FORMED$</c> units of the template, <c>$KEPT$</c> of them selected units and
	/// <c>$NEW$</c> of them made; <c>$MOVED$</c> brigades changing their unit, <c>$LEFT$</c> in no unit of the template,
	/// <c>$SPARE$</c> units made for those of them no selected unit has room for, <c>$EMPTIED$</c> selected units left
	/// with nothing - and <c>$MADE$</c>, every unit made.
	/// </summary>
	public const string SummaryKey = "OPENHOI_RESTRUCTURE_SUMMARY";

	/// <summary>What stands there while there is nothing to form.</summary>
	public const string NoSummaryKey = "OPENHOI_RESTRUCTURE_SUMMARY_NONE";

	/// <summary>A line's name: its type's, or its combined arms group's.</summary>
	public static string Name(Func<string, string> localise, CRestructureSlot slot)
	{
		return localise(slot.Type is { } type ? type.Key : slot.Group);
	}

	/// <summary>
	/// A left line's figure: how many the selected units hold - and before it, once the template asks for any, how many
	/// the units to be formed take, <c>6/14</c>.
	/// </summary>
	public static string Count(CRestructureRow row, int units)
	{
		int used = row.Each * units;
		string have = row.Have.ToString(CultureInfo.InvariantCulture);
		return used > 0 ? used.ToString(CultureInfo.InvariantCulture) + "/" + have : have;
	}

	/// <summary>A template line's figure: how many of it one unit takes.</summary>
	public static string Each(CRestructureRow row)
	{
		return row.Each.ToString(CultureInfo.InvariantCulture);
	}

	/// <summary>The template's places over the most a division may have.</summary>
	public static string Size(CRestructureDesign design)
	{
		return design.Template.Count.ToString(CultureInfo.InvariantCulture) + "/"
			+ design.SizeLimit.ToString(CultureInfo.InvariantCulture);
	}

	/// <summary>The bonus as the division designer writes it.</summary>
	public static string CombinedArms(CRestructureDesign design)
	{
		return CDesignTotals.CombinedArms(design.CombinedArms());
	}

	/// <summary>How many units are to be formed over how many there is enough for.</summary>
	public static string Units(CRestructureDesign design)
	{
		return design.Count.ToString(CultureInfo.InvariantCulture) + "/" + design.Most.ToString(CultureInfo.InvariantCulture);
	}

	/// <summary>Where the units formed are sent after: the province's name, or the mod's word for staying.</summary>
	public static string Destination(Func<string, string> localise, CRestructureDesign design)
	{
		return design.Destination is { } province ? province.Name : localise(StayKey);
	}

	/// <summary>The tooltip of the province and its two buttons: the mod's text.</summary>
	public static CTooltip DestinationTooltip(Func<string, string> localise)
	{
		return new CTooltip { Text = localise(DestinationTipKey) };
	}

	/// <summary>The mod's text of what the order would do, its figures put in; its other text with nothing to form.</summary>
	public static string Summary(Func<string, string> localise, CRestructurePlan? plan)
	{
		if (plan is null)
		{
			return localise(NoSummaryKey);
		}
		static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
		return CTextTemplate.Fill(localise(SummaryKey),
			("FORMED", Number(plan.Formed)), ("KEPT", Number(plan.Kept.Count)), ("NEW", Number(plan.MadeOfTemplate)),
			("MOVED", Number(plan.Moved)), ("LEFT", Number(plan.LeftOver)), ("SPARE", Number(plan.Made - plan.MadeOfTemplate)),
			("EMPTIED", Number(plan.Emptied)), ("MADE", Number(plan.Made)));
	}

	/// <summary>
	/// A line's tooltip: the mod's text for the list it is in, and under it, for a group's line, each type the selected
	/// units hold of the group with how many.
	/// </summary>
	public static CTooltip RowTooltip(Func<string, string> localise, CRestructureRow row, string key)
	{
		var text = new StringBuilder(localise(key));
		if (row.Slot.IsGroup)
		{
			foreach ((CSubUnitType type, int count) in row.Types)
			{
				text.Append('\n').Append(count.ToString(CultureInfo.InvariantCulture)).Append(' ').Append(localise(type.Key));
			}
		}
		return new CTooltip { Text = text.ToString() };
	}

	/// <summary>The reorganise button's tooltip with three units or more selected.</summary>
	public static CTooltip ButtonTooltip(Func<string, string> localise, bool may)
	{
		return new CTooltip { Text = localise(may ? ButtonTipKey : ButtonNotTipKey) };
	}

	/// <summary>
	/// The picture a line's button takes for its combined arms group, as the lists a brigade is built from colour theirs:
	/// the button's own sprite's name with the group's number after it, where there is a sprite of that name. A
	/// built-in picture has no name to number, and takes the number on the sprite it has its colour of
	/// (<c>color_of</c>): the same picture in the colour of that sprite's name with the number after it, where there is
	/// one - so a line here is the colour of the builder's line for the group, and that colour is kept in the builder's
	/// pictures alone. Nothing where there is no such sprite, or the type is in no group: the line keeps its own.
	/// </summary>
	public static string? RowSprite(string sprite, int groupNumber, Func<string, bool> hasSprite)
	{
		if (groupNumber <= 0 || sprite.Length == 0)
		{
			return null;
		}
		string number = groupNumber.ToString(CultureInfo.InvariantCulture);
		if (CBuiltInSprite.FromName(sprite) is { } builtIn)
		{
			return builtIn.ColourOf.Length != 0 && hasSprite(builtIn.ColourOf + number)
				? (builtIn with { ColourOf = builtIn.ColourOf + number }).Name
				: null;
		}
		return hasSprite(sprite + number) ? sprite + number : null;
	}
}
