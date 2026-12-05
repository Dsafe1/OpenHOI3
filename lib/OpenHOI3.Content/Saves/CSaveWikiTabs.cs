using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Content.Clausewitz;

namespace OpenHOI3.Content.Saves;

/// <summary>
/// The Wiki window's open tabs in an enhanced save (<c>docs/mechanics/wiki.md</c>, section 5; <c>savegame.md</c>,
/// section 29): a block of ours at the top after the player's notes, <c>openhoi_wiki_tabs</c> - which tab is in front,
/// and a line a tab in the bar's order, its address, its title and how far down its page stood. The address and the
/// title are each a bare word of letters, as the notes' texts are, so that a search typed in any alphabet goes through
/// the save's Latin-1 untouched. None of it is the game's: the client hands the tabs to the writer and takes them from
/// the load's report, never from the state, so that a save with them and one without play on the same; a game sent to
/// another machine is written without them, and a replay does not read them. Written only where the client gives tabs,
/// in an enhanced game; a save without the block opens the Wiki with one tab at its main page.
/// <code>
/// openhoi_wiki_tabs={
///     front=1
///     t={ tZG9... tTWFp... 0 }
///     t={ tZG9... tQmF0... 1240 }
/// }
/// </code>
/// </summary>
public static class CSaveWikiTabs
{
	public const string Key = "openhoi_wiki_tabs";
	private const string FrontKey = "front";
	private const string TabKey = "t";

	public static void Write(CSaveTextWriter writer, Sim.CGameState state, CSavedWikiTabs? tabs)
	{
		if (!state.Rules.Enhanced || tabs is null || tabs.Tabs.Count == 0)
		{
			return;
		}
		writer.Begin(Key);
		writer.Int(FrontKey, System.Math.Clamp(tabs.Front, 0, tabs.Tabs.Count - 1));
		foreach (CSavedWikiTab tab in tabs.Tabs)
		{
			writer.Words(TabKey, new[]
			{
				CSaveNotes.Letters(tab.Address), CSaveNotes.Letters(tab.Title),
				System.Math.Max(0, tab.Scroll).ToString(CultureInfo.InvariantCulture),
			});
		}
		writer.End();
	}

	/// <summary>
	/// The block read back: a line that is no tab is reported and left out, and the tab in front held to those read. Null
	/// where no tab is read.
	/// </summary>
	public static CSavedWikiTabs? Read(ClausewitzNode node, CSaveReport report)
	{
		var tabs = new List<CSavedWikiTab>();
		int front = 0;
		foreach (ClausewitzNode child in node.Children)
		{
			if (child.Key == FrontKey && !child.IsBlock
				&& int.TryParse(child.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int read))
			{
				front = read;
				continue;
			}
			var w = child.Key == TabKey && child.IsBlock ? child.Children.Select(c => c.Value ?? "").ToList() : null;
			if (w is null || w.Count != 3 || CSaveNotes.Text(w[0]) is not { Length: > 0 } address || CSaveNotes.Text(w[1]) is not { } title
				|| !int.TryParse(w[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int scroll))
			{
				report.Unread(Key, child.Key ?? "");
				continue;
			}
			tabs.Add(new CSavedWikiTab(address, title, System.Math.Max(0, scroll)));
		}
		return tabs.Count == 0 ? null : new CSavedWikiTabs(tabs, System.Math.Clamp(front, 0, tabs.Count - 1));
	}
}
