using System.Collections.Generic;

namespace OpenHOI3.Content.Saves;

/// <summary>
/// The Wiki window's tabs as a save keeps them (<see cref="CSaveWikiTabs"/>): each tab in the bar's order, and which of
/// them is in front. Plain words the client hands the writer and takes from the loader; nothing of the game.
/// </summary>
public sealed record CSavedWikiTabs(IReadOnlyList<CSavedWikiTab> Tabs, int Front);
