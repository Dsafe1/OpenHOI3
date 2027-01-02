namespace OpenHOI3.Content.Frontend;

/// <summary>How a layer of the main menu's scene is laid over what is behind it (<c>docs/mechanics/frontendlook.md</c>, 4.2).</summary>
public enum EMenuLayerBlend
{
	/// <summary>Over it, by the layer's alpha.</summary>
	Mix,

	/// <summary>Its colour added, by its alpha.</summary>
	Add,

	/// <summary>One less the product of the two's complements: lightens, never past white.</summary>
	Screen,
}
