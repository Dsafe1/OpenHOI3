using System;
using System.Globalization;
using OpenHOI3.Sim.Notes;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The notes on a campaign's page from before campaigns were grouped by place (<c>docs/mechanics/wiki.md</c>, section
/// 8): a campaign's id was then the number of its first battle as the old grouping had it, and many such battles are now
/// in a campaign that opened before them. Its address opens the page of the campaign that holds that battle now
/// (<see cref="CWikiRecord.CampaignAt"/>), and a note kept under it - the page's or its list of battles' - is moved to
/// that campaign's, after any note of its own, as a siege's notes went to its pocket. A battle in no listed campaign
/// keeps its notes where they are, its campaign perhaps listed as it grows; one that is still a campaign's id is left.
/// </summary>
public static class CWikiFormerCampaigns
{
	private const string Page = "wiki://campaign/", List = "wiki://battles/campaign-";

	/// <summary>
	/// The notes kept under a campaign's former id moved to the campaign that holds its battle now, from the record as it
	/// stands - never as of a past day, whose campaigns are still growing. How many were moved.
	/// </summary>
	public static int MoveNotes(CWikiRecord r)
	{
		if (r.Past)
		{
			return 0;
		}
		CPlayerNotes notes = r.State.Notes;
		int moved = 0;
		foreach (CPlayerNote note in notes.All())
		{
			if (note.Article)
			{
				continue;
			}
			string prefix = note.Page.StartsWith(Page, StringComparison.OrdinalIgnoreCase) ? Page
				: note.Page.StartsWith(List, StringComparison.OrdinalIgnoreCase) ? List : "";
			if (prefix.Length == 0 || !int.TryParse(note.Page[prefix.Length..], NumberStyles.None, CultureInfo.InvariantCulture, out int id)
				|| r.Campaign(id) is not null || r.CampaignAt(id) is not { } now)
			{
				continue;
			}
			if (notes.Move(note.Page, prefix + now.Id.ToString(CultureInfo.InvariantCulture)))
			{
				moved++;
			}
		}
		return moved;
	}
}
