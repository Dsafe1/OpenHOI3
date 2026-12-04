using System.Collections.Concurrent;
using System.Linq;
using System.Runtime.CompilerServices;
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
	private sealed record CLife(long Formed, long Look, long Ended);

	private static readonly ConditionalWeakTable<CWikiRecord, ConcurrentDictionary<string, CLife>> Lives = new();

	/// <summary>The hour a country came into being in play (<see cref="CWikiRecord.Formed"/>); -1 for one there from the start.</summary>
	public static long Formed(CWikiRecord r, string tag) => Life(r, tag).Formed;

	/// <summary>
	/// The hour the record wrote what a country formed in play was formed with: the first day's look at or after its forming,
	/// the record setting a country's laws, posts and technologies beside the day before only as a day turns. -1 for one
	/// there from the start.
	/// </summary>
	public static long FormingLook(CWikiRecord r, string tag) => Life(r, tag).Look;

	/// <summary>
	/// The hour a country was annexed, as the record read tells it - its last annexation, where no land came to it after -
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

	/// <summary>Whether a span or term begins with its country: at the start, or at its forming in play.</summary>
	public static bool FromItsBeginning(CWikiRecord r, string tag, long from) => CWikiOffices.FromStart(r, from) || (Formed(r, tag) is long formed and >= 0 && from == formed);

	private static CLife Life(CWikiRecord r, string tag) => Lives.GetValue(r, _ => new ConcurrentDictionary<string, CLife>()).GetOrAdd(tag, t => Read(r, t));

	private static CLife Read(CWikiRecord r, string tag)
	{
		long formed = r.Formed(tag);
		long look = formed < 0 ? -1 : (formed + CGameState.HoursPerDay - 1) / CGameState.HoursPerDay * CGameState.HoursPerDay;
		int code = r.Record.Texts.Find(tag);
		long ended = -1;
		if (code != 0 && (r.Past || CCountryLists.OwnedCount(r.State, new CCountryTag(tag)) == 0))
		{
			CPlaythroughTable annexed = r.T("annexed"), owners = r.T("province_owner");
			int row = annexed.Where(CWikiRecord.C(annexed, "country"), code).LastOrDefault(-1);
			if (row >= 0)
			{
				long at = annexed.Hours[row];
				// Land that came to it after its annexation formed it again: it stands.
				bool again = owners.Where(CWikiRecord.C(owners, "to"), code, at + 1).Count > 0;
				ended = again ? -1 : at;
			}
		}
		return new CLife(formed, look, ended);
	}
}
