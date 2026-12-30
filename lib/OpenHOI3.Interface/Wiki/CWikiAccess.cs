using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Interface.Map;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Intelligence;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Revolts;
using OpenHOI3.Sim.Settings;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// Which day a reader playing a country sees each page of the Wiki at, under the game's rule on its intelligence
/// (<see cref="EWikiIntelRule"/>; <c>docs/mechanics/wiki.md</c>, section 10). A page of the reader's own country, of its
/// allies, of a country whose archives fell to its side, of a war that ended or of anything its side took part in is
/// live; a page of any other country, or of its units, commanders, battles and the rest, is that page's own revision as
/// of the day the reader knows the country to (<see cref="KnownDay"/>) - complete and exact for that day, never a figure
/// hidden or estimated. A page about several countries is seen at the day the best-known of them is known to, and a
/// page about the world at the latest day every country is (<see cref="WorldDay"/>). Made once for a record and an hour
/// and shared by every page, search and random article asked meanwhile (<see cref="CWiki.Access"/>): what it works out
/// is kept for the next asker.
/// </summary>
public sealed class CWikiAccess
{
	/// <summary>The lag of a country's records with no spy there: a year.</summary>
	public const int PublicLagDays = 365;

	/// <summary>The least lag, a spy factor of 1 (ten spies against no counter-intelligence).</summary>
	public const int LeastLagDays = 14;

	/// <summary>How fast the lag falls from <see cref="PublicLagDays"/> to <see cref="LeastLagDays"/> as the spy factor rises.</summary>
	public const double LagExponent = 1.6;

	/// <summary>A row of <c>intel_change</c>: the state of the reader's knowledge of a country from its day to the next row's.</summary>
	private readonly record struct IntelChange(int Day, int Spies, int Factor, bool Allied);

	private readonly Dictionary<string, bool> _allied = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, EWikiIntelSource?> _declassified = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, (int, EWikiIntelSource)> _known = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<CWikiAddress, CSeen> _seen = new();
	private readonly Dictionary<(string, int), (int, EWikiIntelSource)> _collected = new();
	private readonly Dictionary<int, bool> _participant = new();

	private Dictionary<string, List<IntelChange>>? _intelChanges;
	private HashSet<int>? _endedWars;
	private CSeen? _world;

	public CWikiAccess(CGameState state, CWikiRecord record, string player = "", bool endGame = false)
	{
		State = state;
		_given = record;
		Record = record.Past ? new CWikiRecord(state, record.Words) { Map = record.Map } : record;
		Player = string.IsNullOrWhiteSpace(player) ? "" : player.Trim().ToUpperInvariant();
		PlayerCountry = Player.Length > 0 ? state.Country(new CCountryTag(Player)) : null;
		EndGame = endGame;
		_madeAt = state.TotalHours;
		_rule = state.GamePlay.WikiIntel;
		_exact = CShownIntel.Exact(state);
	}

	/// <summary>The record this view was asked for, and the hour, rule and console flag it was made at (<see cref="Answers"/>).</summary>
	private readonly CWikiRecord _given;
	private readonly long _madeAt;
	private readonly EWikiIntelRule _rule;
	private readonly bool _exact;

	public CGameState State { get; }

	/// <summary>The record as it stands, which the days are worked out from.</summary>
	public CWikiRecord Record { get; }

	/// <summary>The normalized upper-case tag of the country played, or empty in observer mode.</summary>
	public string Player { get; }

	/// <summary>The country played, or null in observer mode or when the tag names no country.</summary>
	public CCountry? PlayerCountry { get; }

	/// <summary>Whether the Wiki is opened from the end-of-game screen, every page live.</summary>
	public bool EndGame { get; }

	/// <summary>
	/// Whether every page is live: fog of war off, no country played (a headless game), a game watched (<see cref="CShownIntel"/>), the end-of-game screen
	/// or the console's <c>debug spy</c>.
	/// </summary>
	public bool FullAccess => _rule == EWikiIntelRule.Open || PlayerCountry is null || EndGame || _exact;

	/// <summary>The rule in force for this view: fog of war off (<see cref="EWikiIntelRule.Open"/>) wherever every page is live.</summary>
	public EWikiIntelRule Rule => FullAccess ? EWikiIntelRule.Open : _rule;

	/// <summary>The game's day as this view reads it.</summary>
	public int Today => State.Date.DayNumber;

	/// <summary>What this view hangs on (<see cref="KeyOf"/>).</summary>
	public CWikiAccessKey Key => KeyOf(State, Player, EndGame);

	/// <summary>
	/// What a reader's view hangs on, read from a few of the game's figures and nothing of the record: where every page is
	/// live, the same key whatever happens; under a rule that restricts, the rule, the country played and the day - what
	/// the window keeps its pages by. A view made again within the day is no different but for what the hours moved, which
	/// the pages kept for the day leave until the next.
	/// </summary>
	public static CWikiAccessKey KeyOf(CGameState state, string player, bool endGame)
	{
		EWikiIntelRule rule = state.GamePlay.WikiIntel;
		string tag = string.IsNullOrWhiteSpace(player) ? "" : player.Trim().ToUpperInvariant();
		if (rule == EWikiIntelRule.Open || endGame || CShownIntel.Exact(state) || tag.Length == 0 || state.Country(new CCountryTag(tag)) is null)
		{
			return new CWikiAccessKey(EWikiIntelRule.Open, "", 0);
		}
		return new CWikiAccessKey(rule, tag, state.Date.DayNumber);
	}

	/// <summary>
	/// Whether this view still answers for <paramref name="record"/> as the game stands: the same record read, and the same
	/// hour, rule, country, end of game and console flag - what a view shared between pages (<see cref="CWiki.Access"/>) is
	/// made again for.
	/// </summary>
	public bool Answers(CGameState state, CWikiRecord record, string player, bool endGame) =>
		ReferenceEquals(State, state) && ReferenceEquals(_given, record) && State.TotalHours == _madeAt
		&& EndGame == endGame && _rule == state.GamePlay.WikiIntel && _exact == CShownIntel.Exact(state)
		&& Player == (string.IsNullOrWhiteSpace(player) ? "" : player.Trim().ToUpperInvariant());

	// ---- Countries ----------------------------------------------------------------------------------------------------

