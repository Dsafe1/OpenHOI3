using System.Collections.Generic;
using OpenHOI3.Interface.Ui.Styles;

namespace OpenHOI3.Interface.Ui.Layout;

/// <summary>
/// What layout lays out (<c>docs/mechanics/uilanguage.md</c>, section 10.1): a node's sizes, limits, spacing, the way it
/// places its children, its words or its picture's size, and how its edges are snapped - and, once laid out, its
/// rectangle. Made from a tree by <see cref="CUiLayoutBuilder"/>, or directly, as the tests make it. All in canvas units.
/// </summary>
public sealed class CUiBox
{
	public EUiBoxKind Kind { get; set; } = EUiBoxKind.Leaf;

	public CUiLength Width { get; set; } = CUiLength.Fit;

	public CUiLength Height { get; set; } = CUiLength.Fit;

	public double LeastWidth { get; set; }

	public double MostWidth { get; set; } = double.PositiveInfinity;

	public double LeastHeight { get; set; }

	/// <summary>
	/// Whether a box as high as it wishes is never lower than what its <c>fill</c>s hold, whose wish is nought: a row of a list that shares its
	/// height, whose card fills the row however high that comes out, and is higher where its words need it.
	/// </summary>
	public bool HoldsItsFills { get; set; }

	/// <summary>How high such a box would be for what it holds alone, whatever least it is given: what the others of its line are brought to.</summary>
	public double NeededHeight { get; internal set; }

	public double MostHeight { get; set; } = double.PositiveInfinity;

	/// <summary>Its share of the room a <c>fill</c> leaves.</summary>
	public double Grow { get; set; } = 1;

	/// <summary>Whether it gives way before its neighbours where there is too little room for them all: a photograph before the text under it.</summary>
	public bool Yields { get; set; }

	public CUiEdges Margin { get; set; }

	public CUiEdges Pad { get; set; }

	/// <summary>The room a rail takes at its right while what it holds runs past it (section 16); nought for none, or where its pad has it.</summary>
	public double Strip { get; set; }

	/// <summary>Whether that room is kept: as it was before to begin with, then by what it holds.</summary>
	public bool Stripped { get; set; }

	public double Gap { get; set; }

	/// <summary>A flow's gap between its lines.</summary>
	public double LineGap { get; set; }

	/// <summary>A flow's most children on a line; nought for as many as fit.</summary>
	public int PerLine { get; set; }

	/// <summary>Whether a flow's lines are columns, its children one under another in each.</summary>
	public bool Down { get; set; }

	/// <summary>Where its children stand across its direction; in a stack, across.</summary>
	public EUiAlign Align { get; set; } = EUiAlign.Start;

	/// <summary>A stack's children down it.</summary>
	public EUiAlign Valign { get; set; } = EUiAlign.Start;

	/// <summary>Where it stands itself across its parent's direction, where it says so: a leaf that writes no words.</summary>
	public EUiAlign? Self { get; set; }

	public EUiJustify Justify { get; set; } = EUiJustify.Start;

	public bool Reverse { get; set; }

	/// <summary>Whether it clips or scrolls across: then its children's leasts are not its own, and nothing in it shrinks.</summary>
	public bool ClipX { get; set; }

	/// <summary>Whether it clips or scrolls down.</summary>
	public bool ClipY { get; set; }

	/// <summary>Its words, for a leaf that writes some.</summary>
	public string? Text { get; set; }

	public CUiTextStyle TextStyle { get; set; } = CUiTextStyle.Default;

	/// <summary>A picture's or an element's own size, for a leaf that has one; its content is that large.</summary>
	public double? IntrinsicWidth { get; set; }

	public double? IntrinsicHeight { get; set; }

	/// <summary>A <c>free</c> child's place, measured from one of the original's seven points.</summary>
	public (double X, double Y)? At { get; set; }

	public string From { get; set; } = "upper_left";

	public CUiLength? Left { get; set; }

	public CUiLength? Right { get; set; }

	public CUiLength? Top { get; set; }

	public CUiLength? Bottom { get; set; }

	/// <summary>Where its <c>.gui</c> declaration puts it, in its parent's inner rectangle: a <c>free</c> child that says none of its own.</summary>
	public CUiRect? Declared { get; set; }

	/// <summary>A grid's columns; null for one column a child.</summary>
	public List<CUiTrack>? Columns { get; set; }

	/// <summary>A grid's rows; null for each as high as its highest child.</summary>
	public List<CUiTrack>? Rows { get; set; }

	public int Span { get; set; } = 1;

	/// <summary>The named column of a grid's <c>columns</c> set it stands in.</summary>
	public string Col { get; set; } = "";

	public EUiSnap Snap { get; set; } = EUiSnap.Pixel;

	public List<CUiBox> Children { get; } = new();

	/// <summary>The tree node it was made for; -1 for none.</summary>
	public int Node { get; set; } = -1;

	// ---- what layout gives --------------------------------------------------------------------------------------

	/// <summary>Its laid width and height, unrounded.</summary>
	public double W { get; internal set; }

	public double H { get; internal set; }

	/// <summary>Its width before the window it is in was rounded to the screen's pixels: what its words were broken at, and what a window that stands in it is told.</summary>
	public double WholeW { get; internal set; }

	/// <summary>The room its words were broken into lines in, its pad taken off: they are drawn in the same lines.</summary>
	public double TextRoom { get; internal set; }

	/// <summary>Its rectangle in the window's coordinates, unrounded: where a moving node is drawn.</summary>
	public CUiRect Exact { get; internal set; }

	/// <summary>Its rectangle with its edges snapped: where it is drawn at rest, and hit.</summary>
	public CUiRect Rect { get; internal set; }

	/// <summary>The size its words are drawn at, after a shrink and the floor.</summary>
	public double TextSize { get; internal set; }

	public int Lines { get; internal set; }

	/// <summary>Its words' own width on the lines they take: what a text measures, beside its room.</summary>
	public double TextWidth { get; internal set; }

	/// <summary>Its words' height on the lines they take.</summary>
	public double TextHeight { get; internal set; }

	/// <summary>Whether its words were cut - an ellipsis, a clip, more lines than <c>lines</c>.</summary>
	public bool TextCut { get; internal set; }

	/// <summary>Whether its words wrapped for want of room, held to the least size: a design to look at (decision 17).</summary>
	public bool Wrapped { get; internal set; }

	/// <summary>Whether what it holds is still larger than it once every child is at its least, along its direction.</summary>
	public bool Overflows { get; internal set; }

	/// <summary>Whether it is a <c>fill</c> that got nothing to take.</summary>
	public bool Starved { get; internal set; }

	internal double WishW, LeastW, WishH, LeastH;

	/// <summary>Where it stands in the <c>free</c> that holds it, as far as the passes have got: what is beside it may be measured from it.</summary>
	internal double FromX, FromY;

	/// <summary>Its rectangle in that <c>free</c>, for one beside it.</summary>
	internal CUiRect InFree => new(FromX, FromY, W, H);

	public override string ToString() => $"{Kind} {Node} {Rect}";
}
