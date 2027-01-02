namespace OpenHOI3.Content.Gui;

/// <summary>One table of a typeface's kerning: a pair's adjustment in the typeface's units, or null where it does not apply.</summary>
public interface IOpenTypePairs
{
	int? Of(int first, int second);
}