	/// <summary>
	/// Whether <paramref name="tag"/> shares its intelligence with <see cref="Player"/>: itself, the same faction, an
	/// alliance, a puppet or an overlord (<see cref="CProvinceIntel.SharesIntel"/>); always where every page is live.
	/// </summary>
	public bool IsAllied(string tag)
	{
		if (FullAccess)
		{
			return true;
		}
		if (string.IsNullOrWhiteSpace(tag))
		{
			return false;
		}
		string upper = tag.Trim().ToUpperInvariant();
		if (upper == Player)
		{
			return true;
		}
		if (_allied.TryGetValue(upper, out bool cached))
		{
			return cached;
		}
		bool allied = State.Country(new CCountryTag(upper)) is { } other && CProvinceIntel.SharesIntel(State, PlayerCountry!, other);
		_allied[upper] = allied;
		return allied;
	}

	/// <summary>
	/// Whether <paramref name="tag"/>'s archives fell to the reader's side: annexed and not given land since, or surrendered
	/// (<c>surrender</c>) to the reader or an ally (<see cref="OpenedBy"/>).
	/// </summary>
	public bool IsDeclassifiedCountry(string tag) => FullAccess || OpenedBy(tag) is not null;

	/// <summary>
	/// What opened <paramref name="tag"/>'s archives to the reader's side, as the record tells it: <see
	/// cref="EWikiIntelSource.Annexation"/> where it was annexed and given no land since, else <see
	/// cref="EWikiIntelSource.Surrender"/> where it surrendered to the reader or an ally; null where neither did.
	/// </summary>
	public EWikiIntelSource? OpenedBy(string tag)
	{
		if (FullAccess || string.IsNullOrWhiteSpace(tag))
		{
			return null;
		}
		string upper = tag.Trim().ToUpperInvariant();
		if (_declassified.TryGetValue(upper, out EWikiIntelSource? cached))
		{
			return cached;
		}
		EWikiIntelSource? result = ComputeOpenedBy(upper);
		_declassified[upper] = result;
		return result;
	}

	private EWikiIntelSource? ComputeOpenedBy(string upper)
	{
		CCountry? country = State.Country(new CCountryTag(upper));
		if (country is not null && CRebelFactions.IsRebels(country.Tag))
		{
			return null;
		}
		int code = Record.Record.Texts.Find(upper);
		if (code == 0)
		{
			return null;
		}
		CPlaythroughTable annexed = Record.Full("annexed");
		var annexRows = annexed.Where(CWikiRecord.C(annexed, "country"), code);
		if (annexRows.Count > 0 && (country is null || (CCountryLists.OwnedCount(State, country.Tag) == 0 && !country.InExile)))
		{
			long lastAnnex = annexed.Hours[annexRows[^1]];
			CPlaythroughTable owners = Record.Full("province_owner");
			int gained = owners.Where(CWikiRecord.C(owners, "to"), code).LastOrDefault(-1);
			if (gained < 0 || owners.Hours[gained] <= lastAnnex)
			{
				_openedDay[upper] = (int)(lastAnnex / CGameState.HoursPerDay);
				return EWikiIntelSource.Annexation;
			}
		}
		CPlaythroughTable surrender = Record.Full("surrender");
		int toCol = CWikiRecord.C(surrender, "to");
		foreach (int row in surrender.Where(CWikiRecord.C(surrender, "country"), code))
		{
			string victor = Record.Text(surrender[row, toCol]);
			if (victor.Length > 0 && IsAllied(victor))
			{
				_openedDay[upper] = (int)(surrender.Hours[row] / CGameState.HoursPerDay);
				return EWikiIntelSource.Surrender;
			}
		}
		return null;
	}

	/// <summary>
	/// The day a country that was annexed and has held land again since was given land again, or -1 for any other: until
	/// then its archives stood open (<see cref="OpenedBy"/>), and what the reader read in them it has read - the day it is
	/// known to does not go back for its being released (<see cref="KnownAt"/>).
	/// </summary>
	private int ReleasedDay(string upper)
	{
		if (_releasedDay.TryGetValue(upper, out int kept))
		{
			return kept;
		}
		int day = -1;
		int code = Record.Record.Texts.Find(upper);
		if (code != 0)
		{
			CPlaythroughTable annexed = Record.Full("annexed");
			var annexRows = annexed.Where(CWikiRecord.C(annexed, "country"), code);
			if (annexRows.Count > 0)
			{
				long lastAnnex = annexed.Hours[annexRows[^1]];
				CPlaythroughTable owners = Record.Full("province_owner");
				foreach (int row in owners.Where(CWikiRecord.C(owners, "to"), code))
				{
					if (owners.Hours[row] > lastAnnex)
					{
						day = (int)(owners.Hours[row] / CGameState.HoursPerDay);
						break;
					}
				}
			}
		}
		_releasedDay[upper] = day;
		return day;
	}

	private readonly Dictionary<string, int> _releasedDay = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>
	/// The last day, no later than <paramref name="asOfDay"/>, on which a country that surrendered stood open to the reader
	/// through the victor's sharing its intelligence - the reader and the victor allied on or after the day of the
	/// surrender, by the reader's <c>intel_change</c> rows for the victor - or -1 where there was none: an alliance with the
	/// victor ended, the day the loser is known to does not go back (<see cref="KnownAt"/>).
	/// </summary>
	private int SurrenderOpenUntil(string upper, int asOfDay)
	{
		int code = Record.Record.Texts.Find(upper);
		if (code == 0)
		{
			return -1;
		}
		int until = -1;
		CPlaythroughTable surrender = Record.Full("surrender");
		int toCol = CWikiRecord.C(surrender, "to");
		foreach (int row in surrender.Where(CWikiRecord.C(surrender, "country"), code))
		{
			int surrendered = (int)(surrender.Hours[row] / CGameState.HoursPerDay);
			string victor = Record.Text(surrender[row, toCol]);
			if (surrendered > asOfDay || victor.Length == 0 || IntelChanges().GetValueOrDefault(victor) is not { } changes)
			{
				continue;
			}
			for (int i = 0; i < changes.Count && changes[i].Day <= asOfDay; i++)
			{
				if (!changes[i].Allied)
				{
					continue;
				}
				int last = i + 1 < changes.Count && changes[i + 1].Day <= asOfDay ? changes[i + 1].Day - 1 : asOfDay;
				if (last >= surrendered && last >= changes[i].Day)
				{
					until = Math.Max(until, last);
				}
			}
		}
		return until;
	}

	/// <summary>Whether a country's pages are live to the reader: its own, an ally's, or one whose archives fell to its side.</summary>
	public bool IsLive(string tag) => FullAccess || IsAllied(tag) || IsDeclassifiedCountry(tag);

