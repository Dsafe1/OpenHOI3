using System.Collections.Generic;
using System.Numerics;

namespace OpenHOI3.Content.Frontend;

/// <summary>
/// A mod's view over part of a window, a <c>window_view</c> of <c>interface/openhoi/windows.txt</c>: the elements it names
/// drawn larger by <see cref="Scale"/> inside the rectangle <see cref="At"/> and <see cref="Size"/>, in the window's own
/// units, clipped to it and scrolled by the mouse - the technology screen's tree and its folders' pictures. See
/// <c>docs/mechanics/frontendlook.md</c>, section 8.1.
/// </summary>
public sealed record CWindowViewLook
{
	public const float DefaultScale = 1f;

	/// <summary>The window, by its name in the .gui files, whose elements the view takes.</summary>
	public string Window { get; init; } = "";

	public Vector2 At { get; init; } = Vector2.Zero;

	public Vector2 Size { get; init; } = Vector2.Zero;

	public float Scale { get; init; } = DefaultScale;

	/// <summary>
	/// The window's own elements the view takes, by name - a name ending in <c>*</c> takes every element whose name begins
	/// with what comes before it. An element keeps its place: what stood at <see cref="At"/> stands at the view's corner.
	/// </summary>
	public IReadOnlyList<string> Elements { get; init; } = new List<string>();

	/// <summary>
	/// How the view comes up and goes, where a screen shows and hides it as a whole - the technology screen's tree as a
	/// folder is opened from its home and left for it (<c>technologyhome</c>, frontendlook.md section 8.2): its zoom and
	/// fade, as a window's motion has them. None: at once.
	/// </summary>
	public CWindowMoveLook? In { get; init; }

	public CWindowMoveLook? Out { get; init; }

	/// <summary>Whether the view takes the element of that name.</summary>
	public bool Takes(string name)
	{
		foreach (string element in Elements)
		{
			if (element.EndsWith('*')
				? name.StartsWith(element[..^1], System.StringComparison.OrdinalIgnoreCase)
				: name.Equals(element, System.StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}
		return false;
	}
}
