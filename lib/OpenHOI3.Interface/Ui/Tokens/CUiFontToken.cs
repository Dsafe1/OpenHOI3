namespace OpenHOI3.Interface.Ui.Tokens;

/// <summary>
/// A typeface (<c>docs/mechanics/uilanguage.md</c>, section 8.1): the mod's own file, or a font the <c>.gfx</c> files
/// declare, drawn as <c>interface.md</c>, section 6, has it. <see cref="Shipped"/> is the stand-in for a hole: the
/// engine's own typeface, named by neither.
/// </summary>
public sealed record CUiFontToken(string Name, string File, string Gui)
{
	public static readonly CUiFontToken Shipped = new("", "", "");

	public bool IsShipped => File.Length == 0 && Gui.Length == 0;
}
