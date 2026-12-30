using System;
using Godot;
using OpenHOI3.Gfx;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Ui.Styles;

namespace OpenHOI3.Ui;

/// <summary>
/// A text box of the interface files that no window declares - a line of the credits, the front end's version - written in the letters,
/// the size and the colour a theme of the declared interface gives a style of a name (<c>docs/mechanics/frontend.md</c>, section 10).
/// </summary>
public static class CUiBoxStyle
{
	/// <summary>The box in that style's letters, and the style; null, and the box as it was, where the theme now in force has none of the name.</summary>
	public static CUiTextStyle? Take(CGuiTextBox box, CGuiContext context, string name)
	{
		if (context.UiLanguage is not { } look)
		{
			return null;
		}
		var sheet = new CUiStyleSheet(look.Look);
		if (sheet.Chain(name).Count == 0)
		{
			return null;
		}
		CUiTextStyle style = sheet.Compute(name).Text;
		Font face = look.Faces.For(style.Font);
		int size = Math.Max(1, (int)Math.Round(style.Size));
		box.ChangeFont(new CGuiFont
		{
			Name = name, Font = face, Size = size, SharedColours = look.Colours,
			// Its letters stand on the line the box's own stood on, one row over the next.
			Ascent = box.Font?.Ascent ?? CGuiFonts.OwnAscent(face, size), LineHeight = box.Font?.LineHeight ?? CGuiFonts.OwnHeight(face, size),
			Color = new Color((float)style.Colour.R, (float)style.Colour.G, (float)style.Colour.B, (float)style.Colour.A),
		});
		return style;
	}
}
