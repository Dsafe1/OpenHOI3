using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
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
/// hidden or estimated. A page about several countries is seen at the latest day every one of them is known to, and a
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

	private readonly record struct IntelSnapshot(int Day, int Spies, int Factor, bool Allied);

	private readonly Dictionary<string, bool> _allied = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, bool> _declassified = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, int> _known = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<CWikiAddress, int> _seen = new();
	private readonly Dictionary<int, bool> _participant = new();

	private Dictionary<string, List<IntelSnapshot>>? _intelMonths;
	private HashSet<int>? _endedWars;
	private int? _worldDay;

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
		_spyCheat = state.SpyCheat;
	}

	/// <summary>The record this view was asked for, and the hour, rule and console flag it was made at (<see cref="Answers"/>).</summary>
	private readonly CWikiRecord _given;
	private readonly long _madeAt;
	private readonly EWikiIntelRule _rule;
	private readonly bool _spyCheat;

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
	/// Whether every page is live: fog of war off, no country played (an observer, a headless game), the end-of-game screen
	/// or the console's <c>debug spy</c>.
	/// </summary>
	public bool FullAccess => _rule == EWikiIntelRule.Open || PlayerCountry is null || EndGame || _spyCheat;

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
		if (rule == EWikiIntelRule.Open || endGame || state.SpyCheat || tag.Length == 0 || state.Country(new CCountryTag(tag)) is null)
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
		&& EndGame == endGame && _rule == state.GamePlay.WikiIntel && _spyCheat == state.SpyCheat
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
	/// (<c>surrender</c>) to the reader or an ally.
	/// </summary>
	public bool IsDeclassifiedCountry(string tag)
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
		if (_declassified.TryGetValue(upper, out bool cached))
		{
			return cached;
		}
		bool result = ComputeDeclassified(upper);
		_declassified[upper] = result;
		return result;
	}

	private bool ComputeDeclassified(string upper)
	{
		CCountry? country = State.Country(new CCountryTag(upper));
		if (country is not null && CRebelFactions.IsRebels(country.Tag))
		{
			return false;
		}
		int code = Record.Record.Texts.Find(upper);
		if (code == 0)
		{
			return false;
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
				return true;
			}
		}
		CPlaythroughTable surrender = Record.Full("surrender");
		int toCol = CWikiRecord.C(surrender, "to");
		foreach (int row in surrender.Where(CWikiRecord.C(surrender, "country"), code))
		{
			string victor = Record.Text(surrender[row, toCol]);
			if (victor.Length > 0 && IsAllied(victor))
			{
				return true;
			}
		}
		return false;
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
	/// The reader's espionage factor towards <paramref name="tag"/> today (in <c>1.0</c> units, <c>EFix.MinisterIntel</c>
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
		return (CCountryIntel.Factor(State, PlayerCountry, target) / 1000.0, CCountryIntel.HasNone(PlayerCountry, target));
	}

	/// <summary>
	/// The day the reader knows <paramref name="tag"/>'s records to: today for a live country; else the latest of today
	/// less the lag its spies give now, each month's <c>intel_month</c> row less the lag its spies gave then (the day itself
	/// for a month it was an ally), and a year back. Never before
	/// the record's first day, whose world - the game's history - every reader knows. The months are kept, so the day
	/// never goes back: a country known to a day stays known to it after the spies are lost or an alliance ends.
	/// </summary>
	public int KnownDay(string tag)
	{
		if (string.IsNullOrWhiteSpace(tag) || IsLive(tag))
		{
			return Today;
		}
		string upper = tag.Trim().ToUpperInvariant();
		if (_known.TryGetValue(upper, out int cached))
		{
			return cached;
		}
		int day = KnownDayAt(upper, Today);
		_known[upper] = day;
		return day;
	}

	/// <summary>
	/// The day the reader knew <paramref name="tag"/>'s records to as of <paramref name="asOfDay"/>: as <see cref="KnownDay"/>,
	/// the spies of a past day read from its months' <c>intel_month</c> rows alone.
	/// </summary>
	public int KnownDayAt(string tag, int asOfDay)
	{
		int today = Today;
		asOfDay = Math.Min(asOfDay, today);
		int began = BeganDay;
		if (string.IsNullOrWhiteSpace(tag))
		{
			return asOfDay;
		}
		string upper = tag.Trim().ToUpperInvariant();
		if (IsLive(upper))
		{
			return asOfDay;
		}
		int day = asOfDay - PublicLagDays;
		List<IntelSnapshot>? months = IntelMonths().GetValueOrDefault(upper);
		if (months is not null)
		{
			foreach (IntelSnapshot row in months)
			{
				if (row.Day > asOfDay)
				{
					break;
				}
				day = Math.Max(day, row.Allied ? row.Day : row.Day - LagDays(row.Factor / 1000.0, row.Spies < 1000));
			}
		}
		if (asOfDay >= today)
		{
			(double factor, bool none) = LiveSpyFactor(upper);
			day = Math.Max(day, today - LagDays(factor, none));
		}
		return Math.Clamp(day, Math.Min(began, asOfDay), asOfDay);
	}

	/// <summary>How many days behind today the reader knows <paramref name="tag"/>'s records: 0 for a live country.</summary>
	public int LagOf(string tag) => Today - KnownDay(tag);

	/// <summary>The record's first day: what every reader knows, the game's own history.</summary>
	public int BeganDay => (int)(Record.Began / CGameState.HoursPerDay);

	/// <summary>
	/// The day every country is known to: the earliest <see cref="KnownDay"/> of the countries holding land, in exile or
	/// named in the record, the rebels aside - what a page about the world is seen at. Today where all are live.
	/// </summary>
	public int WorldDay
	{
		get
		{
			if (_worldDay is { } kept)
			{
				return kept;
			}
			int day = Today;
			if (!FullAccess)
			{
				foreach (CCountry country in State.Countries)
				{
					if (CRebelFactions.IsRebels(country.Tag)
						|| (CCountryLists.OwnedCount(State, country.Tag) <= 0 && !country.InExile))
					{
						continue;
					}
					day = Math.Min(day, KnownDay(country.Tag.Value));
				}
			}
			_worldDay = day;
			return day;
		}
	}

	/// <summary>
	/// The day a page about <paramref name="countries"/> is seen at: the latest every one of them is known to - the
	/// earliest of their <see cref="KnownDay"/>s - or 0, live, where all are live.
	/// </summary>
	public int SeenDayOf(IEnumerable<string> countries)
	{
		int day = Today;
		foreach (string tag in countries)
		{
			if (tag.Length > 0)
			{
				day = Math.Min(day, KnownDay(tag));
			}
		}
		return day >= Today ? 0 : day;
	}

	private Dictionary<string, List<IntelSnapshot>> IntelMonths()
	{
		if (_intelMonths is not null)
		{
			return _intelMonths;
		}
		var byTarget = new Dictionary<string, List<IntelSnapshot>>(StringComparer.OrdinalIgnoreCase);
		if (Player.Length == 0 || Record.Record.TableNamed("intel_month") is not { } table)
		{
			return _intelMonths = byTarget;
		}
		int playerCode = Record.Record.Texts.Find(Player);
		if (playerCode == 0)
		{
			return _intelMonths = byTarget;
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
			if (!byTarget.TryGetValue(target, out List<IntelSnapshot>? list))
			{
				byTarget[target] = list = new List<IntelSnapshot>();
			}
			list.Add(new IntelSnapshot((int)(table.Hours[row] / CGameState.HoursPerDay), table[row, spiesCol], table[row, factorCol], table[row, alliedCol] != 0));
		}
		return _intelMonths = byTarget;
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
	/// A page about several countries is seen at the earliest of their days. A day before the record began is its first.
	/// </summary>
	public int SeenDay(CWikiAddress address)
	{
		if (FullAccess)
		{
			return 0;
		}
		address = address.Present;
		if (_seen.TryGetValue(address, out int kept))
		{
			return kept;
		}
		int day = ComputeSeenDay(address);
		_seen[address] = day;
		return day;
	}

	private int ComputeSeenDay(CWikiAddress address)
	{
		bool number = int.TryParse(address.Id, NumberStyles.None, CultureInfo.InvariantCulture, out int id);
		string upper = address.Id.Trim().ToUpperInvariant();
		switch (address.Kind)
		{
			case EWikiKind.Redirect:
				return address.Redirected() is { } redirect ? SeenDay(redirect.Target) : 0;
			case EWikiKind.Country:
			case EWikiKind.Leaders:
			case EWikiKind.Memorial:
				return SeenDayOf(new[] { upper });
			case EWikiKind.Oob:
			{
				(string tag, _) = CWikiQuery.Split(address.Id);
				return SeenDayOf(new[] { tag.Trim().ToUpperInvariant() });
			}
			case EWikiKind.Paper:
			{
				int slash = address.Id.IndexOf('/');
				return SeenDayOf(new[] { (slash < 0 ? address.Id : address.Id[..slash]).Trim().ToUpperInvariant() });
			}
			case EWikiKind.Minister:
			case EWikiKind.Cabinet:
			case EWikiKind.Office:
			{
				int dash = address.Id.IndexOf('-');
				return dash > 0 ? SeenDayOf(new[] { address.Id[..dash].Trim().ToUpperInvariant() }) : 0;
			}
			case EWikiKind.Unit:
				return number ? SeenDayOf(new[] { UnitOwner(id) }) : 0;
			case EWikiKind.Ship:
				return number ? SeenDayOf(new[] { ShipOwner(id) }) : 0;
			case EWikiKind.Leader:
				return number ? SeenDayOf(new[] { CWikiAsOf.LeaderCountry(Record, id) }) : 0;
			case EWikiKind.Province:
			{
				if (!number || id <= 0 || id >= State.Provinces.Count)
				{
					return 0;
				}
				var province = State.Province(id);
				string owner = province.Owner?.Value ?? "", controller = province.Controller?.Value ?? "";
				return (owner.Length > 0 && IsLive(owner)) || (controller.Length > 0 && IsLive(controller)) ? 0
					: SeenDayOf(new[] { owner, controller });
			}
			case EWikiKind.Battle:
				return number && Record.IsEngagement(id) ? SeenDayOfBattles(new[] { Record.BattleOf(id) }) : 0;
			case EWikiKind.Campaign:
				if (number && Record.CampaignAt(id) is { } campaign)
				{
					return IsWarEnded(campaign.War) ? 0 : SeenDayOfBattles(campaign.AllBattles);
				}
				return number && CWikiFormerCampaigns.WarOf(Record, id) is > 0 and int formerWar ? SeenDayOfWar(formerWar) : 0;
			case EWikiKind.War:
			case EWikiKind.Wall:
				return number ? SeenDayOfWar(id) : 0;
			case EWikiKind.Battles:
				if (address.Id.StartsWith("war-", StringComparison.Ordinal) && int.TryParse(address.Id[4..], out int war))
				{
					return SeenDayOfWar(war);
				}
				if (address.Id.StartsWith("campaign-", StringComparison.Ordinal) && int.TryParse(address.Id[9..], out int listed))
				{
					return SeenDay(new CWikiAddress(EWikiKind.Campaign, listed.ToString(CultureInfo.InvariantCulture)));
				}
				return WorldDay >= Today ? 0 : WorldDay;
			case EWikiKind.Pocket:
				return number ? SeenDayOfPocket(id) : 0;
			case EWikiKind.Story:
				return Record.Stories.Story(address.Id) is { } story ? SeenDayOfSubjects(story.Subjects) : 0;
			case EWikiKind.Versus:
				return CWikiVersusPage.Parse(address.Id) is (char kind, string one, string other)
					? SeenDayOfSubjects(new[] { kind switch { 'C' => EWikiKind.Country, 'L' => EWikiKind.Leader, _ => EWikiKind.Unit } }
						.SelectMany(k => new[] { new CWikiAddress(k, one), new CWikiAddress(k, other) }))
					: 0;
			case EWikiKind.History:
				return CWikiHistoryPage.Subject(address.Id) is { } subject ? SeenDay(subject) : 0;
			default:
				return AboutTheWorld(address.Kind) ? (WorldDay >= Today ? 0 : WorldDay) : 0;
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
	/// the reader or an ally is one of them, as a battle it fought is, else the earliest of their days.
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

	/// <summary>The day of a page about several subjects: the earliest of theirs, live where every one is.</summary>
	private int SeenDayOfSubjects(IEnumerable<CWikiAddress> subjects)
	{
		int day = 0;
		foreach (CWikiAddress subject in subjects)
		{
			if (subject.Kind == EWikiKind.Story)
			{
				continue;
			}
			int its = SeenDay(subject);
			if (its > 0)
			{
				day = day == 0 ? its : Math.Min(day, its);
			}
		}
		return day;
	}

	/// <summary>
	/// The day of a page about battles: live where the reader's side fought in any of them or its war ended, else the
	/// earliest day of the countries of all their camps.
	/// </summary>
	private int SeenDayOfBattles(IEnumerable<int> battles)
	{
		var countries = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (int battle in battles)
		{
			if (IsParticipant(battle) || IsWarEnded(Record.Eng(battle).War))
			{
				return 0;
			}
			countries.UnionWith(Record.CampCountries(battle, 1));
			countries.UnionWith(Record.CampCountries(battle, 2));
		}
		return SeenDayOf(countries);
	}

	/// <summary>
	/// The day of a war's pages: live where it ended or where the reader or an ally is or was on a side, else the earliest
	/// day of every country the war's sides held.
	/// </summary>
	private int SeenDayOfWar(int war)
	{
		if (war < 1 || war > State.Wars.Count || IsWarEnded(war))
		{
			return 0;
		}
		List<string> sides = WarCountries(war);
		return sides.Any(IsAllied) ? 0 : SeenDayOf(sides);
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
	private int SeenDayOfPocket(int pocket)
	{
		CPlaythroughTable started = Record.Full("pocket_started");
		int row = started.Where(CWikiRecord.C(started, "pocket"), pocket).FirstOrDefault(-1);
		if (row < 0)
		{
			return 0;
		}
		string trapped = Record.Text(started[row, CWikiRecord.C(started, "country")]);
		string encircler = Record.Text(started[row, CWikiRecord.C(started, "encircler")]);
		if (IsAllied(trapped) || IsAllied(encircler) || IsWarEnded(started[row, CWikiRecord.C(started, "war")]))
		{
			return 0;
		}
		return SeenDayOf(new[] { trapped, encircler });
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
