using Godot;
using ImGuiGodot;

namespace OpenHOI3.Screens;

/// <summary>
/// The typeface every Dear ImGui window of the client draws in - the mod's pages (<c>docs/mechanics/modwindows.md</c>),
/// the AI debugger (<c>docs/aidebug.md</c>) and OpenHOI3Pedia (<c>docs/mechanics/pedia.md</c>): one of the typefaces
/// shipped, as everything drawn is, the library's own default being a bitmap of a dozen pixels. Set once for the
/// program, by whichever window comes first.
/// </summary>
public static class CImGuiTypeface
{
	private const string TypefacePath = "res://fonts/LiberationSans-Regular.ttf";
	private const int TypefaceSize = 16;

	private static bool _set;

	public static void Ensure()
	{
		if (_set)
		{
			return;
		}
		_set = true;
		if (GD.Load<FontFile>(TypefacePath) is { } typeface)
		{
			ImGuiGD.ResetFonts();
			ImGuiGD.AddFont(typeface, TypefaceSize);
			ImGuiGD.RebuildFontAtlas();
		}
	}
}
