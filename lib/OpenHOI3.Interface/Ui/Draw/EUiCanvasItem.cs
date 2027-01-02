namespace OpenHOI3.Interface.Ui.Draw;

/// <summary>
/// What one canvas item of a surface draws (<c>docs/mechanics/uilanguage.md</c>, section 19.1): a canvas item of the
/// renderer's has one material and one way of blending, so a display list is drawn by several, in its order.
/// </summary>
public enum EUiCanvasItem
{
	/// <summary>Draws nothing itself: holds the items under a clip, a transform or a group, in order.</summary>
	Group,

	/// <summary>Plain shapes, lines, words and pictures, laid on by mixing: one item for a run of them.</summary>
	Plain,

	/// <summary>A layer drawn through a material: an item of its own, the node's values its per-instance uniforms.</summary>
	Material,

	/// <summary>A shadow or a glow: an item of its own, drawn by the engine's shadow.</summary>
	Shadow,

	/// <summary>A fill or a picture laid on otherwise than by mixing: a run of one way of blending.</summary>
	Blend,

	/// <summary>An effect of the atmosphere: an item of its own, drawn again each frame while it is seen.</summary>
	Effect,

	/// <summary>A mask: a picture drawn by its channels, tinted - an item of its own, its tints its per-instance uniforms.</summary>
	Mask,
}
