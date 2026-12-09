namespace OpenHOI3.Interface.Wiki.Charts;

/// <summary>
/// What colour a shape is drawn in, as a role: each renderer chooses the colour for its own page - the window's dark one,
/// the saved page's white - so that a chart is laid out once for both.
/// </summary>
public enum EWikiInk
{
	/// <summary>A gridline: faint.</summary>
	Grid,

	/// <summary>An axis's base line, and a mark's line.</summary>
	Base,

	/// <summary>An axis's labels: muted.</summary>
	Axis,

	/// <summary>The page's own text colour: a chart's unit, a label that must read.</summary>
	Ink,

	/// <summary>A line's or a side's colour, by its place in the charts' palette (<see cref="CWikiShape.Colour"/>).</summary>
	Side,

	/// <summary>A colour of the chart's own, <c>0xRRGGBB</c> in <see cref="CWikiShape.Colour"/>: a country's.</summary>
	Rgb,

	/// <summary>A shaded span behind a time chart's lines, a battle: a light wash, <see cref="CWikiShape.Alpha"/> times as strong.</summary>
	Shade,

	/// <summary>A step of a sequential scale, nought (nothing) to four (most), in <see cref="CWikiShape.Colour"/>: a calendar's square.</summary>
	Level,

	/// <summary>The page's headings' colour: an order of battle's boxes, lines and size marks.</summary>
	Heading,

	/// <summary>The page's links' colour: a name that opens its page.</summary>
	Link,

	/// <summary>A box's ground, as the infobox's.</summary>
	Ground,

	/// <summary>
	/// A slight tint laid over a box's ground by the kind of unit it stands for, <see cref="EWikiUnitTint"/> in
	/// <see cref="CWikiShape.Colour"/>: an order of battle's boxes and its key.
	/// </summary>
	Tint,
}
