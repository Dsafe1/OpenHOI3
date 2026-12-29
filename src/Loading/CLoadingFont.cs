using Godot;
using OpenHOI3.Content;
using OpenHOI3.Gfx;

namespace OpenHOI3.Loading;

/// <summary>
/// <c>Loading_Font</c>, the font of the loading screen's line and of the notices drawn over a game
/// (<c>docs/mechanics/loadingscreen.md</c>, sections 2 and 6): found among the <c>font</c> entries first, then the
/// bitmap fonts, as the original looks it up. A <c>font</c> entry's typeface is drawn in the shipped one that stands
/// for it, at the size whose cell is the entry's <c>height</c>, as Windows takes a positive height.
/// </summary>
public sealed class CLoadingFont
{
	public const string FontName = "Loading_Font";

	private readonly CGuiFont? _font;

	public CLoadingFont(CDirectorySettings directories)
	{
		CGuiFonts fonts = CGuiFonts.Load(directories);
		_font = fonts.FindTrueType(FontName) ?? fonts.Find(FontName);
	}

	/// <summary>A line centred across and down a box, in the text's own bytes.</summary>
	public void DrawCentred(CanvasItem on, Vector2 boxAt, Vector2 boxSize, string line)
	{
		if (_font is null || line.Length == 0)
		{
			return;
		}
		if (_font.TrueType && _font.Font is { } face)
		{
			string shown = Interface.Loading.CLoadingLayout.DisplayLine(line, _font.Reads);
			float width = face.GetStringSize(shown, HorizontalAlignment.Left, -1f, _font.Size).X;
			var at = new Vector2(Mathf.Round(boxAt.X + (boxSize.X - width) / 2f),
				Mathf.Round(boxAt.Y + (boxSize.Y - CGuiFonts.OwnHeight(face, _font.Size)) / 2f + CGuiFonts.OwnAscent(face, _font.Size)));
			on.DrawString(face, at, shown, HorizontalAlignment.Left, -1f, _font.Size, _font.Color);
			return;
		}
		var baseline = new Vector2(Mathf.Round(boxAt.X + (boxSize.X - _font.Width(line)) / 2f),
			Mathf.Round(boxAt.Y + (boxSize.Y - _font.LineHeight) / 2f + _font.Ascent));
		_font.Draw(on, baseline, line, _font.Color);
	}
}
