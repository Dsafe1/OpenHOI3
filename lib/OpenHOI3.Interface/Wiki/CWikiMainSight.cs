using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// What the main page may tell a reader the Wiki's fog of war restricts (<c>docs/mechanics/wiki.md</c>, section 10), item
/// by item: the page is made as of its own day - today, or the past day its address asks for - and each item on it, a
/// battle, a war, a unit, a commander, an encirclement, a story, a country's industry, is told as of the day its own page
/// is seen at (<see cref="CWikiAccess.SeenDay"/>), from the record cut there, or left off where its subject was not yet
/// held on that day. Open - every page live - it tells everything as the record it is made from stands, and the page is
/// what it was before the rule.
/// </summary>
public sealed class CWikiMainSight
{
	private readonly CWikiRecord _r;
	private readonly CWikiAccess? _access;

	/// <summary>The day the page is made as of: a subject seen at it or later is told as that record stands.</summary>
	private readonly int _cap;

	private CWikiMainSight(CWikiRecord r, CWikiAccess? access)
	{
		_r = r;
		_access = access is { FullAccess: false } ? access : null;
		_cap = (int)(r.Now / OpenHOI3.Sim.CGameState.HoursPerDay);
	}

	/// <summary>Every item as <paramref name="r"/> stands: the main page as without the rule.</summary>
	public static CWikiMainSight Open(CWikiRecord r) => new(r, null);

	/// <summary>The main page of <paramref name="r"/> for the reader of <paramref name="access"/>: open where every page is live to it.</summary>
	public static CWikiMainSight For(CWikiRecord r, CWikiAccess access) => new(r, access);

	/// <summary>Whether the reader is restricted: an item may be told as of an earlier day, or left off.</summary>
	public bool Restricted => _access is not null;

	/// <summary>
	/// The day an item about <paramref name="subject"/> is told as of: 0 where it is told as the page's record stands - a
	/// subject live to the reader, or one seen at the page's own day or later - else the day its page is seen at.
	/// </summary>
	public int Day(CWikiAddress subject) => Capped(_access?.SeenDay(subject) ?? 0);

	/// <summary><see cref="Day"/> of unit <paramref name="unit"/>, kept by its number.</summary>
	public int UnitDay(int unit) => Capped(_access?.SeenDayOfUnit(unit) ?? 0);

	/// <summary><see cref="Day"/> of something that befell several countries (<see cref="CWikiAccess.SeenDayOfParties"/>).</summary>
	public int PartiesDay(IReadOnlyCollection<string> countries) => Capped(_access?.SeenDayOfParties(countries) ?? 0);

	private int Capped(int seen) => seen == 0 || seen >= _cap ? 0 : seen;

	/// <summary>The last hour a day of <see cref="Day"/> holds: the day's last, or the page's record's own hour for 0.</summary>
	public long Hour(int day) => day == 0 ? _r.Now : CWikiAsOf.Hour(day);

	/// <summary>The hour an item about <paramref name="subject"/> is told as of.</summary>
	public long Hour(CWikiAddress subject) => Hour(Day(subject));

	/// <summary>The hour an item about unit <paramref name="unit"/> is told as of.</summary>
	public long UnitHour(int unit) => Hour(UnitDay(unit));

	/// <summary>
	/// Whether the reader may know <paramref name="subject"/> at the day it is told as of: its first hour no later than that
	/// day's last (<see cref="CWikiAccess.FirstHour"/>). Always, open.
	/// </summary>
	public bool Knows(CWikiAddress subject)
	{
		if (_access is null)
		{
			return true;
		}
		long first = _access.FirstHour(subject);
		return first < 0 || first <= Hour(subject);
	}

	/// <summary>The record an item told as of <paramref name="day"/> is read from: the page's own for 0, else the record cut at that day.</summary>
	public CWikiRecord At(int day) => day == 0 || _access is null ? _r : _access.PastAt(day);

	/// <summary>The record an item about <paramref name="subject"/> is read from.</summary>
	public CWikiRecord At(CWikiAddress subject) => At(Day(subject));

	/// <summary>
	/// Whether a story of the page's record is told on the main page: always, open; restricted, where the story's own page
	/// is live, by the rule of a page of several subjects (<see cref="CWikiAccess.SeenDay"/>): one of its subjects - or the
	/// page it leads to in its stead, an encirclement's or a siege's - is told as the record stands (<see cref="Day"/> 0),
	/// the reader's own or an ally's, or a battle or a pocket its side took part in. So the reader's own battle that names
	/// the enemy's commander is told. A story with no such subject is foreign, and left off - its revision of its
	/// best-known subject's day would be the stories sifted again at that day, a second and a half each on a long game -
	/// and so is one that names no subject.
	/// </summary>
	public bool Tells(Stories.CWikiStory story)
	{
		if (_access is null)
		{
			return true;
		}
		foreach (CWikiAddress subject in story.Link is { } link ? story.Subjects.Append(link) : story.Subjects)
		{
			if (subject.Kind != EWikiKind.Story && Day(subject) == 0)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>The address of a battle, an engagement's or its own.</summary>
	public static CWikiAddress Battle(int battle) => new(EWikiKind.Battle, battle.ToString(CultureInfo.InvariantCulture));

	public static CWikiAddress War(int war) => new(EWikiKind.War, war.ToString(CultureInfo.InvariantCulture));

	public static CWikiAddress Leader(int leader) => new(EWikiKind.Leader, leader.ToString(CultureInfo.InvariantCulture));

	public static CWikiAddress Pocket(int pocket) => new(EWikiKind.Pocket, pocket.ToString(CultureInfo.InvariantCulture));

	public static CWikiAddress Country(string tag) => new(EWikiKind.Country, tag);
}
