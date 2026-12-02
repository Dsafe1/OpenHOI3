using System;
using Godot;
using OpenHOI3.Interface.Wiki;

namespace OpenHOI3.Screens;

/// <summary>
/// What an Alt and a click on an element of the game's screens opens in the Wiki (<c>docs/mechanics/wiki.md</c>, section
/// 1): a screen marks an element - a row, a portrait, a flag, a whole window - with how to make the page's address from
/// what it holds, and the session asks the element under the pointer, and each above it in turn, for the first mark. The
/// mark is kept on the node, so it goes with it; it is asked only as the click is taken, while no hours run. A game with
/// no Wiki - a faithful one - never asks, and an Alt and a click there is the click it always was.
/// </summary>
public static class CWikiClicks
{
	private static readonly StringName Key = "openhoi_wiki";

	/// <summary>Marks an element with the page an Alt and a click on it opens, asked as it is clicked; null is none.</summary>
	public static void Mark(Control? element, Func<CWikiAddress?> page)
	{
		element?.SetMeta(Key, Callable.From(() => page()?.ToString() ?? ""));
	}

	/// <summary>The page of the first marked element from this one up, or null where none is marked or has a page now.</summary>
	public static CWikiAddress? At(Control? element)
	{
		for (Node? node = element; node is not null; node = node.GetParent())
		{
			if (node.HasMeta(Key) && node.GetMeta(Key).AsCallable().Call().AsString() is { Length: > 0 } address)
			{
				return CWikiAddress.Parse(address);
			}
		}
		return null;
	}
}
