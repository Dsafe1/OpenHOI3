namespace OpenHOI3.Content.Gui;

/// <summary>Where a typeface file's kerning was read from (<see cref="COpenTypeFace"/>).</summary>
public enum EOpenTypeKerning
{
	/// <summary>The file has neither table, or neither holds a pair this reads.</summary>
	None,

	/// <summary>The old <c>kern</c> table's pairs, format 0: read only where the file has no <c>GPOS</c> table, as a shaper does.</summary>
	Kern,

	/// <summary>The <c>GPOS</c> table's pair adjustments under the <c>kern</c> feature, formats 1 and 2, extensions opened.</summary>
	Gpos,
}
