using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A row of a table as a gallery's box (<see cref="CWikiGallery"/>): under its band a picture - a portrait, or the
/// gallery's placeholder - or a row of pips, one filled; then its lines.
/// </summary>
public sealed class CWikiGalleryBox
{
	/// <summary>Its picture: a path below the install or a sprite's name; null for none, the gallery's placeholder drawn instead.</summary>
	public string? Picture { get; init; }

	/// <summary>How many pips it draws in a row in place of a picture: a law group's laws, in the files' order; 0 for none.</summary>
	public int Pips { get; init; }

	/// <summary>The pip filled, from 0: the law in force; -1 for none.</summary>
	public int Filled { get; init; } = -1;

	/// <summary>What the pips stand for, shown on hover: a group's laws, one a line, the one in force said so.</summary>
	public string? PipsTip { get; init; }

	public List<CWikiGalleryLine> Lines { get; } = new();
}
