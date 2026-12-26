using System;
using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Interface.Ui.Tokens;

/// <summary>
/// A colour as the engine computes with it (<c>docs/mechanics/uilanguage.md</c>, section 7): red, green, blue and alpha,
/// each nought to one, the colour's own encoded sRGB components - **not multiplied by the alpha**, as a mod and a shader
/// see a colour. Every mix of two colours anywhere - an expression's <c>mix</c>, a transition, a gradient's stops, a
/// ramp - is <see cref="Mix"/>, CSS's <c>color-mix(in srgb)</c>, premultiplied; one function, never a renderer's.
/// (The specification calls it <c>CUiColour.Mix</c>: <c>CUiColour</c> is <c>Content</c>'s colour as written, whole
/// numbers, and this is the engine's.)
/// </summary>
public readonly record struct CUiRgba(double R, double G, double B, double A)
{
	/// <summary>The stand-in a hole is drawn in, so that it is seen (section 8.2).</summary>
	public static readonly CUiRgba Magenta = new(1, 0, 1, 1);

	public static readonly CUiRgba White = new(1, 1, 1, 1);

	public static readonly CUiRgba Black = new(0, 0, 0, 1);

	public static readonly CUiRgba Clear = new(0, 0, 0, 0);

	public static CUiRgba From(CUiColour colour) => new(colour.R / 255.0, colour.G / 255.0, colour.B / 255.0, colour.A / 255.0);

	/// <summary>The colour as whole numbers 0 to 255, each rounded, a half going up.</summary>
	public CUiColour ToColour() => new(Byte(R), Byte(G), Byte(B), Byte(A));

	private static byte Byte(double share) => (byte)Math.Clamp(Math.Floor(share * 255 + 0.5), 0, 255);

	/// <summary>
	/// <c>mix(a, b, t)</c>: CSS's <c>color-mix(in srgb, a, b t)</c>, which mixes premultiplied by alpha (CSS Color 5,
	/// section 3; CSS Color 4, section 13.5): <c>alpha = (1 - t) a.alpha + t b.alpha</c>, each of red, green and blue
	/// <c>((1 - t) a.c a.alpha + t b.c b.alpha) / alpha</c>, nought where the alpha is nought. A mix towards a transparent
	/// colour fades; it does not turn towards that colour's unseen components. The share is held to nought to one.
	/// </summary>
	public static CUiRgba Mix(CUiRgba a, CUiRgba b, double t)
	{
		t = Math.Clamp(t, 0, 1);
		double alpha = (1 - t) * a.A + t * b.A;
		if (alpha <= 0)
		{
			return Clear;
		}
		double Part(double x, double y) => ((1 - t) * x * a.A + t * y * b.A) / alpha;
		return new CUiRgba(Part(a.R, b.R), Part(a.G, b.G), Part(a.B, b.B), alpha);
	}

	/// <summary><c>alpha(a, share)</c>: the colour's own alpha times the share (section 7).</summary>
	public CUiRgba TimesAlpha(double share) => this with { A = Math.Clamp(A * share, 0, 1) };

	/// <summary>
	/// <c>lighten(a, t)</c>, ours: red, green and blue the share of the way to white, the alpha kept - the premultiplied mix
	/// of the colour made opaque towards opaque white, its own alpha put back.
	/// </summary>
	public CUiRgba Lighten(double t) => Mix(this with { A = 1 }, White, t) with { A = A };

	/// <summary><c>darken(a, t)</c>, ours: red, green and blue the share of the way to black, the alpha kept.</summary>
	public CUiRgba Darken(double t) => Mix(this with { A = 1 }, Black, t) with { A = A };

	/// <summary>How light a colour must be to be seen on a dark ground, where nothing else is said.</summary>
	public const double SeenFrom = 0.16;

	/// <summary>How light it looks, nought to one: Rec. 709's weights over the encoded components, as the renderer's own.</summary>
	public double Lightness => 0.2126 * R + 0.7152 * G + 0.0722 * B;

	/// <summary>A colour darker than <paramref name="least"/> mixed towards another as far as it is under it, black all the way; any other as it is.</summary>
	public CUiRgba Lifted(CUiRgba towards, double least = SeenFrom) =>
		least > 0 && Lightness < least ? Mix(this with { A = 1 }, towards with { A = 1 }, (least - Lightness) / least) with { A = A } : this;

	/// <summary>Whether two colours are one to within a margin on each component.</summary>
	public bool Near(CUiRgba other, double margin = 1e-9) =>
		Math.Abs(R - other.R) <= margin && Math.Abs(G - other.G) <= margin && Math.Abs(B - other.B) <= margin
		&& Math.Abs(A - other.A) <= margin;

	public override string ToString() => ToColour().ToString();
}