	/// <summary>
	/// The lag in days of a country's records for an espionage factor <paramref name="factor"/> (in <c>[0, 1]</c>, where
	/// <c>1.0</c> is ten spies against no counter-intelligence) and whether the reader holds less than one whole spy there:
	/// <see cref="PublicLagDays"/> with none or a factor of nought or below, else
	/// <c>round(14 + 351 × (1 − clamp(F, 0, 1))^1.6)</c>.
	/// </summary>
	public static int LagDays(double factor, bool hasNone)
	{
		if (hasNone || factor <= 0.0)
		{
			return PublicLagDays;
		}
		return (int)Math.Round(LeastLagDays + (PublicLagDays - LeastLagDays) * Math.Pow(1.0 - Math.Clamp(factor, 0.0, 1.0), LagExponent));
	}

	/// <summary>
	/// The reader's espionage factor towards <paramref name="tag"/> today (in <c>1.0</c> units, <c>EChoice.MinisterIntel</c>
	/// in it where the fix is on) and whether less than one whole spy is held there; <c>(1, false)</c> for a live country.
	/// </summary>
	public (double Factor, bool HasNone) LiveSpyFactor(string tag)
	{
		if (IsLive(tag))
		{
			return (1.0, false);
		}
		if (PlayerCountry is null || string.IsNullOrWhiteSpace(tag)
			|| State.Country(new CCountryTag(tag.Trim().ToUpperInvariant())) is not { } target)
		{
			return (0.0, true);
		}
		// As the record's rows count it (CPlaythroughIntel.Day): spies of a reader with no land or stockpile, or in a
		// country that neither holds land nor is in exile, give no row, so they give nothing today either. Counted
		// today alone, they would bring a day closer that fell back a year once they were gone.
		if (CCountryLists.OwnedCount(State, PlayerCountry.Tag) <= 0 || State.Stockpile(PlayerCountry) is null
			|| (CCountryLists.OwnedCount(State, target.Tag) <= 0 && !target.InExile))
		{
			return (0.0, true);
		}
		return (CCountryIntel.Factor(State, PlayerCountry, target) / 1000.0, CCountryIntel.HasNone(PlayerCountry, target));
	}

	/// <summary>
	/// The day the reader knows <paramref name="tag"/>'s records to: today for a live country; else the latest of a year
	/// back, today less the lag its spies give now, and each span of the reader's <c>intel_change</c> rows for it - its last
	/// day less the lag its spies gave, or the day itself where the two shared their intelligence. Never before the record's
	/// first day, whose world - the game's history - every reader knows. The rows are kept, so the day never goes back: a
	/// country known to a day stays known to it after the spies are lost or an alliance ends.
	/// </summary>
	public int KnownDay(string tag) => Known(tag).Day;

	/// <summary>Why the reader knows <paramref name="tag"/> to <see cref="KnownDay"/>: the term that won, or why it is live.</summary>
	public EWikiIntelSource KnownSource(string tag) => Known(tag).Source;

	private (int Day, EWikiIntelSource Source) Known(string tag)
	{
		if (string.IsNullOrWhiteSpace(tag) || IsLive(tag))
		{
			return (Today, LiveSource(tag));
		}
		string upper = tag.Trim().ToUpperInvariant();
		if (!_known.TryGetValue(upper, out (int, EWikiIntelSource) known))
		{
			_known[upper] = known = KnownAt(upper, Today);
		}
		return known;
	}

	/// <summary>Why a live country is live: the reader's own, diplomacy, or what opened its archives - an annexation or a surrender.</summary>
	private EWikiIntelSource LiveSource(string tag)
	{
		if (FullAccess || string.IsNullOrWhiteSpace(tag) || tag.Trim().ToUpperInvariant() == Player)
		{
			return EWikiIntelSource.Own;
		}
		return IsAllied(tag) ? EWikiIntelSource.Diplomacy : OpenedBy(tag) ?? EWikiIntelSource.Own;
	}

	/// <summary>
	/// The day the reader knew <paramref name="tag"/>'s records to as of <paramref name="asOfDay"/>: as <see cref="KnownDay"/>,
	/// the spies of a past day read from the <c>intel_change</c> rows alone.
	/// </summary>
	public int KnownDayAt(string tag, int asOfDay) => KnownAt(tag, asOfDay).Day;

	/// <summary>
	/// <see cref="KnownDayAt"/> and the term that gave it: a year back, or the record's first day where that is later,
	/// is <see cref="EWikiIntelSource.Time"/>; a span of spies, or the spies now, <see cref="EWikiIntelSource.Espionage"/>; a
	/// span of shared intelligence <see cref="EWikiIntelSource.Diplomacy"/>. A later term wins only where it gives a later
	/// day: time before espionage, an earlier span before a later one. Never later as the day asked for is later.
	/// </summary>
	public (int Day, EWikiIntelSource Source) KnownAt(string tag, int asOfDay)
	{
		int today = Today;
		asOfDay = Math.Min(asOfDay, today);
		if (string.IsNullOrWhiteSpace(tag))
		{
			return (asOfDay, EWikiIntelSource.Own);
		}
		string upper = tag.Trim().ToUpperInvariant();
		if (IsLive(upper))
		{
			return (asOfDay, LiveSource(upper));
		}
		int day = asOfDay - PublicLagDays;
		var source = EWikiIntelSource.Time;
		void Consider(int candidate, EWikiIntelSource why)
		{
			if (candidate > day)
			{
				(day, source) = (candidate, why);
			}
		}
		// Each row's state holds from its day to the day before its pair's next, or to the day asked for: the latest day of
		// it is the most it gave (intel_change, written at a day's turn where the state changed).
		List<IntelChange>? changes = IntelChanges().GetValueOrDefault(upper);
		if (changes is not null)
		{
			for (int i = 0; i < changes.Count && changes[i].Day <= asOfDay; i++)
			{
				IntelChange row = changes[i];
				int last = i + 1 < changes.Count && changes[i + 1].Day <= asOfDay ? changes[i + 1].Day - 1 : asOfDay;
				if (last < row.Day)
				{
					continue;
				}
				if (row.Allied)
				{
					Consider(last, EWikiIntelSource.Diplomacy);
				}
				else if (row.Spies >= 1000 && row.Factor > 0)
				{
					Consider(last - LagDays(row.Factor / 1000.0, hasNone: false), EWikiIntelSource.Espionage);
				}
			}
		}
		if (asOfDay >= today)
		{
			(double factor, bool none) = LiveSpyFactor(upper);
			Consider(today - LagDays(factor, none), EWikiIntelSource.Espionage);
		}
		// What stood open and is open no more, which no row of intel_change tells: a country annexed, its archives open to
		// all, and given land again - known to the day it was; and one that surrendered to a country the reader was allied
		// with then and is not now - known to the last day of that alliance. Without these the day went back.
		int released = ReleasedDay(upper);
		if (released >= 0 && released <= asOfDay)
		{
			Consider(released, EWikiIntelSource.Annexation);
		}
		int open = SurrenderOpenUntil(upper, asOfDay);
		if (open >= 0)
		{
			Consider(open, EWikiIntelSource.Surrender);
		}
		int began = BeganDay;
		if (day < Math.Min(began, asOfDay))
		{
			// Before the record's first day: its world every reader knows.
			(day, source) = (Math.Min(began, asOfDay), EWikiIntelSource.Time);
		}
		return (Math.Min(day, asOfDay), source);
	}

