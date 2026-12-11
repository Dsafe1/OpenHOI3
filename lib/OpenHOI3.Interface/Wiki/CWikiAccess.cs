using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Wiki.Notes;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Intelligence;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Revolts;
using OpenHOI3.Sim.Settings;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// What a reader playing a country may see of the Wiki under the game's intelligence rule (<see cref="EWikiIntelRule"/>):
/// full live records for the reader's own side, allies and captured archives; province and unit spotting from
/// <see cref="CProvinceIntel"/> and active <see cref="CIntelGrant"/> grants (lifted by <c>debug fow</c>); and for foreign
/// countries, live espionage estimates (<see cref="CEspionageEstimates"/>) alongside confirmed history lagged by
/// <see cref="CCountryIntel"/> and monotonic <c>intel_month</c> snapshots (lifted by <c>debug spy</c>, observer mode, or
/// the end-of-game screen).
/// </summary>
public sealed class CWikiAccess
{
	private readonly record struct IntelSnapshot(int Day, int Spies, int Factor, bool Allied);

	private readonly Dictionary<string, bool> _allied = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, bool> _declassified = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<int, bool> _participantBattles = new();
	private readonly Dictionary<int, EWikiBattleAccess> _battleAccess = new();
	private readonly Dictionary<int, bool> _unitKnown = new();
	private readonly Dictionary<int, bool> _shipKnown = new();
	private readonly Dictionary<string, int> _knownUpToToday = new(StringComparer.OrdinalIgnoreCase);

	private CWikiAccessKey? _key;
	private Dictionary<string, List<IntelSnapshot>>? _intelMonths;
	private HashSet<int>? _endedWars;
	private HashSet<int>? _foughtUnits;
	private Dictionary<int, CUnit>? _liveBrigadeUnits;

	public CWikiAccess(CGameState state, CWikiRecord record, string player = "", bool endGame = false)
	{
		State = state;
		Record = record.Past ? new CWikiRecord(state, record.Words) { Map = record.Map } : record;
		Player = string.IsNullOrWhiteSpace(player) ? "" : player.Trim().ToUpperInvariant();
		PlayerCountry = Player.Length > 0 ? state.Country(new CCountryTag(Player)) : null;
		EndGame = endGame;
	}

	/// <summary>An omniscient policy view with every restriction lifted.</summary>
	public static CWikiAccess Open(CGameState state, CWikiRecord record) => new(state, record, "", endGame: true);

	public CGameState State { get; }

	/// <summary>The full present playthrough record that horizons, battles and tables are read from.</summary>
	public CWikiRecord Record { get; }

	/// <summary>The normalized upper-case tag of the country played, or empty in observer mode.</summary>
	public string Player { get; }

	/// <summary>The country played, or null in observer mode or when the tag names no country.</summary>
	public CCountry? PlayerCountry { get; }

	/// <summary>Whether the Wiki is opened from the end-of-game screen, unlocking all records.</summary>
	public bool EndGame { get; }

	/// <summary>Whether the reader has unrestricted access to the entire playthrough record.</summary>
	public bool FullAccess => State.GamePlay.WikiIntel == EWikiIntelRule.Open || PlayerCountry is null || EndGame;

	/// <summary>The effective intelligence rule in force for this view.</summary>
	public EWikiIntelRule Rule => FullAccess ? EWikiIntelRule.Open : State.GamePlay.WikiIntel;

	/// <summary>A value-type cache key capturing everything that can alter visibility for this view.</summary>
	public CWikiAccessKey Key => _key ??= new CWikiAccessKey(
		Rule,
		Player,
		EndGame,
		State.FogOfWar,
		State.SpyCheat,
		State.Date.DayNumber,
		FullAccess ? 0L : ComputeIntelHash());

	// ---- Country access, horizons & espionage estimates ---------------------------------------------------------------

