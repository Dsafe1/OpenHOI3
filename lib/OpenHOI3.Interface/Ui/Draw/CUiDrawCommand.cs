namespace OpenHOI3.Interface.Ui.Draw;

/// <summary>
/// One command of a display list (<c>docs/mechanics/uilanguage.md</c>, section 19.1), engine-neutral: what a node draws,
/// in the window's coordinates, its colours with every alpha that reaches it already multiplied in (section 7). The list
/// is modelled on RmlUi's render interface: the required tier is geometry - polygons, lines, words, pictures - and a
/// scissor; the optional tier is a transform, a clip to a shape, a group composited through an effect, a material and a
/// shadow. <see cref="Node"/> is the tree node it was drawn for, by which a node's commands are patched in place.
/// </summary>
public abstract record CUiDrawCommand(int Node);
