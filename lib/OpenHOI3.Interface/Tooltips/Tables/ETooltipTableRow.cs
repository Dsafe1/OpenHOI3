namespace OpenHOI3.Interface.Tooltips.Tables;

/// <summary>What a row of a tooltip's table is, which says how it is drawn (<c>docs/mechanics/builtin.md</c>, section 8).</summary>
public enum ETooltipTableRow
{
	/// <summary>The columns' names, with a rule under it.</summary>
	Header,

	/// <summary>An ordinary row; every other one is drawn a shade apart.</summary>
	Row,

	/// <summary>A caption across the whole table, naming what the rows under it belong to.</summary>
	Group,

	/// <summary>What the rows above it come to, with a rule over it.</summary>
	Total,
}