	/// <summary>
	/// The day the reader collected <paramref name="tag"/>'s revision of <paramref name="revision"/>: the first game day its
	/// <see cref="KnownDayAt"/> reached it, and the term that reached it - worked out from the rows and the lag, the day
	/// known to never falling as the day asked for moves on. Today where it was reached only today; today and the live source
	/// for a live country.
	/// </summary>
	public (int Day, EWikiIntelSource Source) Collected(string tag, int revision)
	{
		int today = Today;
		if (string.IsNullOrWhiteSpace(tag) || IsLive(tag) || KnownDay(tag) < revision)
		{
			return (today, Known(tag).Source);
		}
		// A day can be known no later than itself: the first that reaches it is the revision's own or after.
		int low = Math.Min(revision, today), high = today;
		while (low < high)
		{
			int middle = low + (high - low) / 2;
			if (KnownAt(tag, middle).Day >= revision)
			{
				high = middle;
			}
			else
			{
				low = middle + 1;
			}
		}
		return (low, KnownAt(tag, low).Source);
	}

	/// <summary>How many days behind today the reader knows <paramref name="tag"/>'s records: 0 for a live country.</summary>
	public int LagOf(string tag) => Today - KnownDay(tag);

	/// <summary>The record's first day: what every reader knows, the game's own history.</summary>
	public int BeganDay => (int)(Record.Began / CGameState.HoursPerDay);

	/// <summary>
	/// The day every country is known to: the earliest <see cref="KnownDay"/> of the countries holding land, in exile or
	/// named in the record, the rebels and a country with no government (<see cref="CWikiRanking.Ranked"/>) aside - what a
	/// page about the world is seen at. Today where all are live.
	/// </summary>
	public int WorldDay => World.Day == 0 ? Today : World.Day;

	/// <summary>The world's day as a page's (<see cref="WorldDay"/>), live where every country is, with the countries it is the earliest of.</summary>
	private CSeen World
	{
		get
		{
			if (_world is { } kept)
			{
				return kept;
			}
			var countries = new List<string>();
			if (!FullAccess)
			{
				foreach (CCountry country in State.Countries)
				{
					// A country with no government is no nation, and never holds the world's pages back (CWikiRanking).
					if (CRebelFactions.IsRebels(country.Tag)
						|| (CCountryLists.OwnedCount(State, country.Tag) <= 0 && !country.InExile)
						|| !CWikiRanking.Ranked(Record, country.Tag.Value))
					{
						continue;
					}
					countries.Add(country.Tag.Value);
				}
			}
			CSeen world = OfEvery(countries);
			_world = world;
			return world;
		}
	}

	/// <summary>
	/// The day a page about <paramref name="countries"/> - a battle, a war, an annexation - is seen at: the day the
	/// best-known of them is known to, the latest of their <see cref="KnownDay"/>s, as that country's own records tell
	/// what befell them all; or 0, live, where one of them is live.
	/// </summary>
	public int SeenDayOf(IEnumerable<string> countries) => Of(countries).Day;

	/// <summary>
	/// The day a page is seen at and the countries it is the day of - empty, and the day 0, for a page live: what the page's
	/// source and the day its revision was collected are worked out from (<see cref="SeenSource"/>). <paramref name="Best"/>
	/// where the day is the best-known country's (<see cref="Of"/>), not the day every one is known to (<see cref="OfEvery"/>).
	/// </summary>
	private readonly record struct CSeen(int Day, IReadOnlyList<string> Countries, bool Best = false, bool Shared = false);

	private static readonly CSeen Live = new(0, Array.Empty<string>());

	/// <summary>
	/// <see cref="SeenDayOf"/> with its countries: the latest of their days, live where one is live. <paramref name="shared"/>
	/// for a page of what befell several countries - a battle, a war, an encirclement: a country whose archives were opened
	/// by its end counts there only to the day they were opened (<see cref="SharedDay"/>), so that a war still fought is not
	/// live to everyone for one member annexed. <paramref name="noneIsWorld"/> for a subject of some country's that names
	/// none - a sea zone, which nobody owns, a unit whose owner the record lost: seen at the world's day, where no country
	/// named was read as live and a sea zone's page told a neutral reader of yesterday's battles there.
	/// </summary>
	private CSeen Of(IEnumerable<string> countries, bool shared = false, bool noneIsWorld = false)
	{
		int day = -1;
		var named = new List<string>();
		foreach (string tag in countries)
		{
			if (tag.Length > 0)
			{
				named.Add(tag);
				day = Math.Max(day, shared ? SharedDay(tag) : KnownDay(tag));
			}
		}
		if (day < 0)
		{
			return noneIsWorld ? World : Live;
		}
		return day >= Today ? Live : new CSeen(day, named, Best: true, Shared: shared);
	}

	/// <summary>
	/// The day a country's records tell of what it shared with others - a battle, a war - to: its <see cref="KnownDay"/>,
	/// but for one whose archives its end opened (<see cref="OpenedBy"/>) and that is no ally the day they were opened, an
	/// annexation's or a surrender's - its own pages are live, and they tell nothing of a war fought on without it.
	/// </summary>
	private int SharedDay(string tag)
	{
		if (FullAccess || IsAllied(tag) || OpenedBy(tag) is null)
		{
			return KnownDay(tag);
		}
		return Math.Clamp(_openedDay.GetValueOrDefault(tag.Trim().ToUpperInvariant(), Today), BeganDay, Today);
	}

