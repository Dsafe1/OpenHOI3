using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Interface.Ui.Styles;

/// <summary>
/// How a node's words are written, computed (<c>docs/mechanics/uilanguage.md</c>, section 9.4): a <c>text</c> token's
/// keys under the style's and the node's own. <see cref="Size"/> is the capital's cell in canvas units; <see cref="Least"/>
/// the size a <c>shrink</c> may go down to, by whole <see cref="Step"/>s. <see cref="Tabular"/> gives every digit the
/// widest digit's advance - the default wherever a <c>roll</c> or a <c>count</c> stands (14.1).
/// </summary>
public sealed record CUiTextStyle
{
	public static readonly CUiTextStyle Default = new();

	public CUiFontToken Font { get; init; } = CUiFontToken.Shipped;

	public double Size { get; init; } = CUiLook.MissingLength;

	public CUiRgba Colour { get; init; } = CUiRgba.White;

	public EUiTextAlign Align { get; init; } = EUiTextAlign.Left;

	public EUiTextValign Valign { get; init; } = EUiTextValign.Centre;

	/// <summary>Units added between letters.</summary>
	public double Spacing { get; init; }

	/// <summary>Units from line to line at <see cref="Size"/>, less as a shrink draws it smaller; the typeface's own where nought.</summary>
	public double Leading { get; init; }

	/// <summary>How far apart its lines stand at a size, the typeface's own height given.</summary>
	public double LineHeight(double size, double own) => Leading > 0 && Size > 0 ? Leading * size / Size : own;

	/// <summary><c>case = upper</c>: written in capitals.</summary>
	public bool Upper { get; init; }

	/// <summary>The most lines; null for as many as it takes.</summary>
	public int? Lines { get; init; }

	public EUiTextFit Fit { get; init; } = EUiTextFit.Wrap;

	/// <summary>The least size a <c>shrink</c> draws at; nought where not given, which shrinks to the floor of <c>least_text</c>.</summary>
	public double Least { get; init; }

	public double Step { get; init; } = 1;

	/// <summary>What a colour escape does: <c>keep</c>, <c>strip</c>, or <c>theme</c>.</summary>
	public string Codes { get; init; } = "keep";

	public bool Tabular { get; init; }

	/// <summary>Which figure of the text directs a change, from one.</summary>
	public int Number { get; init; } = 1;
}
