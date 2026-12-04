using Godot;
using OpenHOI3.Interface.Wiki.Maps;

namespace OpenHOI3.Screens;

/// <summary>
/// A moment of a Wiki map scene drawn off-screen at its block's size (<c>docs/mechanics/wiki.md</c>, section 5a): through
/// the map's own surface where the install has one (<see cref="CWikiMapMirror"/>), else by the flat shader over the province
/// ids (<see cref="CWikiMapCanvas"/>). Drawn again only when what it shows changes, and only when asked, so never while the
/// game runs hours.
/// </summary>
public interface IWikiMapPicture
{
	/// <summary>The part of the scene's view the picture shows, in the view's texels from its north-western corner.</summary>
	Rect2 Visible { get; }

	/// <summary>The frame it was last shown on, to let one not shown for a while go.</summary>
	ulong LastShown { get; set; }

	/// <summary>Whether it has been drawn once: before that its texture holds nothing.</summary>
	bool Drawn { get; }

	/// <summary>False where it cannot draw again - its map's surface given back - and is to be made anew.</summary>
	bool Alive { get; }

	Texture2D Texture { get; }

	/// <summary>Its off-screen view, which what is drawn over its land is drawn into with it (<see cref="CWikiMapOverlay"/>).</summary>
	Node Canvas { get; }

	/// <summary>Whether showing the moment in the mode at the size would draw it anew.</summary>
	bool Owes(CWikiMapMoment moment, EWikiMapMode mode, Vector2I size);

	/// <summary>Shows a moment of the scene in a mode at a size in screen pixels, drawn on the next frame where anything has changed.</summary>
	void Show(CWikiMapScene scene, CWikiMapMoment moment, EWikiMapMode mode, Vector2I size);

	/// <summary>
	/// Lets go what it drew with once its picture stands, keeping the picture: a view of the map's surface its meshes and
	/// materials; a flat one nothing. Drawing it again takes them again.
	/// </summary>
	void Strip();

	/// <summary>About how much memory it holds now, in bytes: what the renderer keeps pictures within (<c>wiki.md</c>, section 5a).</summary>
	long Bytes { get; }

	void Free();
}
