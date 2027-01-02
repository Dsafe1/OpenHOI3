using System.Collections.Generic;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Interface.Ui.Styles;

/// <summary>
/// One layer of a computed style (<c>docs/mechanics/uilanguage.md</c>, section 9.2), every key of its kind resolved
/// through the look: a fill's colour or gradient, a line's side, width, inset and length, a shadow's offset, blur,
/// spread and whether it is inner, a glow's reach, a bar's side and width, a picture's sprite, frame, fit, place and
/// tints; its material and the material's parameters as values; its blend, alpha and snap. A key it is not given is
/// its kind's default.
/// </summary>
public sealed record CUiComputedLayer(string Name, string Kind)
{
	public CUiRgba Colour { get; init; } = CUiRgba.Clear;

	/// <summary>A fill's gradient, CSS's linear one: <c>from</c> at the starting point, the angle in degrees, nought up and clockwise.</summary>
	public (CUiRgba From, CUiRgba To, double Angle)? Gradient { get; init; }

	/// <summary><c>top</c>, <c>bottom</c>, <c>left</c>, <c>right</c> or <c>all</c>.</summary>
	public string Side { get; init; } = "all";

	public double Width { get; init; } = 1;

	public double Inset { get; init; }

	/// <summary>How far short of its side's ends a bar stops; its inset where null.</summary>
	public double? Ends { get; init; }

	/// <summary>A line's length: so many units, or - where <see cref="LengthIsShare"/> - a share drawn from one end; null for the whole side.</summary>
	public double? Length { get; init; }

	public bool LengthIsShare { get; init; }

	public (double X, double Y) Offset { get; init; }

	public double Blur { get; init; }

	public double Spread { get; init; }

	public bool Inner { get; init; }

	public double Reach { get; init; }

	public string Sprite { get; init; } = "";

	public string File { get; init; } = "";

	/// <summary>Whether it is the picture the element's own screen gave it (<c>source = own</c>).</summary>
	public bool Own { get; init; }

	/// <summary>The frame shown, from one; nought is the one its element stands at, of a picture that is the element's own.</summary>
	public int Frame { get; init; } = 1;

	/// <summary>How many frames a <c>file</c> holds; nought where not said.</summary>
	public int Frames { get; init; }

	/// <summary>A picture's fit: <c>stretch</c>, <c>contain</c>, <c>cover</c>, <c>none</c>, <c>scale_down</c>, <c>tile</c>, <c>nine</c>.</summary>
	public string Fit { get; init; } = "stretch";

	/// <summary>Where a fitted picture is set, as shares; the middle where not given.</summary>
	public (double X, double Y) At { get; init; } = (0.5, 0.5);

	/// <summary>How much of a picture's own edges is left out; null for none.</summary>
	public CUiCrop? Crop { get; init; }

	/// <summary>How far in from the node's edges a picture is fitted - above, right, below, left; null for none.</summary>
	public (double Top, double Right, double Bottom, double Left)? Pad { get; init; }

	public CUiRgba? Tint { get; init; }

	public CUiRgba? Tint2 { get; init; }

	public string Material { get; init; } = "";

	/// <summary>The material's parameters the layer sets, each a figure or a colour: a node's own (section 15.2).</summary>
	public IReadOnlyDictionary<string, object> Params { get; init; } = new Dictionary<string, object>();

	/// <summary><c>mix</c>, <c>add</c>, <c>multiply</c>, <c>overlay</c> or <c>mask</c>.</summary>
	public string Blend { get; init; } = "mix";

	public double Alpha { get; init; } = 1;

	/// <summary>The layer's own snap; its node's where null.</summary>
	public EUiSnap? Snap { get; init; }
}
