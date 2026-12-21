using System.Collections.Generic;

namespace OpenHOI3.Content.Ui.Shading;

/// <summary>
/// One of a node's own values a material's shader reads, and where it is packed: the instance uniform
/// <c>openhoi_node&lt;Slot&gt;</c>, from its component <see cref="Offset"/>, <see cref="Components"/> wide - so the engine
/// sets each node's values by these places and no name. <see cref="Param"/> is the file's parameter where the value is
/// one a layer or a state sets; otherwise <see cref="Name"/> is the engine's: <c>size</c>, <c>pixel</c>, <c>shape</c>
/// (each corner's cut in units, a round as minus its radius: upper left, upper right, lower right, lower left),
/// <c>seed</c>, a state, <c>changed</c>, <c>fill</c> (a fill layer's colour, white for a picture), <c>frame</c> (the
/// sprite's frame in its texture: origin and extent, nought to one) or <c>tint</c>. A slot of one colour alone is a
/// colour to the renderer (<see cref="Colour"/>).
/// </summary>
public sealed record CShadeInstanceValue(
	string Name,
	CShadeParam? Param,
	int Components,
	IReadOnlyList<double> Defaults,
	bool Colour,
	int Slot = -1,
	int Offset = 0);
