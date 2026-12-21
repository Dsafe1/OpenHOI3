using System;
using System.Collections.Generic;

namespace OpenHOI3.Interface.Messages;

/// <summary>
/// Where a message's popup stands, and how much of its text one that is kept on the screen shows. See
/// <c>docs/mechanics/messages.md</c>, section 4.
/// </summary>
public static class CPopupPlacement
{
	/// <summary>How many places the popups cascade over before the count goes back to nought.</summary>
	public const int Places = 11;

	/// <summary>How far right and down of its window's place a popup stands for each before it.</summary>
	public const float Step = 10f;

	/// <summary>How much further down every popup stands.</summary>
	public const float Down = 40f;

	/// <summary>How far inside the screen's size the original puts a coordinate whose window would cross the edge.</summary>
	public const float EdgeMargin = 10f;

	/// <summary>
	/// The line that stands for the lines of a popup's text left out, <c>$COUNT$</c> of them; the mod's. Where the
	/// localisation has none it is <see cref="NoWords"/>.
	/// </summary>
	public const string MoreKey = "OPENHOI_POPUP_MORE_LINES";

	/// <summary>What that line is where the localisation has none; in the popup's own colour, which its paper is made for.</summary>
	public const string NoWords = "...";

	/// <summary>
	/// A popup's corner: its window's place, 10 right and down for each popup before it and 40 down; then a coordinate
	/// whose window would cross the screen's right or bottom edge is set to the screen's size less 10 - which leaves
	/// nearly all of the window off the screen, its buttons still hearing their keys.
	/// </summary>
	/// <param name="count">How many places on the cascade has come, nought to ten.</param>
	/// <param name="onScreen">
	/// An enhanced game's fix: such a coordinate is moved back only as far as the window crosses the edge, and never
	/// off the left or the top.
	/// </param>
	public static (float X, float Y) Place(float x, float y, float width, float height, float screenWidth, float screenHeight,
		int count, bool onScreen = false)
	{
		x += Step * count;
		y += Step * count + Down;
		if (onScreen)
		{
			return (Math.Max(0f, Math.Min(x, screenWidth - width)), Math.Max(0f, Math.Min(y, screenHeight - height)));
		}
		if (x + width > screenWidth)
		{
			x = screenWidth - EdgeMargin;
		}
		if (y + height > screenHeight)
		{
			y = screenHeight - EdgeMargin;
		}
		return (x, y);
	}

	/// <summary>
	/// Where a popup's window stands across the screen before the cascade, by an enhanced game's option: nought at the
	/// left, and in the middle the half of what the screen is wider than the window; where the player chose nothing, its
	/// file's own place. The height is always the file's (<c>docs/mechanics/gameoptions.md</c>, section 5).
	/// </summary>
	public static float WindowX(OpenHOI3.Content.Settings.EEventWindowPlace place, float fileX, float width, float screenWidth)
	{
		return place switch
		{
			OpenHOI3.Content.Settings.EEventWindowPlace.Left => 0f,
			OpenHOI3.Content.Settings.EEventWindowPlace.Centre => MathF.Floor((screenWidth - width) / 2f),
			_ => fileX,
		};
	}

	/// <summary>
	/// How tall a popup kept on the screen may be: the screen's height less the margin above it and below.
	/// </summary>
	public static float TallestOnScreen(float screenHeight) => screenHeight - 2f * EdgeMargin;

	/// <summary>
	/// How many lines of a text box starting at <paramref name="top"/> a popup has room for, where the popup may be
	/// <paramref name="tallest"/> high and keeps <paramref name="below"/> under its last line for its buttons.
	/// </summary>
	public static int LinesThatFit(float top, float lineHeight, float border, float below, float tallest)
	{
		if (lineHeight <= 0f)
		{
			return int.MaxValue;
		}
		return Math.Max(0, (int)Math.Floor((tallest - below - top - 2f * border) / lineHeight));
	}

	/// <summary>
	/// A text's lines cut to those there is room for, the last of them the line that says how many are left out; the
	/// text as it is where all of it fits. With room for no line at all the answer is empty.
	/// </summary>
	/// <param name="more">The line for what is left out, its <c>$COUNT$</c> the number of lines.</param>
	/// <param name="linesInAll">
	/// How many lines the text has where <paramref name="lines"/> are not all of them - a text box reads its text for 55
	/// lines and drops the rest - so that the count is of what the text had and not of what the box kept.
	/// </param>
	public static string Cut(IReadOnlyList<string> lines, int room, string more, int linesInAll = 0)
	{
		if (lines.Count <= room)
		{
			return string.Join("\n", lines);
		}
		if (room <= 0)
		{
			return "";
		}
		var kept = new List<string>(room);
		for (int i = 0; i < room - 1; i++)
		{
			kept.Add(lines[i]);
		}
		int left = Math.Max(lines.Count, linesInAll) - (room - 1);
		kept.Add(Text.CTextTemplate.Fill(more, ("COUNT", left.ToString(System.Globalization.CultureInfo.InvariantCulture))));
		return string.Join("\n", kept);
	}
}