	/// <summary>The day each country's archives were opened, by its tag in upper case: its last annexation's, or its surrender's to the reader's side.</summary>
	private readonly Dictionary<string, int> _openedDay = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>
	/// The day every one of <paramref name="countries"/> is known to - the earliest of their <see cref="KnownDay"/>s - live
	/// where all are live: what a page about the world, and a comparison of two subjects, is seen at.
	/// </summary>
	private CSeen OfEvery(IEnumerable<string> countries)
	{
		int day = Today;
		var named = new List<string>();
		foreach (string tag in countries)
		{
			if (tag.Length > 0)
			{
				named.Add(tag);
				day = Math.Min(day, KnownDay(tag));
			}
		}
		return day >= Today ? Live : new CSeen(day, named);
	}

	/// <summary>
	/// Why the reader's latest revision of the page at <paramref name="address"/> is the one it is, and the day it collected
	/// it (<see cref="Collected(CWikiAddress, int)"/>). Null for a page live.
	/// </summary>
	public (int Day, EWikiIntelSource Source)? SeenSource(CWikiAddress address) => Collected(address, SeenDay(address));

	/// <summary>
	/// The day the reader collected the page at <paramref name="address"/>'s revision of <paramref name="revision"/>, and the
	/// term that released it. A page seen at its best-known country's day: the first of its countries to reach the revision
	/// (<see cref="Collected(string, int)"/>) - the better-known's where two reached it on one day. A page seen at the day
	/// every country is known to: the last of them to reach it - the earliest-known's on one day. Null for a page live.
	/// </summary>
	public (int Day, EWikiIntelSource Source)? Collected(CWikiAddress address, int revision)
	{
		CSeen seen = FullAccess ? Live : Seen(address.Present);
		if (seen.Day == 0)
		{
			return null;
		}
		if (seen.Best)
		{
			(int Day, EWikiIntelSource Source)? first = null;
			int best = int.MinValue, firstKnown = int.MinValue;
			string bestTag = "";
			foreach (string tag in seen.Countries)
			{
				// On a page of what several shared, a country its end opened counts to the day it was opened (SharedDay):
				// that is the day it gave what it gives, by what opened it.
				bool opened = seen.Shared && !IsAllied(tag) && OpenedBy(tag) is not null;
				int known = opened ? SharedDay(tag) : KnownDay(tag);
				if (known > best)
				{
					(best, bestTag) = (known, tag);
				}
				if (known < revision)
				{
					continue;
				}
				(int day, EWikiIntelSource source) = opened ? (known, OpenedBy(tag)!.Value) : CollectedOf(tag, revision);
				if (first is null || day < first.Value.Day || (day == first.Value.Day && known > firstKnown))
				{
					first = (day, source);
					firstKnown = known;
				}
			}
			// None reached it: a revision later than the page's day, not reached yet - its best-known country's term, today.
			return first ?? CollectedOf(bestTag, revision);
		}
		(int Day, EWikiIntelSource Source)? last = null;
		int bound = int.MaxValue;
		foreach (string tag in seen.Countries)
		{
			(int day, EWikiIntelSource source) = CollectedOf(tag, revision);
			int known = KnownDay(tag);
			if (last is null || day > last.Value.Day || (day == last.Value.Day && known < bound))
			{
				last = (day, source);
				bound = known;
			}
		}
		return last;
	}

	private (int Day, EWikiIntelSource Source) CollectedOf(string tag, int revision)
	{
		var key = (tag.Trim().ToUpperInvariant(), revision);
		if (!_collected.TryGetValue(key, out (int, EWikiIntelSource) kept))
		{
			_collected[key] = kept = Collected(tag, revision);
		}
		return kept;
	}

	/// <summary>The reader's <c>intel_change</c> rows, by the country they are about, in their order.</summary>
	private Dictionary<string, List<IntelChange>> IntelChanges()
	{
		if (_intelChanges is not null)
		{
			return _intelChanges;
		}
		var byTarget = new Dictionary<string, List<IntelChange>>(StringComparer.OrdinalIgnoreCase);
		if (Player.Length == 0 || Record.Record.TableNamed(CPlaythroughIntel.TableName) is not { } table)
		{
			return _intelChanges = byTarget;
		}
		int playerCode = Record.Record.Texts.Find(Player);
		if (playerCode == 0)
		{
			return _intelChanges = byTarget;
		}
		int targetCol = CWikiRecord.C(table, "target"), spiesCol = CWikiRecord.C(table, "spies"), factorCol = CWikiRecord.C(table, "factor"),
			alliedCol = CWikiRecord.C(table, "allied");
		foreach (int row in table.Where(CWikiRecord.C(table, "country"), playerCode))
		{
			string target = Record.Text(table[row, targetCol]);
			if (target.Length == 0)
			{
				continue;
			}
			if (!byTarget.TryGetValue(target, out List<IntelChange>? list))
			{
				byTarget[target] = list = new List<IntelChange>();
			}
			list.Add(new IntelChange((int)(table.Hours[row] / CGameState.HoursPerDay), table[row, spiesCol], table[row, factorCol], table[row, alliedCol] != 0));
		}
		return _intelChanges = byTarget;
	}

	// ---- Which day a page is seen at ----------------------------------------------------------------------------------

	/// <summary>
	/// The kinds about a country of the reader's whose page reads that country's present as it stands and is not kept for
	/// a past day (<see cref="CWikiAsOf.Kept"/>): a country's order of battle, its commanders, its politicians, cabinets and
	/// offices. Not offered while the country is not live: no revision of them could be shown.
	/// </summary>
	public static bool PresentOnly(EWikiKind kind) => kind is EWikiKind.Oob or EWikiKind.Leaders or EWikiKind.Minister
		or EWikiKind.Cabinet or EWikiKind.Office;

	/// <summary>
	/// The kinds about the world rather than a subject - the lists, categories, years and days, the record book, the
	/// traits, events and decisions, politics and the lists of stories - seen at <see cref="WorldDay"/>. Not the main page,
	/// which is made today, each item on it at its own day (<see cref="CWikiMainSight"/>).
	/// </summary>
	public static bool AboutTheWorld(EWikiKind kind) => kind is EWikiKind.Countries or EWikiKind.Category
		or EWikiKind.List or EWikiKind.Lists or EWikiKind.Year or EWikiKind.Day or EWikiKind.Trait or EWikiKind.Traits
		or EWikiKind.Event or EWikiKind.Decision or EWikiKind.Decisions or EWikiKind.Records or EWikiKind.Shipwrecks
		or EWikiKind.Topic or EWikiKind.Stories;

