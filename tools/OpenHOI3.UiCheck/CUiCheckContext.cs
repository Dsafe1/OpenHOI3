namespace OpenHOI3.UiCheck;

/// <summary>One look a window is opened under: a theme, a density, a screen and a language (<c>docs/uicheck.md</c>).</summary>
internal sealed record CUiCheckContext(string Theme, string Density, CUiCheckShape Shape, string Language)
{
	public override string ToString() => $"{Theme}/{Density} {Shape} {Language}";
}
