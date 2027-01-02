namespace OpenHOI3.Content.Ui.Shading;

/// <summary>
/// What the reader or the checker found wrong in a <c>.shade</c> file, at a line and a column counted from one. An error
/// keeps the file from any renderer; a warning does not. Written as a compiler writes it,
/// <c>file:line:column: message</c>, since the checker is the only toolchain a mod's author has.
/// </summary>
public sealed record CShadeProblem(string File, int Line, int Column, string Message, bool IsWarning = false)
{
	public override string ToString() => $"{File}:{Line}:{Column}: {(IsWarning ? "warning: " : "")}{Message}";
}
