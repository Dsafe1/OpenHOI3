namespace OpenHOI3.Interface.Ui.Layout;

/// <summary>
/// How large a picture is (<c>docs/mechanics/uilanguage.md</c>, section 5): a sprite by the name the <c>.gfx</c> files give
/// it, or a file of the mod's, with its count of frames - a frame is the width over the count. The client answers from
/// the texture manager; the check from the pictures' headers.
/// </summary>
public interface IUiPictures
{
	/// <summary>The whole picture's size in pixels of its texture and its frames; false where there is none of that name.</summary>
	bool TryGet(string sprite, out double width, out double height, out int frames);

	/// <summary>The frame an element's own picture stands at (<c>source = own</c>), from one; one for any other.</summary>
	int FrameOf(string sprite) => 1;

	/// <summary>Whether a sprite is listed as a mask, drawn by its channels and tinted (section 8.5).</summary>
	bool IsMask(string sprite) => false;
}
