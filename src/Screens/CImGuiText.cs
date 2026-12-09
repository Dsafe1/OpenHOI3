using System;
using System.Numerics;
using ImGuiNET;
using OpenHOI3.Content.Charsets;

namespace OpenHOI3.Screens;

/// <summary>
/// A text of the game's as a Dear ImGui window draws it - the Wiki, a mod's pages, the AI debugger
/// (<c>docs/mechanics/interface.md</c>, section 6, <i>Text of another character set</i>). The game holds its texts a
/// character a byte; in a game whose interface files declare its text Chinese, two bytes that are a GBK pair are read as
/// the one character, as the interface's own fonts read them (<c>CGuiFonts.Shown</c>), and each character read is noted
/// for the windows' atlas (<see cref="CImGuiWideGlyphs"/>). In any other game a text is drawn as it is held.
///
/// A text read is read once, before anything lays it out: what measures a text, breaks it into lines or counts places in
/// it does so among characters, never among bytes, which would part a character's two.
/// </summary>
public static class CImGuiText
{
	/// <summary>Whether the game's text is Chinese: said as the interface files are read (<c>CGuiContext.Load</c>).</summary>
	public static bool Chinese { get; private set; }

	/// <summary>Says whether the game whose interface was just read is a Chinese one.</summary>
	public static void UseChinese(bool chinese) => Chinese = chinese;

	/// <summary>A text as it is drawn, its characters noted for the atlas; itself in a game that is not Chinese.</summary>
	public static string Shown(string text)
	{
		if (!Chinese || string.IsNullOrEmpty(text))
		{
			return text;
		}
		string read = CGbkText.Decode(text);
		CImGuiWideGlyphs.Note(read);
		return read;
	}

	/// <summary>
	/// Notes the characters of a text the player typed - characters already - so that the atlas has them to draw.
	/// </summary>
	public static void Typed(string text)
	{
		if (Chinese && !string.IsNullOrEmpty(text))
		{
			CImGuiWideGlyphs.Note(text);
		}
	}

	/// <summary>
	/// A text made safe for the Dear ImGui calls that take a format in the C manner - <c>SetTooltip</c>, <c>TextWrapped</c>,
	/// <c>TextColored</c>, <c>TextDisabled</c> and their kin - each percent sign doubled. Unescaped, a percent sign begins
	/// a place to fill: "200% shows" asks for a string nobody passed, and the library reads one from wherever the stack
	/// points - an access violation that ends the process, not an exception anything can catch (the video dialog's zoom
	/// tooltip, 2026-12-09). Every text handed to one of those calls that is not a literal without a percent sign goes
	/// through this - most simply by calling the four below in their place; <c>TextUnformatted</c> needs none.
	/// </summary>
	public static string Plain(string text) => text.Replace("%", "%%");

	/// <summary><c>ImGui.SetTooltip</c> with the text drawn as it is (<see cref="Plain"/>).</summary>
	public static void SetTooltip(string text) => ImGui.SetTooltip(Plain(text));

	/// <summary><c>ImGui.TextWrapped</c> with the text drawn as it is (<see cref="Plain"/>).</summary>
	public static void TextWrapped(string text) => ImGui.TextWrapped(Plain(text));

	/// <summary><c>ImGui.TextColored</c> with the text drawn as it is (<see cref="Plain"/>).</summary>
	public static void TextColored(Vector4 colour, string text) => ImGui.TextColored(colour, Plain(text));

	/// <summary><c>ImGui.TextDisabled</c> with the text drawn as it is (<see cref="Plain"/>).</summary>
	public static void TextDisabled(string text) => ImGui.TextDisabled(Plain(text));

	/// <summary>The reading handed to the Wiki (<c>CWiki</c>): <see cref="Shown"/> in a Chinese game, none in any other.</summary>
	public static Func<string, string>? Reading => Chinese ? Shown : null;
}