	/// <summary>
	/// Whether <paramref name="tag"/> shares live intelligence with <see cref="Player"/>: self, same faction, bilateral
	/// ally, puppet, or overlord (<see cref="CProvinceIntel.SharesIntel"/>); always true under <see cref="FullAccess"/>.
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
		bool allied = State.Country(new CCountryTag(upper)) is { } other
			&& CProvinceIntel.SharesIntel(State, PlayerCountry!, other);
		_allied[upper] = allied;
		return allied;
	}

	/// <summary>
	/// Whether <paramref name="tag"/>'s historical and live records have been captured / declassified: annexed with no
	/// subsequent restoration, or surrendered (<c>surrender</c>) to <see cref="Player"/> or an allied country.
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
		bool result = ComputeDeclassifiedCountry(upper);
		_declassified[upper] = result;
		return result;
	}

	private bool ComputeDeclassifiedCountry(string upper)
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

	/// <summary>
	/// Whether <paramref name="tag"/>'s archives were already captured at or before <paramref name="hour"/>: annexed by
	/// then without gaining land by then, or surrendered by then to <see cref="Player"/> or an ally.
	/// </summary>
	public bool WasDeclassifiedAt(string tag, long hour)
	{
		if (FullAccess || State.SpyCheat)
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
		var annexRows = annexed.Where(CWikiRecord.C(annexed, "country"), code, 0, hour + 1);
		if (annexRows.Count > 0)
		{
			long lastAnnex = annexed.Hours[annexRows[^1]];
			CPlaythroughTable owners = Record.Full("province_owner");
			int gained = owners.Where(CWikiRecord.C(owners, "to"), code, lastAnnex + 1, hour + 1).LastOrDefault(-1);
			if (gained < 0)
			{
				return true;
			}
		}
		CPlaythroughTable surrender = Record.Full("surrender");
		int toCol = CWikiRecord.C(surrender, "to");
		foreach (int row in surrender.Where(CWikiRecord.C(surrender, "country"), code, 0, hour + 1))
		{
			string victor = Record.Text(surrender[row, toCol]);
			if (victor.Length > 0 && IsAllied(victor))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>Whether <paramref name="tag"/> has unrestricted live and historical country access.</summary>
	public bool HasFullCountryAccess(string tag) =>
		FullAccess || State.SpyCheat || IsAllied(tag) || IsDeclassifiedCountry(tag);

	/// <summary>
	/// Days of intelligence lag for a country espionage factor <paramref name="factor"/> (in <c>[0, 1]</c>, where <c>1.0</c>
	/// is ten spies against zero counter-intelligence) and whether the viewer holds fewer than one whole spy there.
	/// </summary>
	public static int LagDays(double factor, bool hasNone)
	{
		if (hasNone || factor <= 0.0)
		{
			return 365;
		}
		return (int)Math.Round(14.0 + 351.0 * Math.Pow(1.0 - Math.Clamp(factor, 0.0, 1.0), 1.6));
	}

	/// <summary>
	/// The viewer's current espionage factor towards <paramref name="tag"/> (in <c>1.0</c> units, including
	/// <c>EFix.MinisterIntel</c> when enabled) and whether fewer than one whole spy is held there.
	/// </summary>
	public (double Factor, bool HasNone) LiveSpyFactor(string tag)
	{
		if (HasFullCountryAccess(tag))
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
	/// The latest calendar day number (<see cref="CDate.DayNumber"/>) up to which confirmed interior records of
	/// <paramref name="tag"/> are known today, or <c>0</c> when no confirmed historical record is available yet.
	/// </summary>
	public int KnownUpToDay(string tag)
	{
		if (string.IsNullOrWhiteSpace(tag))
		{
			return FullAccess ? State.Date.DayNumber : 0;
		}
		string upper = tag.Trim().ToUpperInvariant();
		if (_knownUpToToday.TryGetValue(upper, out int cached))
		{
			return cached;
		}
		int day = KnownUpToDayAt(upper, State.Date.DayNumber);
		_knownUpToToday[upper] = day;
		return day;
	}

	/// <summary>
	/// The latest calendar day number up to which confirmed interior records of <paramref name="tag"/> were known as of
	/// <paramref name="asOfDay"/>, or <c>0</c> when nothing in the playthrough record was confirmed by then.
	/// </summary>
	public int KnownUpToDayAt(string tag, int asOfDay)
	{
		int today = State.Date.DayNumber;
		if (asOfDay > today)
		{
			asOfDay = today;
		}
		if (asOfDay <= 0)
		{
			return 0;
		}
		string upper = string.IsNullOrWhiteSpace(tag) ? "" : tag.Trim().ToUpperInvariant();
		if (FullAccess || State.SpyCheat || upper == Player)
		{
			return asOfDay;
		}
		if (upper.Length == 0)
		{
			return 0;
		}
		if (asOfDay >= today && HasFullCountryAccess(upper))
		{
			return today;
		}
		if (asOfDay < today && WasDeclassifiedAt(upper, CWikiAsOf.Hour(asOfDay)))
		{
			return asOfDay;
		}

		int beganDay = (int)(Record.Began / CGameState.HoursPerDay);
		List<IntelSnapshot>? snapshots = IntelMonths().GetValueOrDefault(upper);

		if (Rule == EWikiIntelRule.FogOfWar)
		{
			int maxAlliedDay = 0;
			if (snapshots is not null)
			{
				foreach (IntelSnapshot row in snapshots)
				{
					if (row.Day <= asOfDay && row.Allied && row.Day > maxAlliedDay)
					{
						maxAlliedDay = row.Day;
					}
				}
			}
			return maxAlliedDay >= beganDay ? Math.Min(maxAlliedDay, asOfDay) : 0;
		}

		// Discovery mode: monotonic maximum over monthly snapshots, live espionage factor (today), and 365-day public floor.
		int maxDay = asOfDay - 365;
		if (snapshots is not null)
		{
			foreach (IntelSnapshot row in snapshots)
			{
				if (row.Day > asOfDay)
				{
					break;
				}
				int candidate = row.Allied
					? row.Day
					: row.Day - LagDays(row.Factor / 1000.0, row.Spies < 1000);
				if (candidate > maxDay)
				{
					maxDay = candidate;
				}
			}
		}
		if (asOfDay >= today)
		{
			(double liveFactor, bool liveHasNone) = LiveSpyFactor(upper);
			int liveCandidate = today - LagDays(liveFactor, liveHasNone);
			if (liveCandidate > maxDay)
			{
				maxDay = liveCandidate;
			}
		}
		return maxDay < beganDay ? 0 : Math.Min(maxDay, asOfDay);
	}

	/// <summary>
	/// The latest playthrough hour up to which confirmed interior records of <paramref name="tag"/> are known today, or
	/// <c>-1</c> when <see cref="KnownUpToDay"/> is <c>0</c>.
	/// </summary>
	public long KnownUpToHour(string tag)
	{
		if (HasFullCountryAccess(tag))
		{
			return State.TotalHours;
		}
		int day = KnownUpToDay(tag);
		return day <= 0 ? -1L : Math.Min(CWikiAsOf.Hour(day), State.TotalHours);
	}

	/// <summary>
	/// Clamps an explicit <c>@date</c> day number for <paramref name="tag"/> so past-revision requests cannot peek past
	/// <see cref="KnownUpToDay"/>. Returns <c>0</c> when nothing is confirmed yet.
	/// </summary>
	public int ClampDay(string tag, int requestedDay)
	{
		int cap = HasFullCountryAccess(tag) ? State.Date.DayNumber : KnownUpToDay(tag);
		return cap <= 0 ? 0 : Math.Min(Math.Max(0, requestedDay), cap);
	}

	/// <summary>
	/// Live espionage screen estimates for <paramref name="tag"/> from <see cref="PlayerCountry"/>'s perspective, or null
	/// when no player or target country exists.
	/// </summary>
	public CEspionageEstimates? CountryEstimates(string tag)
	{
		if (PlayerCountry is null || string.IsNullOrWhiteSpace(tag)
			|| State.Country(new CCountryTag(tag.Trim().ToUpperInvariant())) is not { } target)
		{
			return null;
		}
		return CEspionageEstimates.Make(Record.Words.Game, State, PlayerCountry, target);
	}

	/// <summary>
	/// Deterministic monthly espionage estimate of <paramref name="tag"/>'s total army men: exact when
	/// <see cref="HasFullCountryAccess"/> holds, <c>null</c> (<c>?</c>) when fewer than one whole spy is held there, and
	/// otherwise perturbed via <see cref="CEspionageEstimates.AtLeast"/> and rounded to the nearest 100 (below 10,000) or 1,000.
	/// </summary>
	public long? EstimatedArmyMen(string tag, long trueArmyMen)
	{
		if (HasFullCountryAccess(tag))
		{
			return trueArmyMen;
		}
		(double factor, bool hasNone) = LiveSpyFactor(tag);
		if (hasNone || PlayerCountry is null)
		{
			return null;
		}
		string upper = tag.Trim().ToUpperInvariant();
		uint seed = (uint)(CEspionageEstimates.MonthKey(State, PlayerCountry) ^ (StableTagHash(upper) & 0x7FFF));
		var rng = new CRandom(seed);
		float uncertainty = Math.Clamp((float)(1.0 - factor + 0.1), 0.1f, 1.0f);
		long raw = CEspionageEstimates.AtLeast(rng, trueArmyMen, 0, Math.Max(trueArmyMen, 1000L), uncertainty);
		long step = raw >= 10_000 ? 1000L : 100L;
		return (raw + step / 2) / step * step;
	}

	/// <summary>
	/// Deterministic monthly espionage estimate of an integer count or figure (such as divisions, wings, ships, or IC) for
	/// <paramref name="tag"/>: exact under <see cref="HasFullCountryAccess"/>, <c>null</c> under <c>HasNone</c>, and
	/// perturbed on the monthly key salted by <paramref name="salt"/>.
	/// </summary>
	public long? EstimatedFigure(string tag, long trueValue, int salt = 0)
	{
		if (HasFullCountryAccess(tag))
		{
			return trueValue;
		}
		(double factor, bool hasNone) = LiveSpyFactor(tag);
		if (hasNone || PlayerCountry is null)
		{
			return null;
		}
		string upper = tag.Trim().ToUpperInvariant();
		uint seed = (uint)(CEspionageEstimates.MonthKey(State, PlayerCountry) ^ (StableTagHash(upper) & 0x7FFF) ^ (salt * 7919));
		var rng = new CRandom(seed);
		float uncertainty = Math.Clamp((float)(1.0 - factor + 0.1), 0.1f, 1.0f);
		return CEspionageEstimates.AtLeast(rng, trueValue, 0, Math.Max(trueValue, 1L), uncertainty);
	}

	private static int StableTagHash(string upper)
	{
		unchecked
		{
			int hash = 216613626;
			foreach (char c in upper)
			{
				hash = (hash ^ c) * 16777619;
			}
			return hash & 0x7FFFFFFF;
		}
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
		int countryCol = CWikiRecord.C(table, "country");
		int targetCol = CWikiRecord.C(table, "target");
		int spiesCol = CWikiRecord.C(table, "spies");
		int factorCol = CWikiRecord.C(table, "factor");
		int alliedCol = CWikiRecord.C(table, "allied");
		foreach (int row in table.Where(countryCol, playerCode))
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
			int day = (int)(table.Hours[row] / CGameState.HoursPerDay);
			list.Add(new IntelSnapshot(day, table[row, spiesCol], table[row, factorCol], table[row, alliedCol] != 0));
		}
		return _intelMonths = byTarget;
	}

	// ---- Wars, battles & campaigns -----------------------------------------------------------------------------------

	/// <summary>Whether war number <paramref name="war"/> has ended in the playthrough record (<c>war_ended</c>).</summary>
	public bool IsWarEnded(int war)
	{
		if (FullAccess)
		{
			return true;
		}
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

	/// <summary>Whether <see cref="Player"/> or an allied country fought in either camp of <paramref name="battle"/>.</summary>
	public bool IsParticipantInBattle(int battle)
	{
		if (!Record.IsEngagement(battle))
		{
			return false;
		}
		if (FullAccess)
		{
			return true;
		}
		int b = Record.BattleOf(battle);
		if (_participantBattles.TryGetValue(b, out bool cached))
		{
			return cached;
		}
		bool participant = Record.CampCountries(b, 1).Any(IsAllied) || Record.CampCountries(b, 2).Any(IsAllied);
		_participantBattles[b] = participant;
		return participant;
	}

	/// <summary>
	/// Whether a finished battle is major public world news: at least 10,000 men lost on land, or a Fall, Liberation, or Siege.
	/// </summary>
	public bool IsMajorPublicBattle(int battle)
	{
		if (!Record.IsEngagement(battle))
		{
			return false;
		}
		int b = Record.BattleOf(battle);
		if (!Record.BattleOver(b))
		{
			return false;
		}
		if (Record.LandMenLost(b) >= 10_000)
		{
			return true;
		}
		return Record.BattleForm(b) is EWikiBattleForm.Fall or EWikiBattleForm.Liberation or EWikiBattleForm.Siege;
	}

	/// <summary>How much of <paramref name="battle"/> the reader may see under the current intelligence rule.</summary>
	public EWikiBattleAccess BattleAccess(int battle)
	{
		if (!Record.IsEngagement(battle))
		{
			return EWikiBattleAccess.Hidden;
		}
		int b = Record.BattleOf(battle);
		if (FullAccess || State.SpyCheat)
		{
			return EWikiBattleAccess.Full;
		}
		if (_battleAccess.TryGetValue(b, out EWikiBattleAccess cached))
		{
			return cached;
		}
		EWikiBattleAccess result = ComputeBattleAccess(b);
		_battleAccess[b] = result;
		return result;
	}

	private EWikiBattleAccess ComputeBattleAccess(int b)
	{
		int war = Record.Eng(b).War;
		if (war > 0 && IsWarEnded(war))
		{
			return EWikiBattleAccess.Full;
		}
		var countries = Record.CampCountries(b, 1)
			.Concat(Record.CampCountries(b, 2))
			.Where(c => c.Length > 0)
			.Distinct(StringComparer.OrdinalIgnoreCase)
			.ToList();
		if (countries.Count > 0 && countries.All(HasFullCountryAccess))
		{
			return EWikiBattleAccess.Full;
		}
		long battleEnd = Record.BattleEnd(b);
		bool over = Record.BattleOver(b);
		if (IsParticipantInBattle(b))
		{
			if (over && countries.Where(c => !IsAllied(c)).All(c => battleEnd <= KnownUpToHour(c)))
			{
				return EWikiBattleAccess.Full;
			}
			return EWikiBattleAccess.ParticipantLive;
		}
		if (over && countries.Any(c => battleEnd <= KnownUpToHour(c)))
		{
			return EWikiBattleAccess.Full;
		}
		if (IsMajorPublicBattle(b))
		{
			return EWikiBattleAccess.PublicSummary;
		}
		if (!State.FogOfWar || ProvinceIntel(Record.Eng(b).Province) >= 2)
		{
			return EWikiBattleAccess.PublicSummary;
		}
		return EWikiBattleAccess.Hidden;
	}

	/// <summary>Whether <paramref name="battle"/> is visible at least in summary.</summary>
	public bool IsBattleVisible(int battle) => BattleAccess(battle) != EWikiBattleAccess.Hidden;

	/// <summary>Whether campaign <paramref name="campaignId"/> has at least one visible battle (or belongs to a finished war).</summary>
	public bool IsCampaignVisible(int campaignId)
	{
		if (Record.CampaignAt(campaignId) is { } campaign)
		{
			if (FullAccess || State.SpyCheat || IsWarEnded(campaign.War))
			{
				return true;
			}
			return campaign.AllBattles.Any(IsBattleVisible);
		}
		return CWikiFormerCampaigns.WarOf(Record, campaignId) > 0;
	}

	// ---- Provinces, units & ships ------------------------------------------------------------------------------------

	/// <summary>
	/// The reader's tactical intelligence level (<c>0..9</c>) in <paramref name="provinceId"/>; always
	/// <see cref="CProvinceIntel.Most"/> (<c>9</c>) under <see cref="FullAccess"/> or <c>debug fow</c> (<c>!State.FogOfWar</c>).
	/// </summary>
	public int ProvinceIntel(int provinceId)
	{
		if (FullAccess || !State.FogOfWar || PlayerCountry is null)
		{
			return CProvinceIntel.Most;
		}
		return provinceId > 0 && provinceId < State.Provinces.Count
			? CProvinceIntel.Level(State, State.Province(provinceId), PlayerCountry.Tag)
			: 0;
	}

	/// <summary>Whether live province installations (forts, radar, bases, industry, AA, infrastructure) may be shown.</summary>
	public bool CanSeeProvinceBuildings(int provinceId) => ProvinceIntel(provinceId) >= 6;

	/// <summary>A currently existing unit in <see cref="State"/> by its id, or null if removed or unknown.</summary>
	public CUnit? LiveUnit(int unitId) => Record.LiveUnit(unitId);

	/// <summary>The live unit currently holding brigade/ship <paramref name="shipBrigadeId"/>, or null if gone.</summary>
	public CUnit? LiveShipUnit(int shipBrigadeId)
	{
		if (_liveBrigadeUnits is null)
		{
			var byBrigade = new Dictionary<int, CUnit>();
			foreach (CCountry country in State.Countries)
			{
				foreach (CUnit unit in country.AllUnits())
				{
					foreach (CSubUnit sub in unit.SubUnits)
					{
						byBrigade.TryAdd(sub.Id, unit);
					}
				}
				foreach (CUnit unit in country.LentUnits)
				{
					foreach (CSubUnit sub in unit.SubUnits)
					{
						byBrigade.TryAdd(sub.Id, unit);
					}
				}
			}
			_liveBrigadeUnits = byBrigade;
		}
		return _liveBrigadeUnits.GetValueOrDefault(shipBrigadeId);
	}

	/// <summary>
	/// Current spotting level (<c>0..9</c>) of live <paramref name="unit"/>: <c>9</c> for self/allied units or when
	/// <c>debug fow</c> is active; otherwise the maximum of <see cref="ProvinceIntel"/> at <see cref="CUnit.Location"/>
	/// and any active <see cref="CIntelGrant"/> held by <see cref="Player"/> or an ally.
	/// </summary>
	public int UnitSpotLevel(CUnit unit)
	{
		if (FullAccess || !State.FogOfWar || IsAllied(unit.Owner.Value)
			|| (unit.Lender is { } lender && IsAllied(lender.Value)))
		{
			return CProvinceIntel.Most;
		}
		int level = ProvinceIntel(unit.Location);
		foreach (CIntelGrant grant in unit.IntelGrants)
		{
			if (grant.Days > 0 && IsAllied(grant.Country.Value))
			{
				level = Math.Max(level, Math.Min(grant.Level, CProvinceIntel.Most));
			}
		}
		return level;
	}

	/// <summary>Current spotting level (<c>0..9</c>) of unit <paramref name="unitId"/>, or <c>0</c> if no longer alive.</summary>
	public int UnitSpotLevel(int unitId) => LiveUnit(unitId) is { } u ? UnitSpotLevel(u) : 0;

	/// <summary>
	/// Whether unit <paramref name="unitId"/> ever fought in an engagement (finished or ongoing) of a battle in which
	/// <see cref="Player"/> or an ally participated.
	/// </summary>
	public bool WasUnitFought(int unitId)
	{
		if (FullAccess)
		{
			return true;
		}
		if (_foughtUnits is null)
		{
			var fought = new HashSet<int>();
			CPlaythroughTable table = Record.Full("battle_unit");
			int battleCol = CWikiRecord.C(table, "battle");
			int unitCol = CWikiRecord.C(table, "unit");
			int lastEngagement = -1;
			bool lastParticipant = false;
			for (int row = 0; row < table.Count; row++)
			{
				int engagement = table[row, battleCol];
				if (engagement != lastEngagement)
				{
					lastEngagement = engagement;
					lastParticipant = Record.IsEngagement(engagement) && IsParticipantInBattle(engagement);
				}
				if (lastParticipant)
				{
					fought.Add(table[row, unitCol]);
				}
			}
			foreach (CCombat combat in State.Combats)
			{
				if (combat.IsConvoyBattle)
				{
					continue;
				}
				bool alliedInCombat = combat.Attacker.Countries.Any(c => IsAllied(c.Value))
					|| combat.Defender.Countries.Any(c => IsAllied(c.Value))
					|| combat.Attacker.Units.Any(u => IsAllied(u.Owner.Value))
					|| combat.Defender.Units.Any(u => IsAllied(u.Owner.Value));
				if (alliedInCombat)
				{
					foreach (CUnit u in combat.Attacker.Units)
					{
						fought.Add(u.Id);
					}
					foreach (CUnit u in combat.Defender.Units)
					{
						fought.Add(u.Id);
					}
				}
			}
			_foughtUnits = fought;
		}
		return _foughtUnits.Contains(unitId);
	}

	/// <summary>The current or last recorded owner tag of unit <paramref name="unitId"/>, or empty if unknown.</summary>
	public string UnitOwner(int unitId)
	{
		if (LiveUnit(unitId) is { } live)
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

	/// <summary>The hour unit <paramref name="unitId"/> was first recorded in <c>unit_created</c>, or <c>-1</c> if absent.</summary>
	public long UnitCreatedHour(int unitId)
	{
		CPlaythroughTable created = Record.Full("unit_created");
		int made = created.Where(CWikiRecord.C(created, "unit"), unitId).FirstOrDefault(-1);
		return made >= 0 ? created.Hours[made] : -1L;
	}

	/// <summary>
	/// Whether unit <paramref name="unitId"/> may be shown in the Wiki (OOB, Unit page, Search, Categories, Counts):
	/// owned by a country with <see cref="HasFullCountryAccess"/>, currently spotted (<c>&gt;= 2</c>), encountered in a
	/// participant battle, or created at or before <see cref="KnownUpToHour"/> of its owner.
	/// </summary>
	public bool IsUnitKnown(int unitId)
	{
		if (FullAccess || State.SpyCheat)
		{
			return true;
		}
		if (_unitKnown.TryGetValue(unitId, out bool cached))
		{
			return cached;
		}
		bool known = ComputeUnitKnown(unitId);
		_unitKnown[unitId] = known;
		return known;
	}

	private bool ComputeUnitKnown(int unitId)
	{
		if (LiveUnit(unitId) is { } live)
		{
			if (HasFullCountryAccess(live.Owner.Value)
				|| (live.Lender is { } lender && HasFullCountryAccess(lender.Value))
				|| UnitSpotLevel(live) >= 2)
			{
				return true;
			}
		}
		string owner = UnitOwner(unitId);
		if (owner.Length > 0 && HasFullCountryAccess(owner))
		{
			return true;
		}
		if (WasUnitFought(unitId))
		{
			return true;
		}
		if (owner.Length == 0)
		{
			return false;
		}
		long createdAt = UnitCreatedHour(unitId);
		return createdAt >= 0 && createdAt <= KnownUpToHour(owner);
	}

	/// <summary>The current or recorded owner tag of ship brigade <paramref name="shipBrigadeId"/>, or empty if unknown.</summary>
	public string ShipOwner(int shipBrigadeId)
	{
		if (LiveShipUnit(shipBrigadeId) is { } fleet)
		{
			return fleet.Owner.Value;
		}
		CPlaythroughTable sunk = Record.Full("ship_sunk");
		int sunkRow = sunk.Where(CWikiRecord.C(sunk, "brigade"), shipBrigadeId).FirstOrDefault(-1);
		if (sunkRow >= 0)
		{
			string sunkOwner = Record.Text(sunk[sunkRow, CWikiRecord.C(sunk, "owner")]);
			if (sunkOwner.Length > 0)
			{
				return sunkOwner;
			}
		}
		CPlaythroughTable created = Record.Full("brigade_created");
		int made = created.Where(CWikiRecord.C(created, "brigade"), shipBrigadeId).FirstOrDefault(-1);
		return made >= 0 ? Record.Text(created[made, CWikiRecord.C(created, "owner")]) : "";
	}

	/// <summary>
	/// Whether ship brigade <paramref name="shipBrigadeId"/> is known to the reader: owned by a country with
	/// <see cref="HasFullCountryAccess"/>, currently in a fleet spotted at <c>&gt;= 5</c> or fighting an allied force,
	/// recorded in a visible naval battle or sinking, or built at or before <see cref="KnownUpToHour"/> of its owner.
	/// </summary>
	public bool IsShipKnown(int shipBrigadeId)
	{
		if (FullAccess || State.SpyCheat)
		{
			return true;
		}
		if (_shipKnown.TryGetValue(shipBrigadeId, out bool cached))
		{
			return cached;
		}
		bool known = ComputeShipKnown(shipBrigadeId);
		_shipKnown[shipBrigadeId] = known;
		return known;
	}

	private bool ComputeShipKnown(int shipBrigadeId)
	{
		string owner = ShipOwner(shipBrigadeId);
		if (owner.Length > 0 && HasFullCountryAccess(owner))
		{
			return true;
		}
		if (LiveShipUnit(shipBrigadeId) is { } liveFleet)
		{
			if (HasFullCountryAccess(liveFleet.Owner.Value) || UnitSpotLevel(liveFleet) >= 5)
			{
				return true;
			}
			foreach (CCombat combat in State.Combats)
			{
				if (!combat.IsConvoyBattle && (combat.Attacker.Units.Contains(liveFleet) || combat.Defender.Units.Contains(liveFleet)))
				{
					bool alliedInCombat = combat.Attacker.Countries.Any(c => IsAllied(c.Value))
						|| combat.Defender.Countries.Any(c => IsAllied(c.Value))
						|| combat.Attacker.Units.Any(u => IsAllied(u.Owner.Value))
						|| combat.Defender.Units.Any(u => IsAllied(u.Owner.Value));
					if (alliedInCombat)
					{
						return true;
					}
				}
			}
		}

		CPlaythroughTable sunk = Record.Full("ship_sunk");
		int sunkRow = sunk.Where(CWikiRecord.C(sunk, "brigade"), shipBrigadeId).FirstOrDefault(-1);
		if (sunkRow >= 0)
		{
			int engagement = sunk[sunkRow, CWikiRecord.C(sunk, "battle")];
			if (engagement > 0 && IsBattleVisible(engagement))
			{
				return true;
			}
			int sinker = sunk[sunkRow, CWikiRecord.C(sunk, "by")];
			if (sinker > 0 && ShipOwner(sinker) is { Length: > 0 } sinkerOwner && IsAllied(sinkerOwner))
			{
				return true;
			}
			if (owner.Length > 0 && sunk.Hours[sunkRow] <= KnownUpToHour(owner))
			{
				return true;
			}
		}

		if (Record.Record.TableNamed("battle_ship") is { } battleShip)
		{
			int battleCol = CWikiRecord.C(battleShip, "battle");
			foreach (int row in battleShip.Where(CWikiRecord.C(battleShip, "ship"), shipBrigadeId))
			{
				int engagement = battleShip[row, battleCol];
				if (engagement > 0 && (IsParticipantInBattle(engagement) || BattleAccess(engagement) == EWikiBattleAccess.Full))
				{
					return true;
				}
			}
		}

		if (Record.Record.TableNamed("ship_hit") is { } shipHit)
		{
			int battleCol = CWikiRecord.C(shipHit, "battle");
			foreach (int row in shipHit.Where(CWikiRecord.C(shipHit, "ship"), shipBrigadeId))
			{
				int engagement = shipHit[row, battleCol];
				if (engagement > 0 && (IsParticipantInBattle(engagement) || BattleAccess(engagement) == EWikiBattleAccess.Full))
				{
					return true;
				}
			}
		}

		CPlaythroughTable created = Record.Full("brigade_created");
		int made = created.Where(CWikiRecord.C(created, "brigade"), shipBrigadeId).FirstOrDefault(-1);
		if (made < 0)
		{
			return false;
		}
		return owner.Length > 0 && created.Hours[made] <= KnownUpToHour(owner);
	}

	// ---- Pockets, events, decisions, people, papers, stories & addresses ---------------------------------------------

	/// <summary>Whether encirclement <paramref name="pocketId"/> is visible under the intelligence rule.</summary>
	public bool IsPocketVisible(int pocketId)
	{
		CPlaythroughTable started = Record.T("pocket_started");
		int row = started.Where(CWikiRecord.C(started, "pocket"), pocketId).FirstOrDefault(-1);
		if (row < 0)
		{
			return false;
		}
		if (FullAccess || State.SpyCheat)
		{
			return true;
		}
		string trapped = Record.Text(started[row, CWikiRecord.C(started, "country")]);
		string encircler = Record.Text(started[row, CWikiRecord.C(started, "encircler")]);
		if ((trapped.Length > 0 && HasFullCountryAccess(trapped)) || (encircler.Length > 0 && HasFullCountryAccess(encircler)))
		{
			return true;
		}
		int war = started[row, CWikiRecord.C(started, "war")];
		if (war > 0 && IsWarEnded(war))
		{
			return true;
		}
		int province = started[row, CWikiRecord.C(started, "province")];
		if (!State.FogOfWar || ProvinceIntel(province) >= 2)
		{
			return true;
		}
		CPlaythroughTable pocketUnits = Record.T("pocket_unit");
		int ownerCol = CWikiRecord.C(pocketUnits, "owner");
		foreach (int uRow in pocketUnits.Where(CWikiRecord.C(pocketUnits, "pocket"), pocketId))
		{
			string unitOwner = Record.Text(pocketUnits[uRow, ownerCol]);
			if (unitOwner.Length > 0 && IsAllied(unitOwner))
			{
				return true;
			}
		}
		long formed = started[row, CWikiRecord.C(started, "formed")];
		long startHour = formed > 0 ? formed : started.Hours[row];
		return (trapped.Length > 0 && startHour <= KnownUpToHour(trapped))
			|| (encircler.Length > 0 && startHour <= KnownUpToHour(encircler));
	}

	/// <summary>Whether a single firing of an event is visible to the reader.</summary>
	public bool IsEventFiringVisible(CWikiEventFiring firing)
	{
		if (FullAccess || State.SpyCheat)
		{
			return true;
		}
		if (firing.Country.Length == 0)
		{
			return firing.Province > 0 && ProvinceIntel(firing.Province) >= 2;
		}
		return HasFullCountryAccess(firing.Country) || firing.Hour <= KnownUpToHour(firing.Country);
	}

	/// <summary>Whether event <paramref name="eventId"/> has at least one visible firing (and a page to show).</summary>
	public bool IsEventVisible(int eventId)
	{
		if (!CWikiEventPage.HasPage(Record, eventId))
		{
			return false;
		}
		if (FullAccess || State.SpyCheat)
		{
			return true;
		}
		return Record.EventFirings().TryGetValue(eventId, out List<CWikiEventFiring>? firings)
			&& firings.Any(IsEventFiringVisible);
	}

	/// <summary>Whether a single taking of a decision is visible to the reader.</summary>
	public bool IsDecisionTakingVisible(CWikiDecisionTaking taking)
	{
		if (FullAccess || State.SpyCheat)
		{
			return true;
		}
		return taking.Country.Length > 0
			&& (HasFullCountryAccess(taking.Country) || taking.Hour <= KnownUpToHour(taking.Country));
	}

	/// <summary>Whether decision <paramref name="decisionName"/> has at least one visible taking (and a page to show).</summary>
	public bool IsDecisionVisible(string decisionName)
	{
		if (string.IsNullOrWhiteSpace(decisionName) || !CWikiDecisionPage.HasPage(Record, decisionName))
		{
			return false;
		}
		if (FullAccess || State.SpyCheat)
		{
			return true;
		}
		return Record.DecisionTakings().TryGetValue(decisionName, out List<CWikiDecisionTaking>? takings)
			&& takings.Any(IsDecisionTakingVisible);
	}

	/// <summary>
	/// Whether commander <paramref name="leaderId"/> is visible: belongs to a country with <see cref="HasFullCountryAccess"/>
	/// or confirmed records (<c>KnownUpToDay &gt; 0</c>), currently commands a unit spotted at <c>&gt;= 7</c>, or commanded
	/// in a visible battle.
	/// </summary>
	public bool IsLeaderVisible(int leaderId)
	{
		if (!State.Leaders.TryGetValue(leaderId, out CLeader? leader))
		{
			return false;
		}
		if (FullAccess || State.SpyCheat)
		{
			return true;
		}
		string country = leader.Country?.Value ?? "";
		if (country.Length > 0 && (HasFullCountryAccess(country) || KnownUpToDay(country) > 0))
		{
			return true;
		}
		if (leader.Unit is { } unit && UnitSpotLevel(unit) >= 7)
		{
			return true;
		}
		return Record.LeaderBattles(leaderId).Keys.Any(IsBattleVisible);
	}

	/// <summary>
	/// Whether politician <paramref name="ministerId"/> of <paramref name="tag"/> is visible: belongs to a country with
	/// <see cref="HasFullCountryAccess"/>, sits in <paramref name="tag"/>'s current government (visible on the diplomacy and
	/// espionage screens), or held office at or before <see cref="KnownUpToHour"/>.
	/// </summary>
	public bool IsMinisterVisible(string tag, int ministerId)
	{
		if (string.IsNullOrWhiteSpace(tag))
		{
			return false;
		}
		string upper = tag.Trim().ToUpperInvariant();
		if (State.Country(new CCountryTag(upper)) is not { } country
			|| !country.Ministers.TryGetValue(ministerId, out CMinister? minister))
		{
			return false;
		}
		if (FullAccess || State.SpyCheat || HasFullCountryAccess(upper))
		{
			return true;
		}
		if (country.Government.Values.Any(m => m.Id == ministerId))
		{
			return true;
		}
		long horizon = KnownUpToHour(upper);
		if (horizon < 0)
		{
			return false;
		}
		return CWikiMinisterPage.Offices(Record, country, minister).Any(term => term.From < 0 || term.From <= horizon);
	}

	/// <summary>Whether cabinet number <paramref name="cabinetNumber"/> of <paramref name="tag"/> is visible.</summary>
	public bool IsCabinetVisible(string tag, int cabinetNumber)
	{
		if (string.IsNullOrWhiteSpace(tag))
		{
			return false;
		}
		string upper = tag.Trim().ToUpperInvariant();
		if (State.Country(new CCountryTag(upper)) is not { } country)
		{
			return false;
		}
		List<CWikiTerm> cabinets = CWikiCabinetPage.Cabinets(Record, country);
		if (cabinetNumber < 1 || cabinetNumber > cabinets.Count)
		{
			return false;
		}
		if (FullAccess || State.SpyCheat || HasFullCountryAccess(upper) || cabinetNumber == cabinets.Count)
		{
			return true;
		}
		long horizon = KnownUpToHour(upper);
		return horizon >= 0 && (cabinets[cabinetNumber - 1].From < 0 || cabinets[cabinetNumber - 1].From <= horizon);
	}

	/// <summary>
	/// Whether newspaper issue dated <paramref name="issueDay"/> of <paramref name="tag"/> has been obtained by intelligence.
	/// </summary>
	public bool IsPaperIssueReadable(string tag, int issueDay) =>
		HasFullCountryAccess(tag) || issueDay <= KnownUpToDay(tag);

	/// <summary>
	/// Whether a sifted or mod story is visible without leaking hidden units, ships, battles, or recent foreign unit history.
	/// </summary>
	public bool IsStoryVisible(Stories.CWikiStory story)
	{
		if (FullAccess || State.SpyCheat)
		{
			return true;
		}
		if (story.Link is { Kind: not EWikiKind.Story } target && !IsAddressVisible(target))
		{
			return false;
		}
		foreach (CWikiAddress subject in story.Subjects)
		{
			if (subject.Kind != EWikiKind.Story && !IsAddressVisible(subject))
			{
				return false;
			}
			if (subject.Kind == EWikiKind.Unit && int.TryParse(subject.Id, NumberStyles.None, CultureInfo.InvariantCulture, out int unitId))
			{
				string owner = UnitOwner(unitId);
				if (owner.Length > 0 && !HasFullCountryAccess(owner) && (story.Open || story.Hour > KnownUpToHour(owner)))
				{
					return false;
				}
			}
			else if (subject.Kind == EWikiKind.Ship && int.TryParse(subject.Id, NumberStyles.None, CultureInfo.InvariantCulture, out int shipId))
			{
				string owner = ShipOwner(shipId);
				if (owner.Length > 0 && !HasFullCountryAccess(owner) && (story.Open || story.Hour > KnownUpToHour(owner)))
				{
					return false;
				}
			}
		}
		foreach (CWikiRun run in story.Hook)
		{
			if (run.Link is { Kind: not EWikiKind.Story } link && !IsAddressVisible(link))
			{
				return false;
			}
		}
		foreach (List<CWikiRun> paragraph in story.Telling)
		{
			foreach (CWikiRun run in paragraph)
			{
				if (run.Link is { Kind: not EWikiKind.Story } link && !IsAddressVisible(link))
				{
					return false;
				}
			}
		}
		return true;
	}

	/// <summary>Whether story page <c>wiki://story/&lt;storyId&gt;</c> exists and is visible.</summary>
	public bool IsStoryVisible(string storyId) =>
		!string.IsNullOrWhiteSpace(storyId) && Record.Stories.Story(storyId) is { } story && IsStoryVisible(story);

	/// <summary>
	/// Unified visibility dispatcher over any <see cref="CWikiAddress"/> for filtering search results, categories,
	/// random articles, disambiguations, and story feeds.
	/// </summary>
	public bool IsAddressVisible(CWikiAddress address)
	{
		if (FullAccess)
		{
			return true;
		}
		switch (address.Kind)
		{
			case EWikiKind.Redirect:
				return address.Redirected() is { } redirect && IsAddressVisible(redirect.Target);

			case EWikiKind.Unit:
				return int.TryParse(address.Id, NumberStyles.None, CultureInfo.InvariantCulture, out int unitId)
					&& IsUnitKnown(unitId);

			case EWikiKind.Ship:
				return int.TryParse(address.Id, NumberStyles.None, CultureInfo.InvariantCulture, out int shipId)
					&& IsShipKnown(shipId);

			case EWikiKind.Battle:
				return int.TryParse(address.Id, NumberStyles.None, CultureInfo.InvariantCulture, out int battleId)
					&& IsBattleVisible(battleId);

			case EWikiKind.Campaign:
				return int.TryParse(address.Id, NumberStyles.None, CultureInfo.InvariantCulture, out int campaignId)
					&& IsCampaignVisible(campaignId);

			case EWikiKind.Battles:
				if (address.Id.StartsWith("campaign-", StringComparison.OrdinalIgnoreCase)
					&& int.TryParse(address.Id[9..], NumberStyles.None, CultureInfo.InvariantCulture, out int listCampaign))
				{
					return IsCampaignVisible(listCampaign);
				}
				return true;

			case EWikiKind.Pocket:
				return int.TryParse(address.Id, NumberStyles.None, CultureInfo.InvariantCulture, out int pocketId)
					&& IsPocketVisible(pocketId);

			case EWikiKind.Event:
				return int.TryParse(address.Id, NumberStyles.None, CultureInfo.InvariantCulture, out int eventId)
					&& IsEventVisible(eventId);

			case EWikiKind.Decision:
				return IsDecisionVisible(address.Id);

			case EWikiKind.Leader:
				return int.TryParse(address.Id, NumberStyles.None, CultureInfo.InvariantCulture, out int leaderId)
					&& IsLeaderVisible(leaderId);

			case EWikiKind.Minister:
			{
				int dash = address.Id.LastIndexOf('-');
				return dash > 0
					&& int.TryParse(address.Id[(dash + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out int ministerId)
					&& IsMinisterVisible(address.Id[..dash], ministerId);
			}

			case EWikiKind.Cabinet:
			{
				int dash = address.Id.LastIndexOf('-');
				return dash > 0
					&& int.TryParse(address.Id[(dash + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out int cabinetNumber)
					&& IsCabinetVisible(address.Id[..dash], cabinetNumber);
			}

			case EWikiKind.Office:
				return CWikiOffices.Find(Record, address.Id) is not null;

			case EWikiKind.Story:
				return IsStoryVisible(address.Id);

			case EWikiKind.Versus:
			{
				if (CWikiVersusPage.Parse(address.Id) is not (char kind, string one, string other))
				{
					return false;
				}
				return kind switch
				{
					'C' => State.Country(new CCountryTag(one)) is not null && State.Country(new CCountryTag(other)) is not null,
					'L' => int.TryParse(one, NumberStyles.None, CultureInfo.InvariantCulture, out int l1)
						&& int.TryParse(other, NumberStyles.None, CultureInfo.InvariantCulture, out int l2)
						&& IsLeaderVisible(l1) && IsLeaderVisible(l2),
					'U' => int.TryParse(one, NumberStyles.None, CultureInfo.InvariantCulture, out int u1)
						&& int.TryParse(other, NumberStyles.None, CultureInfo.InvariantCulture, out int u2)
						&& IsUnitKnown(u1) && IsUnitKnown(u2),
					_ => false,
				};
			}

			case EWikiKind.Talk:
				return CWikiNotes.Of(State.Notes, address) is not null
					|| (CWikiNotes.Subject(address) is { } talkSubject && IsAddressVisible(talkSubject));

			case EWikiKind.History:
				if (CWikiNoteHistory.Revision(address.Id) is not null || CWikiNoteHistory.Notes(address.Id) is not null)
				{
					return true;
				}
				return CWikiHistoryPage.Subject(address.Id) is { } histSubject && IsAddressVisible(histSubject);

			case EWikiKind.Compare:
				if (CWikiNoteHistory.Compared(address.Id) is not null)
				{
					return true;
				}
				return CWikiComparePage.Parse(address.Id) is (_, _, CWikiAddress compSubject) && IsAddressVisible(compSubject);

			case EWikiKind.Country:
			case EWikiKind.Leaders:
			case EWikiKind.Memorial:
				return State.Country(new CCountryTag(address.Id.Trim().ToUpperInvariant())) is not null;

			case EWikiKind.Oob:
			{
				(string tag, _) = CWikiQuery.Split(address.Id);
				return State.Country(new CCountryTag(tag.Trim().ToUpperInvariant())) is not null;
			}

			case EWikiKind.Paper:
			{
				int slash = address.Id.IndexOf('/');
				string tag = (slash < 0 ? address.Id : address.Id[..slash]).Trim().ToUpperInvariant();
				return State.Country(new CCountryTag(tag)) is not null;
			}

			case EWikiKind.War:
			case EWikiKind.Wall:
				return int.TryParse(address.Id, NumberStyles.None, CultureInfo.InvariantCulture, out int war)
					&& war >= 1 && war <= State.Wars.Count;

			case EWikiKind.Province:
				return int.TryParse(address.Id, NumberStyles.None, CultureInfo.InvariantCulture, out int province)
					&& province > 0 && province < State.Provinces.Count;

			default:
				return true;
		}
	}

	// ---- Cache key fingerprint ---------------------------------------------------------------------------------------

	private long ComputeIntelHash()
	{
		if (PlayerCountry is null)
		{
			return 0L;
		}
		unchecked
		{
			long hash = 17L;
			void Mix(long value) => hash = hash * 1_000_003L ^ value;

			Mix(State.FogOfWar ? 1 : 0);
			Mix(State.SpyCheat ? 1 : 0);
			Mix(State.ControlChanges);
			Mix(PlayerCountry.Modifier[CCountryIntel.PoliticalIntel].Raw);
			Mix(PlayerCountry.Modifier[CCountryIntel.PeaceIntel].Raw);
			Mix(PlayerCountry.Modifier["offmap_industry_intel"].Raw);
			Mix(PlayerCountry.Technology[CProvinceIntel.Decryption].Raw);

			long activeGrants = 0;
			foreach (CCountry country in State.Countries)
			{
				bool allied = CProvinceIntel.SharesIntel(State, PlayerCountry, country);
				Mix(allied ? 1 : 0);
				long spies = PlayerCountry.Espionage.Length > country.Index ? PlayerCountry.Espionage[country.Index].Level : 0;
				Mix(spies);
				Mix(country.Modifier[CCountryIntel.CounterIntelligence].Raw);
				Mix(CCountryLists.OwnedCount(State, country.Tag));
				Mix(country.InExile ? 1 : 0);
				if (!allied && State.FogOfWar)
				{
					foreach (CUnit unit in country.AllUnits())
					{
						foreach (CIntelGrant grant in unit.IntelGrants)
						{
							if (grant.Days > 0 && IsAllied(grant.Country.Value))
							{
								activeGrants++;
								Mix((long)unit.Id * 97L + grant.Level * 64L + grant.Days);
							}
						}
					}
				}
			}
			Mix(activeGrants);
			Mix(State.Wars.Count);
			Mix(Record.Full("war_ended").Count);
			Mix(Record.Full("annexed").Count);
			Mix(Record.Full("surrender").Count);
			Mix(Record.Record.TableNamed("intel_month")?.Count ?? 0);
			return hash;
		}
	}
}