	/// <summary>
	/// The day the reader sees the page at <paramref name="address"/> at, or 0 where it is live - the one place the rule's
	/// day for a page is worked out. A page's subject gives its countries and whether the reader's side took part in it:
	/// <list type="bullet">
	/// <item>a country, its order of battle, commanders, memorial, newspaper, politicians and offices: that country;</item>
	/// <item>a unit or a ship: its owner; a commander: his country; a province: its owner, live where the reader's side
	/// owns or holds it;</item>
	/// <item>a battle, an encirclement, a campaign, a war, its memorial and its list of battles: every country of every
	/// side - live where the reader or an ally fought in it, or where its war ended;</item>
	/// <item>a story or a comparison of two subjects: each of its subjects;</item>
	/// <item>a page about the world: every country (<see cref="WorldDay"/>) - but the main page, made today, each item on
	/// it at its own day (<see cref="CWikiMainSight"/>);</item>
	/// <item>search, the player's notes, the mods' pages and the briefing: live, each listing what the reader may open.</item>
	/// </list>
	/// A page about several countries - a battle, a war, a province held by another, a story - is seen at the day its
	/// best-known country is known to, live where one is live; a page about the world, and a comparison of two subjects, at
	/// the day every one is known to. A day before the record began is its first.
	/// </summary>
	public int SeenDay(CWikiAddress address)
	{
		if (FullAccess)
		{
			return 0;
		}
		return Seen(address.Present).Day;
	}

	private CSeen Seen(CWikiAddress address)
	{
		if (FullAccess)
		{
			return Live;
		}
		if (!_seen.TryGetValue(address, out CSeen kept))
		{
			_seen[address] = kept = ComputeSeen(address);
		}
		return kept;
	}

	private CSeen ComputeSeen(CWikiAddress address)
	{
		bool number = int.TryParse(address.Id, NumberStyles.None, CultureInfo.InvariantCulture, out int id);
		string upper = address.Id.Trim().ToUpperInvariant();
		switch (address.Kind)
		{
			case EWikiKind.Redirect:
				return address.Redirected() is { } redirect ? Seen(redirect.Target.Present) : Live;
			case EWikiKind.Country:
			case EWikiKind.Leaders:
			case EWikiKind.Memorial:
				return Of(new[] { upper });
			case EWikiKind.Oob:
			{
				(string tag, _) = CWikiQuery.Split(address.Id);
				return Of(new[] { tag.Trim().ToUpperInvariant() });
			}
			case EWikiKind.Paper:
			{
				int slash = address.Id.IndexOf('/');
				return Of(new[] { (slash < 0 ? address.Id : address.Id[..slash]).Trim().ToUpperInvariant() });
			}
			case EWikiKind.Minister:
			case EWikiKind.Cabinet:
			case EWikiKind.Office:
			{
				int dash = address.Id.IndexOf('-');
				return dash > 0 ? Of(new[] { address.Id[..dash].Trim().ToUpperInvariant() }) : Live;
			}
			// A unit, ship or commander whose country the record does not tell, and a province nobody owns or holds - a sea
			// zone, whose page lists every battle fought in it - is no one's to be live by: the world's day.
			case EWikiKind.Unit:
				return number ? Of(new[] { UnitOwner(id) }, noneIsWorld: true) : Live;
			case EWikiKind.Ship:
				return number ? Of(new[] { ShipOwner(id) }, noneIsWorld: true) : Live;
			case EWikiKind.Leader:
				return number ? Of(new[] { CWikiAsOf.LeaderCountry(Record, id) }, noneIsWorld: true) : Live;
			case EWikiKind.Province:
			{
				if (!number || id <= 0 || id >= State.Provinces.Count)
				{
					return Live;
				}
				var province = State.Province(id);
				string owner = province.Owner?.Value ?? "", controller = province.Controller?.Value ?? "";
				return (owner.Length > 0 && IsLive(owner)) || (controller.Length > 0 && IsLive(controller)) ? Live
					: Of(new[] { owner, controller }, noneIsWorld: true);
			}
			case EWikiKind.Battle:
				return number && Record.IsEngagement(id) ? SeenOfBattles(new[] { Record.BattleOf(id) }) : Live;
			case EWikiKind.Campaign:
				if (number && Record.CampaignAt(id) is { } campaign)
				{
					return IsWarEnded(campaign.War) ? Live : SeenOfBattles(campaign.AllBattles);
				}
				return number && CWikiFormerCampaigns.WarOf(Record, id) is > 0 and int formerWar ? SeenOfWar(formerWar) : Live;
			case EWikiKind.War:
			case EWikiKind.Wall:
				return number ? SeenOfWar(id) : Live;
			case EWikiKind.Battles:
				if (address.Id.StartsWith("war-", StringComparison.Ordinal) && int.TryParse(address.Id[4..], out int war))
				{
					return SeenOfWar(war);
				}
				if (address.Id.StartsWith("campaign-", StringComparison.Ordinal) && int.TryParse(address.Id[9..], out int listed))
				{
					return Seen(new CWikiAddress(EWikiKind.Campaign, listed.ToString(CultureInfo.InvariantCulture)));
				}
				return World;
			case EWikiKind.Pocket:
				return number ? SeenOfPocket(id) : Live;
			case EWikiKind.Story:
				return Record.Stories.Story(address.Id) is { } story ? SeenOfSubjects(story.Subjects, best: true) : Live;
			case EWikiKind.Versus:
				return CWikiVersusPage.Parse(address.Id) is (char kind, string one, string other)
					? SeenOfSubjects(new[] { kind switch { 'C' => EWikiKind.Country, 'L' => EWikiKind.Leader, _ => EWikiKind.Unit } }
						.SelectMany(k => new[] { new CWikiAddress(k, one), new CWikiAddress(k, other) }), best: false)
					: Live;
			case EWikiKind.History:
				return CWikiHistoryPage.Subject(address.Id) is { } subject ? Seen(subject.Present) : Live;
			// The categories of the player's own notes are the player's, not the world's: live, with no line of what our
			// intelligence has of them.
			case EWikiKind.Category when string.Equals(address.Id, CWikiNotes.CategoryKey, StringComparison.OrdinalIgnoreCase)
				|| CWikiNotes.PlayerCategoryName(address) is not null:
				return Live;
			default:
				return AboutTheWorld(address.Kind) ? World : Live;
		}
	}

	/// <summary>
	/// The day the reader sees unit <paramref name="unit"/>'s page at, as <see cref="SeenDay"/> gives it for
	/// <c>wiki://unit/N</c> - its owner's day - kept by the number: what the main page asks of every unit the record made.
	/// </summary>
	public int SeenDayOfUnit(int unit)
	{
		if (FullAccess)
		{
			return 0;
		}
		if (_unitSeen.TryGetValue(unit, out int kept))
		{
			return kept;
		}
		int day = SeenDayOf(new[] { UnitOwner(unit) });
		_unitSeen[unit] = day;
		return day;
	}

