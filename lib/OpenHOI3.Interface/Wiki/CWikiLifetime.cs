using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A country's life as the record tells it (<c>docs/mechanics/wiki.md</c>, section 4, <i>A country's life</i>): from the
/// start, or its forming in play, to its annexation. What the record holds of a country outside it - the game goes on
/// choosing ministers and laws and researching for a country gone, and keeps the tag's own facts for one not formed yet -
/// is none of its history; and what a country formed in play was formed with is its starting state, not its acts.
/// Every page that tells a country's laws, posts or research asks here.
/// </summary>
public static class CWikiLifetime
{
	/// <summary>A country's life: formed (-1 from the start), the forming's look, annexed (-1 standing) and its <c>annexed</c> row.</summary>
	internal sealed record CLife(long Formed, long Look, long Ended, int EndRow);

	/// <summary>The hour a country came into being in play (<see cref="CWikiRecord.Formed"/>); -1 for one there from the start.</summary>
	public static long Formed(CWikiRecord r, string tag) => Life(r, tag).Formed;

	/// <summary>
	/// The hour the record wrote what a country formed in play was formed with: the first day's look after its forming, the
	/// record setting a country's laws, posts, technologies and capital beside the day before only as a day turns - and for
	/// a forming in a day's first hour, that hour's look only where it wrote the country's facts (<see cref="Look"/>). -1
	/// for one there from the start.
	/// </summary>
	public static long FormingLook(CWikiRecord r, string tag) => Life(r, tag).Look;

	/// <summary>
	/// The hour a country was annexed, as the record read tells it - its first annexation with no land coming to it after -
	/// or -1 while it stands.
	/// </summary>
	public static long Ended(CWikiRecord r, string tag) => Life(r, tag).Ended;

	/// <summary>Whether a country stood at an hour: formed by then, where it was formed in play, and not yet annexed.</summary>
	public static bool Stood(CWikiRecord r, string tag, long hour)
	{
		CLife life = Life(r, tag);
		return (life.Formed < 0 || hour >= life.Formed) && (life.Ended < 0 || hour < life.Ended);
	}

	/// <summary>
	/// Whether a row of a country's facts written at an hour - a law adopted, a post filled, a level researched - was its
	/// own act: made while it stood, and after what it was formed with was written.
	/// </summary>
	public static bool Own(CWikiRecord r, string tag, long hour)
	{
		CLife life = Life(r, tag);
		return (life.Formed < 0 || hour > life.Look) && (life.Ended < 0 || hour < life.Ended);
	}

	/// <summary>Whether a row of a country's facts written at an hour is what it was formed with: written by its forming's look.</summary>
	public static bool AtForming(CWikiRecord r, string tag, long hour)
	{
		CLife life = Life(r, tag);
		return life.Formed >= 0 && hour >= life.Formed && hour <= life.Look;
	}

	/// <summary>
	/// The <c>annexed</c> row of the record read that ended a country (<see cref="Ended"/>): its first annexation with no
	/// land coming to it after, or -1 while it stands.
	/// </summary>
	public static int EndRow(CWikiRecord r, string tag) => Life(r, tag).EndRow;

	private static CLife Life(CWikiRecord r, string tag) => r.Lives.GetOrAdd(tag, t => Read(r, t));

	/// <summary>The tables whose rows a forming's look writes for the country formed: its laws, posts, levels and capital.</summary>
	private static readonly string[] Facts = { "law", "minister", "technology", "capital_moved" };

	private static CLife Read(CWikiRecord r, string tag)
	{
		long formed = r.Formed(tag);
		int code = r.Record.Texts.Find(tag);
		long look = formed < 0 ? -1 : Look(r, code, formed);
		long ended = -1;
		int endRow = -1;
		if (code != 0 && (r.Past || CCountryLists.OwnedCount(r.State, new CCountryTag(tag)) == 0))
		{
			CPlaythroughTable annexed = r.T("annexed"), owners = r.T("province_owner");
			// Its first annexation after which no land came to it: one annexed again while it held nothing ended no more
			// than it was, and land that came after the last formed it again, so that it stands.
			int gained = owners.Where(CWikiRecord.C(owners, "to"), code).LastOrDefault(-1);
			long lastGain = gained >= 0 ? owners.Hours[gained] : long.MinValue;
			foreach (int row in annexed.Where(CWikiRecord.C(annexed, "country"), code))
			{
				if (annexed.Hours[row] >= lastGain)
				{
					ended = annexed.Hours[row];
					endRow = row;
					break;
				}
			}
		}
		return new CLife(formed, look, ended, endRow);
	}

	/// <summary>
	/// The look that wrote what a country formed at an hour was formed with: the next day's turn - and where it was formed
	/// in a day's first hour, that hour's own look where the record wrote the country's facts then, a forming inside the
	/// hour's passes; else the next day's, the forming made by a command drained after the look, as an event's answer is.
	/// </summary>
	private static long Look(CWikiRecord r, int code, long formed)
	{
		const long day = CGameState.HoursPerDay;
		if (formed % day != 0)
		{
			return (formed + day - 1) / day * day;
		}
		foreach (string name in Facts)
		{
			CPlaythroughTable t = r.Full(name);
			if (code != 0 && t.Where(CWikiRecord.C(t, "country"), code, formed, formed + 1).Count > 0)
			{
				return formed;
			}
		}
		return formed + day;
	}
}
