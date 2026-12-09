using System;
using System.Globalization;
using OpenHOI3.Sim.Notes;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A campaign's id from before campaigns were grouped by place (<c>docs/mechanics/wiki.md</c>, sections 3 and 8): the
/// number of its first battle as the old grouping had it, a battle many of which are now in a campaign that opened before
/// them, and some in none listed. Its address opens the page of the campaign that holds that battle now
/// (<see cref="CWikiRecord.CampaignAt"/>), else its war's (<see cref="WarOf"/>); and a note kept under it - the page's or
/// its list of battles' - is moved to that page's, after any note of its own, as a siege's notes went to its pocket. An id
/// that is a listed campaign's now is left as it is, and so is one of a campaign too small to list now that may yet be
/// listed (<see cref="CWikiRecord.MayYetBeListed"/>): a campaign that falls under the quarter of its war's battles as
/// another grows, and is listed again as it grows itself, keeps its notes throughout. Only a campaign that can take no
/// more battles is never listed again, and its notes go where its address leads.
/// </summary>
public static class CWikiFormerCampaigns
{
	private const string Page = "wiki://campaign/", List = "wiki://battles/campaign-";

	/// <summary>
	/// The war whose page a campaign's address opens where it names no campaign, nor a battle any listed campaign holds: the
	/// war of the battle of that number, begun as the record is read; 0 for none.
	/// </summary>
	public static int WarOf(CWikiRecord r, int id) => r.IsEngagement(id) && r.CampaignAt(id) is null && r.Eng(id).War is var war
		&& war >= 1 && war <= r.State.Wars.Count && CWikiAsOf.WarBegun(r, war) ? war : 0;

	/// <summary>
	/// The notes kept under a campaign's former id moved to the campaign that holds its battle now, else to its war's page,
	/// from the record as it stands - never as of a past day, whose campaigns are still growing. How many were moved.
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
			bool list = note.Page.StartsWith(List, StringComparison.OrdinalIgnoreCase);
			string prefix = list ? List : note.Page.StartsWith(Page, StringComparison.OrdinalIgnoreCase) ? Page : "";
			if (prefix.Length == 0 || !int.TryParse(note.Page[prefix.Length..], NumberStyles.None, CultureInfo.InvariantCulture, out int id)
				|| r.Campaign(id) is not null || r.MayYetBeListed(id))
			{
				continue;
			}
			string? to = r.CampaignAt(id) is { } now ? prefix + now.Id.ToString(CultureInfo.InvariantCulture)
				: WarOf(r, id) is > 0 and int war ? (list ? "wiki://battles/war-" : "wiki://war/") + war.ToString(CultureInfo.InvariantCulture)
				: null;
			if (to is not null && notes.Move(note.Page, to))
			{
				moved++;
			}
		}
		return moved;
	}
}