	private readonly Dictionary<int, int> _unitSeen = new();

	/// <summary>
	/// The day of something that befell several countries - an annexation, its country and the one that took it: live where
	/// the reader or an ally is one of them, as a battle it fought is, else the latest of their days (<see cref="SeenDayOf"/>).
	/// </summary>
	public int SeenDayOfParties(IReadOnlyCollection<string> countries) =>
		FullAccess || countries.Any(c => c.Length > 0 && IsAllied(c)) ? 0 : SeenDayOf(countries);

	/// <summary>
	/// The record cut at a day's last hour, as a past page of the day reads it, made once for this view and kept with it:
	/// what the main page reads an item seen at that day from (<see cref="CWikiMainSight"/>).
	/// </summary>
	public CWikiRecord PastAt(int day)
	{
		if (!_pastAt.TryGetValue(day, out CWikiRecord? kept))
		{
			_pastAt[day] = kept = new CWikiRecord(State, Record.Words, CWikiAsOf.Hour(day)) { Map = Record.Map };
		}
		return kept;
	}

	private readonly Dictionary<int, CWikiRecord> _pastAt = new();

	/// <summary>
	/// The day of a page about several subjects. A story, <paramref name="best"/>: the latest of theirs, as a page about
	/// several countries is (<see cref="Of"/>), live where one is live. A comparison: the earliest, live where every one is -
	/// each side is a page of its own.
	/// </summary>
	private CSeen SeenOfSubjects(IEnumerable<CWikiAddress> subjects, bool best)
	{
		int day = 0;
		var countries = new List<string>();
		foreach (CWikiAddress subject in subjects)
		{
			if (subject.Kind == EWikiKind.Story)
			{
				continue;
			}
			CSeen its = Seen(subject.Present);
			if (its.Day > 0)
			{
				day = day == 0 ? its.Day : best ? Math.Max(day, its.Day) : Math.Min(day, its.Day);
				countries.AddRange(its.Countries);
			}
			else if (best)
			{
				return Live;
			}
		}
		return day == 0 ? Live : new CSeen(day, countries, best);
	}

	/// <summary>
	/// The day of a page about battles: live where the reader's side fought in any of them or its war ended, else the
	/// latest day of the countries of all their camps, live where one is live.
	/// </summary>
	private CSeen SeenOfBattles(IEnumerable<int> battles)
	{
		var countries = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (int battle in battles)
		{
			if (IsParticipant(battle) || IsWarEnded(Record.Eng(battle).War))
			{
				return Live;
			}
			countries.UnionWith(Record.CampCountries(battle, 1));
			countries.UnionWith(Record.CampCountries(battle, 2));
		}
		return Of(countries.OrderBy(c => c, StringComparer.Ordinal), shared: true, noneIsWorld: true);
	}

	/// <summary>
	/// The day of a war's pages: live where it ended or where the reader or an ally is or was on a side, else the latest
	/// day of every country the war's sides held.
	/// </summary>
	private CSeen SeenOfWar(int war)
	{
		if (war < 1 || war > State.Wars.Count || IsWarEnded(war))
		{
			return Live;
		}
		List<string> sides = WarCountries(war);
		return sides.Any(IsAllied) ? Live : Of(sides, shared: true, noneIsWorld: true);
	}

	/// <summary>Every country on a side of a war: the game's sides now, and every one the record told joining or leaving it.</summary>
	public List<string> WarCountries(int war)
	{
		var countries = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		if (war >= 1 && war <= State.Wars.Count)
		{
			countries.UnionWith(State.Wars[war - 1].Attackers.Select(t => t.Value));
			countries.UnionWith(State.Wars[war - 1].Defenders.Select(t => t.Value));
		}
		CPlaythroughTable sides = Record.Full("war_side");
		int country = CWikiRecord.C(sides, "country");
		foreach (int row in sides.Where(CWikiRecord.C(sides, "war"), war))
		{
			countries.Add(Record.Text(sides[row, country]));
		}
		countries.Remove("");
		return countries.OrderBy(c => c, StringComparer.Ordinal).ToList();
	}

	/// <summary>The day of an encirclement's page: live where the reader's side was trapped or closed it, or its war ended.</summary>
	private CSeen SeenOfPocket(int pocket)
	{
		CPlaythroughTable started = Record.Full("pocket_started");
		int row = started.Where(CWikiRecord.C(started, "pocket"), pocket).FirstOrDefault(-1);
		if (row < 0)
		{
			return Live;
		}
		string trapped = Record.Text(started[row, CWikiRecord.C(started, "country")]);
		string encircler = Record.Text(started[row, CWikiRecord.C(started, "encircler")]);
		if (IsAllied(trapped) || IsAllied(encircler) || IsWarEnded(started[row, CWikiRecord.C(started, "war")]))
		{
			return Live;
		}
		return Of(new[] { trapped, encircler }, shared: true, noneIsWorld: true);
	}

	/// <summary>Whether the reader or an ally fought in a camp of <paramref name="battle"/>.</summary>
	public bool IsParticipant(int battle)
	{
		if (FullAccess)
		{
			return true;
		}
		int b = Record.BattleOf(battle);
		if (_participant.TryGetValue(b, out bool kept))
		{
			return kept;
		}
		bool fought = Record.CampCountries(b, 1).Any(IsAllied) || Record.CampCountries(b, 2).Any(IsAllied);
		_participant[b] = fought;
		return fought;
	}

	/// <summary>Whether war number <paramref name="war"/> has ended in the record (<c>war_ended</c>): its archives open.</summary>
	public bool IsWarEnded(int war)
	{
		if (war <= 0)
		{
			return false;
		}
		if (_endedWars is null)
		{
			var ended = new HashSet<int>();
			CPlaythroughTable table = Record.Full("war_ended");
			int warCol = CWikiRecord.C(table, "war");
			for (int row = 0; row < table.Count; row++)
			{
				ended.Add(table[row, warCol]);
			}
			_endedWars = ended;
		}
		return _endedWars.Contains(war);
	}

	/// <summary>The current or last recorded owner of unit <paramref name="unitId"/>, or empty if unknown.</summary>
	public string UnitOwner(int unitId)
	{
		if (Record.LiveUnit(unitId) is { } live)
		{
			return live.Owner.Value;
		}
		CPlaythroughTable owners = Record.Full("unit_owner");
		int last = owners.Where(CWikiRecord.C(owners, "unit"), unitId).LastOrDefault(-1);
		if (last >= 0)
		{
			return Record.Text(owners[last, CWikiRecord.C(owners, "to")]);
		}
		CPlaythroughTable created = Record.Full("unit_created");
		int made = created.Where(CWikiRecord.C(created, "unit"), unitId).FirstOrDefault(-1);
		return made >= 0 ? Record.Text(created[made, CWikiRecord.C(created, "owner")]) : "";
	}

	/// <summary>The recorded owner of ship <paramref name="shipBrigadeId"/>: as it sank, else as it was built; empty if unknown.</summary>
	public string ShipOwner(int shipBrigadeId)
	{
		CPlaythroughTable sunk = Record.Full("ship_sunk");
		int sunkRow = sunk.Where(CWikiRecord.C(sunk, "brigade"), shipBrigadeId).FirstOrDefault(-1);
		if (sunkRow >= 0 && Record.Text(sunk[sunkRow, CWikiRecord.C(sunk, "owner")]) is { Length: > 0 } sunkOwner)
		{
			return sunkOwner;
		}
		CPlaythroughTable created = Record.Full("brigade_created");
		int made = created.Where(CWikiRecord.C(created, "brigade"), shipBrigadeId).LastOrDefault(-1);
		return made >= 0 ? Record.Text(created[made, CWikiRecord.C(created, "owner")]) : "";
	}

	// ---- Whether a page is there to open ------------------------------------------------------------------------------

	/// <summary>
	/// The first hour the record holds <paramref name="address"/>'s subject at - a battle's first engagement, a campaign's
	/// first battle, a war's start, a unit's or a ship's making, an encirclement's forming, a story's hour, an event's
	/// first firing, a decision's first taking, a year's or a day's first hour - or -1 for a subject there from the start.
	/// </summary>
	public long FirstHour(CWikiAddress address)
	{
		address = address.Present;
		bool number = int.TryParse(address.Id, NumberStyles.None, CultureInfo.InvariantCulture, out int id);
		switch (address.Kind)
		{
			case EWikiKind.Redirect:
				return address.Redirected() is { } redirect ? FirstHour(redirect.Target) : -1;
			case EWikiKind.Battle:
				return number && Record.IsEngagement(id) ? BattleStart(Record.BattleOf(id)) : -1;
			case EWikiKind.Campaign:
				if (number && Record.CampaignAt(id) is { } campaign)
				{
					return campaign.AllBattles.Select(BattleStart).DefaultIfEmpty(-1).Min();
				}
				return number && CWikiFormerCampaigns.WarOf(Record, id) is > 0 and int formerWar ? WarStart(formerWar) : -1;
			case EWikiKind.War:
			case EWikiKind.Wall:
				return number ? WarStart(id) : -1;
			case EWikiKind.Battles:
				if (address.Id.StartsWith("war-", StringComparison.Ordinal) && int.TryParse(address.Id[4..], out int war))
				{
					return WarStart(war);
				}
				return address.Id.StartsWith("campaign-", StringComparison.Ordinal) && int.TryParse(address.Id[9..], out int listed)
					? FirstHour(new CWikiAddress(EWikiKind.Campaign, listed.ToString(CultureInfo.InvariantCulture))) : -1;
			case EWikiKind.Unit:
				return number ? FirstRow("unit_created", "unit", id) : -1;
			case EWikiKind.Ship:
				return number ? FirstRow("brigade_created", "brigade", id) : -1;
			case EWikiKind.Pocket:
				return number ? FirstRow("pocket_started", "pocket", id) : -1;
			case EWikiKind.Story:
				return Record.Stories.Story(address.Id) is { } story ? story.Hour : -1;
			case EWikiKind.Event:
				return number && Record.EventFirings().TryGetValue(id, out var firings) && firings.Count > 0 ? firings.Min(f => f.Hour) : -1;
			case EWikiKind.Decision:
				return Record.DecisionTakings().TryGetValue(address.Id, out var takings) && takings.Count > 0 ? takings.Min(t => t.Hour) : -1;
			case EWikiKind.Year:
				return number ? CWikiRecord.HourOf(new CDate(id, 1, 1)) : -1;
			case EWikiKind.Day:
				return CWikiDayPage.DayOf(address.Id) is int day ? (long)day * CGameState.HoursPerDay : -1;
			default:
				return -1;
		}
	}

	private long BattleStart(int battle) => Record.EngagementsOf(battle).Min(n => Record.Eng(n).Start);

	private long WarStart(int war)
	{
		CPlaythroughTable started = Record.Full("war_started");
		int row = started.Where(CWikiRecord.C(started, "war"), war).FirstOrDefault(-1);
		if (row >= 0)
		{
			return started.Hours[row];
		}
		return war >= 1 && war <= State.Wars.Count && State.Wars[war - 1].Started != default ? CWikiRecord.HourOf(State.Wars[war - 1].Started) : -1;
	}

	private long FirstRow(string table, string column, int key)
	{
		CPlaythroughTable t = Record.Full(table);
		int row = t.Where(CWikiRecord.C(t, column), key).FirstOrDefault(-1);
		return row >= 0 ? t.Hours[row] : -1;
	}

	/// <summary>
	/// The day <paramref name="address"/> is shown at: its own day where it asks for one no later than the reader's, else the
	/// reader's (<see cref="SeenDay"/>); 0 for the page as it stands.
	/// </summary>
	public int ShownDay(CWikiAddress address)
	{
		int seen = SeenDay(address);
		if (seen == 0)
		{
			return address.AsOfDay;
		}
		return address.AsOfDay > 0 ? Math.Min(address.AsOfDay, seen) : seen;
	}

	/// <summary>
	/// Whether the reader may open the page at <paramref name="address"/>: a page whose country is not live and that reads
	/// only the present (<see cref="PresentOnly"/>) is not offered, and a subject the record did not hold yet on the day
	/// the page would be shown at (<see cref="ShownDay"/>) has no page to open - what a link, a search's result, a
	/// category's member and a random article are each held to, so that none names a page the reader could not read.
	/// </summary>
	public bool Visible(CWikiAddress address)
	{
		if (FullAccess)
		{
			return true;
		}
		int day = ShownDay(address);
		if (day == 0)
		{
			return true;
		}
		if (PresentOnly(address.Present.Kind) && SeenDay(address) > 0)
		{
			return false;
		}
		long first = FirstHour(address);
		return first < 0 || first <= CWikiAsOf.Hour(day);
	}
}
