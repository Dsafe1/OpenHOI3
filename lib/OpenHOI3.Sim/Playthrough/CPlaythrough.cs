using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Sim.Playthrough;

/// <summary>
/// An enhanced game's record of what happened in it, for a mod's pages: every unit, brigade, battle, leader, war and
/// country's changes, kept as rows of numbers in tables (<see cref="CPlaythroughTable"/>) and in the save
/// (<c>docs/mechanics/playthrough.md</c>). <b>Nothing in the game reads it</b>, so it is in neither the state's hash nor the
/// play checksum, and it records only by reading: once an hour after the hour's passes (<see cref="RunHour"/>), and where
/// the game tells it what reading cannot see - why a unit was removed, strength lost and why, a unit leaving a battle and
/// a battle's end, a convoy raided, an annexation, an event fired and a decision taken. Every machine records the same,
/// from the same game.
/// </summary>
public sealed class CPlaythrough : IDisposable
{
	public CPlaythroughTexts Texts { get; } = new();

	/// <summary>Every table, in the order the save writes them.</summary>
	public IReadOnlyList<CPlaythroughTable> Tables => _tables;
	private readonly List<CPlaythroughTable> _tables = new();

	/// <summary>
	/// Where the tables' columns and indexes are: the game's own file in the client, memory elsewhere
	/// (<see cref="CPlaythroughStore.ForNewRecord"/>; <c>playthrough.md</c>, section 4.3).
	/// </summary>
	public CPlaythroughStore Store { get; }

	// Units and brigades.
	private readonly CPlaythroughTable _unitCreated, _unitRemoved, _unitRenamed, _unitOwner, _unitMoved, _unitParent, _unitLeader, _unitSetOut;
	private readonly CPlaythroughTable _brigadeCreated, _brigadeMoved, _shipSunk, _losses, _unitMonth;
	// Battles.
	private readonly CPlaythroughTable _battleStarted, _battleEnded, _battleCountry, _battleUnit, _convoyRaid;
	// Leaders, wars, countries, map.
	private readonly CPlaythroughTable _leaderRank, _leaderSkill, _leaderTrait, _leaderLeft;
	private readonly CPlaythroughTable _warStarted, _warSide, _warEnded, _surrender;
	private readonly CPlaythroughTable _provinceController, _provinceOwner, _theatreMonth, _partyMonth;

	private readonly CPlaythroughTable _countryMonth, _minister, _law, _technology, _faction, _overlord, _annexed, _event, _eventAnswer, _decision;
	private readonly CPlaythroughTable _frontMonth, _frontProvince;

	/// <param name="store">Where the tables are kept: the process's choice where none is given.</param>
	public CPlaythrough(CPlaythroughStore? store = null)
	{
		Store = store ?? CPlaythroughStore.ForNewRecord();
		_unitCreated = Table("unit_created", "*unit *$owner kind province $type $name parent");
		_unitRemoved = Table("unit_removed", "*unit *$owner province reason *leader");
		_unitRenamed = Table("unit_renamed", "*unit $name");
		_unitOwner = Table("unit_owner", "*unit *$from *$to");
		_unitMoved = Table("unit_moved", "*unit province");
		_unitParent = Table("unit_parent", "*unit *from *to");
		_unitLeader = Table("unit_leader", "*unit *from *to");
		_brigadeCreated = Table("brigade_created", "*brigade *unit *$owner $type $name");
		_brigadeMoved = Table("brigade_moved", "*brigade *from *to");
		_shipSunk = Table("ship_sunk", "*brigade *$owner $type *by *battle");
		_losses = Table("losses", "*unit *$owner cause strength");
		_unitMonth = Table("unit_month", "*unit *$owner strength *province theatre front organisation experience");
		_battleStarted = Table("battle_started", "*battle kind *province attacker_strength defender_strength weather temperature frozen mud night season *attacker_theatre *defender_theatre");
		_battleEnded = Table("battle_ended", "*battle kind *province *attacker_leader *defender_leader winner attacker_losses defender_losses *war weather temperature night");
		_battleCountry = Table("battle_country", "*battle *$country side");
		_battleUnit = Table("battle_unit", "*battle *unit *$owner side *leader strength_dealt strength_taken organisation_dealt organisation_taken strength_lost");
		_provinceController = Table("province_controller", "*province *$from *$to");
		_provinceOwner = Table("province_owner", "*province *$from *$to how");
		_theatreMonth = Table("theatre_month", "*$country *theatre provinces *headquarters *province hot");
		_convoyRaid = Table("convoy_raid", "*unit *$raider *$convoy *province start end escorts_before escorts_after transports_before transports_after raider_losses beaten_off *war");
		_leaderRank = Table("leader_rank", "*leader from to");
		_leaderSkill = Table("leader_skill", "*leader from to");
		_leaderTrait = Table("leader_trait", "*leader $trait");
		_leaderLeft = Table("leader_left", "*leader *$country");
		// No name: a war keeps its own in the save, and a declared war's is a key and two adjectives, which the simulation
		// cannot write out in any one language (playthrough.md, section 3).
		_warStarted = Table("war_started", "*war *$attacker *$defender");
		// Columns are added at a table's end alone: an older save's block, with fewer, is read with nought in them.
		_warSide = Table("war_side", "*war *$country attacking joined how *$by");
		_warEnded = Table("war_ended", "*war how *$country *$by");
		_surrender = Table("surrender", "*$country *$to *war occupied unity");
		_countryMonth = Table("country_month", "*$country ic manpower supplies fuel money crude_oil metal energy rare_materials"
			+ " unity dissent war_exhaustion neutrality effective_neutrality threat $feared threat_posed officers"
			+ " ic_lend_lease ic_consumer ic_production ic_supplies ic_reinforcement ic_upgrades");
		_partyMonth = Table("party_month", "*$country $party popularity");
		// from: the one before - the minister, the law - nought where there was none (columns at the end, playthrough.md, section 3).
		_minister = Table("minister", "*$country $post *minister from");
		_law = Table("law", "*$country $group $law $from");
		_technology = Table("technology", "*$country $technology level");
		_faction = Table("faction", "*$country $from $to");
		_overlord = Table("overlord", "*$country *$from *$to");
		_annexed = Table("annexed", "*$country *$by");
		_event = Table("event", "*$country event *province");
		_eventAnswer = Table("event_answer", "*$country event option by");
		_decision = Table("decision", "*$country $decision by");
		_frontMonth = Table("front_month", "*$country theatre front *$enemy hot provinces");
		_frontProvince = Table("front_province", "*$country theatre front *province");
		Pockets = new CPlaythroughPockets(Table, Tag);
		// Added after the pockets' tables, so that a save's tables keep their order: a table is found by its name.
		_bombing = Table("bombing", "*unit *$owner *province *battle $target kind damage");
		_unitMission = Table("unit_mission", "*unit order *province");
		_unitCarried = Table("unit_carried", "*unit *carrier boarded *province landing");
		_shipHit = Table("ship_hit", "*battle *unit *ship");
		_analysis = new CPlaythroughBattleAnalysis(Table, Texts.Of);
		_produced = Table("produced", "*$country $type *unit *brigade");
		_countryReinforced = Table("country_reinforced", "*$country kind strength manpower delivered");
		_brigadeRemoved = Table("brigade_removed", "*brigade unit reason");
		_capitalMoved = Table("capital_moved", "*$country *from *to");
		_leaderCountry = Table("leader_country", "*leader *$from *$to");
		_technologyStart = Table("technology_start", "*$country $technology level");
		_pacts = new CPlaythroughPacts(Table, Texts.Of, _provinceOwner, _annexed);
		Ships = new CPlaythroughShipDamage(Table, Texts);
		// A land unit setting out, or stopping (0), at an hour it arrived nowhere (playthrough.md, section 2; 2026-12-08).
		_unitSetOut = Table("unit_set_out", "*unit province");
		Intel = new CPlaythroughIntel(Table, Texts);
	}

	/// <summary>What each country knows of each other, looked at each day (<see cref="CPlaythroughIntel"/>; 2026-12-12).</summary>
	public CPlaythroughIntel Intel { get; }

	/// <summary>Each ship in a battle at sea, its damage and its fate (<see cref="CPlaythroughShipDamage"/>; 2026-12-07).</summary>
	public CPlaythroughShipDamage Ships { get; }

	/// <summary>
	/// The pacts, looked at each hour, and what a war's end gave, told by the game (<see cref="CPlaythroughPacts"/>) - the
	/// telling checked as the record's own is (<see cref="Told"/>).
	/// </summary>
	public CPlaythroughPacts Pacts
	{
		get
		{
			Told();
			return _pacts;
		}
	}

	private readonly CPlaythroughPacts _pacts;

	/// <summary>The encirclements, looked at once a day (<see cref="CPlaythroughPockets"/>).</summary>
	public CPlaythroughPockets Pockets { get; }

	private CPlaythroughTable Table(string name, string columns)
	{
		var table = new CPlaythroughTable(name, columns, Store);
		_tables.Add(table);
		return table;
	}

	/// <summary>
	/// The record let go with its game (<c>playthrough.md</c>, section 4.3): every table cleared, so that a column asked
	/// after it has no rows rather than reading a file no longer mapped, and its store's file closed and deleted. The game
	/// records nothing after it.
	/// </summary>
	public void Dispose()
	{
		lock (_leaseLock)
		{
			if (_leases > 0)
			{
				// A reader off the game's threads still reading: let go as it ends.
				_disposeWanted = true;
				return;
			}
		}
		foreach (CPlaythroughTable table in _tables)
		{
			table.Clear();
		}
		Store.Dispose();
	}

	/// <summary>
	/// The record held for a reader on a thread of its own, which the game's leaving does not wait for - a film's sweeps
	/// planned on a worker (<c>video.md</c>): let go by <see cref="Dispose"/> only once every such reader has ended.
	/// </summary>
	public IDisposable Lease()
	{
		lock (_leaseLock)
		{
			_leases++;
		}
		return new CLease(this);
	}

	private readonly object _leaseLock = new();
	private int _leases;
	private bool _disposeWanted;

	/// <summary>A reader's hold on the record (<see cref="Lease"/>).</summary>
	private sealed class CLease : IDisposable
	{
		private CPlaythrough? _record;

		public CLease(CPlaythrough record)
		{
			_record = record;
		}

		public void Dispose()
		{
			CPlaythrough? record = System.Threading.Interlocked.Exchange(ref _record, null);
			if (record is null)
			{
				return;
			}
			bool letGo;
			lock (record._leaseLock)
			{
				record._leases--;
				letGo = record._leases == 0 && record._disposeWanted;
			}
			if (letGo)
			{
				record.Dispose();
			}
		}
	}

	/// <summary>A table by its name, or null.</summary>
	public CPlaythroughTable? TableNamed(string name) => _tables.FirstOrDefault(table => table.Name == name);

	/// <summary>
	/// Whether the game records: an enhanced game's only, and only where the lobby's rule to collect statistics is on
	/// (<c>CGamePlaySettings.CollectStatistics</c>; docs/mechanics/playthrough.md, section 1).
	/// </summary>
	public static bool IsRecording(CGameState state) =>
		state.Rules.Enhanced && state.GamePlay.CollectStatistics && !state.Playthrough.TurnedOff;

	/// <summary>
	/// The record made to follow the game's rule as play begins on a game the lobby set, after its options are the game's
	/// (playthrough.md, section 1): a record the game does not keep is dropped - a save's, its rule turned off - and one it
	/// keeps and has not begun begins now, at the load, as a save with no record's block begins it.
	/// </summary>
	public void FollowRule(CGameState state)
	{
		if (!IsRecording(state))
		{
			if (_begun || Rows > 0)
			{
				Clear();
			}
			return;
		}
		Start(state);
	}

	/// <summary>
	/// That the record began at a load, the game played before it unrecorded - a save with no record's block loaded into a
	/// game that records - rather than as the game was made: kept in the save (<c>began_at_load</c>), so that its pages
	/// call its first day the chronicle's and not the game's start. A save from before 2026-12-04 has no such word.
	/// </summary>
	public bool BeganAtLoad { get; set; }

	/// <summary>
	/// Set by a tool alone (<c>OpenHOI3.SaveCheck ... noplaythrough</c>): an enhanced game that records nothing, to be set
	/// beside one that records - the same game, hour by hour, if recording changes nothing.
	/// </summary>
	public bool TurnedOff { get; set; }

	// ---- What is open between hours: the baseline each hour is set beside, kept or made again on a load ----------------

	private readonly record struct UnitLook(int Owner, int Location, int Parent, int Leader, string Name);

	private bool _begun;
	private Dictionary<int, UnitLook> _units = new();
	private Dictionary<int, UnitLook> _unitsNow = new();
	private Dictionary<int, int> _brigades = new();
	private Dictionary<int, int> _brigadesNow = new();
	private readonly HashSet<int> _removedTold = new();
	private int _sunkSeen;
	private readonly Dictionary<int, (int Rank, int Skill, int Traits, bool Active)> _leaders = new();
	private readonly List<(HashSet<string> Attackers, HashSet<string> Defenders, bool Ended)> _wars = new();
	private readonly Dictionary<(int Country, int Key), int> _countryFacts = new();

	/// <summary>The battles being fought, by the number each was given when first seen, which the battle's rows refer to.</summary>
	private readonly Dictionary<CCombat, int> _battles = new(ReferenceEqualityComparer.Instance);

	/// <summary>The number the next battle is given.</summary>
	public int NextBattle { get; private set; } = 1;

	/// <summary>Strength lost this month, by unit and cause, written as rows at the month's turn.</summary>
	/// <summary>
	/// The month's strength lost, by unit, its owner when it lost it and the cause, until the month's turn writes it: the
	/// owner is taken as the loss happens, as a unit destroyed in the month is gone by its turn and a captured one has
	/// another.
	/// </summary>
	private readonly Dictionary<(int Unit, string Owner, ELossCause Cause), long> _monthLosses = new();

	/// <summary>
	/// Forgets everything: as a save is loaded, before its own history is read (<c>CSaveLoader.ClearUnread</c>). The
	/// baseline is made again from the loaded game as the record starts, and what the save kept of its open hour and day
	/// set back over it.
	/// </summary>
	public void Clear()
	{
		foreach (CPlaythroughTable table in _tables)
		{
			table.Clear();
		}
		Texts.Clear();
		_begun = false;
		BeganAtLoad = false;
		_battles.Clear();
		_monthLosses.Clear();
		_reopened.Clear();
		_leaders.Clear();
		_wars.Clear();
		_sidesAtEntry = null;
		_countryFacts.Clear();
		_reopenedLeaders.Clear();
		_reopenedFacts.Clear();
		_leaderCountries.Clear();
		_reopenedLeaderCountries.Clear();
		_reopenedLosses.Clear();
		_battleLosses.Clear();
		_sideCountries.Clear();
		_reopenedCountries.Clear();
		_battleWars.Clear();
		_shipBattle.Clear();
		_units.Clear();
		_removedTold.Clear();
		_reopenedHour = null;
		Pockets.Clear();
		Pacts.Clear();
		Intel.Clear();
		_brigades.Clear();
		NextBattle = 1;
		ClearDealtAndMissions();
		// As the analysis does: a save with no record's block - one older than the record, or made with it off - kept no
		// land battle's damage of the record's own, until its block says otherwise (land_dealt).
		ReopenedLandDealt = false;
		Analysis.Clear();
		Ships.Clear();
		_monthReinforced.Clear();
		// As the land damage: a save with no record's block kept no month's replacements, until its block says otherwise.
		ReinforcedPartial = true;
		_brigadesRemovedTold.Clear();
	}

	private int Tag(CCountryTag? tag) => Texts.Of(tag?.Value);

	// ---- Each hour --------------------------------------------------------------------------------------------------

	/// <summary>After the hour's passes, the AI's and the removals: what changed in it, and at a day's and a month's turn the day's and month's.</summary>
	public void RunHour(CGameState state, CDate before)
	{
		// The hour's shots were all settled within it; none is kept past it.
		_shots.Clear();
		if (!IsRecording(state))
		{
			return;
		}
		if (!_begun)
		{
			Begin(state);
			return;
		}
		LookAtUnits(state, first: false);
		LookAtBattles(state);
		LookAtWars(state, first: false);
		LookAtSunk(state);
		Pacts.Hour(state);
		if (state.Date != before)
		{
			LookAtLeaders(state, first: false);
			LookAtCountries(state, first: false);
			Pockets.Day(state);
			if (state.Date.Month != before.Month || state.Date.Year != before.Year)
			{
				MonthlySnapshots(state);
			}
			Intel.Day(state, Tag);
		}
	}

	/// <summary>
	/// Whether the hour's look may be read beside the AI's phase (<c>CTick</c>): the record has begun, so the look is an
	/// ordinary one, and the hour turns no day, whose looks read the countries' figures, the leaders and the intelligence
	/// too. Its units, battles, wars, sunk ships and pacts are what an ordinary hour reads.
	/// </summary>
	public bool MayReadHourBeside(CGameState state, CDate before)
	{
		return _begun && state.Date == before && IsRecording(state);
	}

	// ---- The look read aside, checked ------------------------------------------------------------------------------

	/// <summary>
	/// Whether the hour's look read aside is checked (<see cref="BeginLookAside"/>): where what is kept is checked
	/// (<see cref="CGameState.CheckKept"/>, the tool's <c>checkkept</c>), and always in a build for debugging, which is
	/// what the tests run.
	/// </summary>
	public static bool ChecksLookAside(CGameState state)
	{
#if DEBUG
		return true;
#else
		return state.CheckKept;
#endif
	}

	/// <summary>Set while the hour's look runs aside and is checked: nothing but the look's own thread may tell the record anything.</summary>
	private volatile bool _lookAside;

	/// <summary>The thread the look read aside runs on, once it has begun; nought before.</summary>
	private int _lookThread;

	/// <summary>What the look reads as the AI's phase began, set beside the same at the look's own place.</summary>
	private int _lookPrint;

	/// <summary>
	/// On the game's thread, before the hour's look is started aside beside the AI's phase (<c>CTick.RecordBeside</c>),
	/// where it is checked (<see cref="ChecksLookAside"/>): what the look reads taken down, and every telling of the record
	/// from now on until <see cref="EndLookAside"/> - from any thread but the look's own - thrown (<see cref="Told"/>). That is
	/// the rule the look aside stands on: the AI's phase writes nothing the look reads, and tells the record nothing.
	/// </summary>
	public void BeginLookAside(CGameState state)
	{
		_lookPrint = LookPrint(state);
		System.Threading.Volatile.Write(ref _lookThread, 0);
		_lookAside = true;
	}

	/// <summary>The hour's look read aside: <see cref="RunHour"/> on the thread it is called on, which alone may tell the record meanwhile.</summary>
	public void RunHourAside(CGameState state, CDate before)
	{
		System.Threading.Volatile.Write(ref _lookThread, Environment.CurrentManagedThreadId);
		RunHour(state, before);
	}

	/// <summary>
	/// On the game's thread, at the look's own place after the AI's phase and the removals, the look read aside being done:
	/// the tellings let through again, and what the look reads set beside what it read as the phase began - a difference
	/// thrown, as the phase wrote what the look reads and the record's rows hang on when the look came to it. Without
	/// <paramref name="check"/> - the phase having failed - only let through. Nothing where no look aside was begun.
	/// </summary>
	public void EndLookAside(CGameState state, bool check = true)
	{
		if (!_lookAside)
		{
			return;
		}
		_lookAside = false;
		System.Threading.Volatile.Write(ref _lookThread, 0);
		if (check && LookPrint(state) != _lookPrint)
		{
			throw new InvalidOperationException("the playthrough record's hour was read beside the AI's phase, and what it reads "
				+ "- the units, battles, wars, sunk ships or pacts - changed meanwhile (CTick.RecordBeside)");
		}
	}

	/// <summary>
	/// At the head of every telling of the record from the game: thrown where the hour's look runs aside and is checked, and
	/// this is not the look's own thread - the AI's phase, or a thread of it, told the record something while the look read
	/// it (<see cref="BeginLookAside"/>).
	/// </summary>
	private void Told()
	{
		if (_lookAside && Environment.CurrentManagedThreadId != System.Threading.Volatile.Read(ref _lookThread))
		{
			throw new InvalidOperationException("the playthrough record was told of the game while its hour's look ran beside "
				+ "the AI's phase (CTick.RecordBeside): that phase may tell the record nothing");
		}
	}

	/// <summary>
	/// A print of what the ordinary hour's look reads (<see cref="RunHour"/>): every unit's owner, place, superior, leader,
	/// name, an air unit's or fleet's order or a land unit's heading, its brigades and their strength; every battle's
	/// sides, their units and countries; every war's sides; the ships sunk; and the pacts. Equal prints at two times,
	/// within one run, say the look reads the same.
	/// </summary>
	private static int LookPrint(CGameState state)
	{
		var print = new HashCode();
		foreach (CCountry country in state.Countries)
		{
			foreach (CUnit unit in country.AllUnits())
			{
				print.Add(unit.Id);
				print.Add(unit.Owner);
				print.Add(unit.Location);
				print.Add(unit.Parent?.Id ?? 0);
				print.Add(unit.Leader?.Id ?? 0);
				print.Add(unit.Name);
				// An air unit's or fleet's order, a land unit's heading: what the look keeps of each.
				print.Add(HasMissions(unit) ? MissionOf(unit) : (HeadingOf(unit), 0));
				foreach (CSubUnit brigade in unit.SubUnits)
				{
					print.Add(brigade.Id);
					print.Add(brigade.Strength.Raw);
				}
			}
		}
		foreach (CCombat combat in state.Combats)
		{
			print.Add(combat.Province);
			print.Add(combat.Kind);
			foreach (CCombatSide side in new[] { combat.Attacker, combat.Defender })
			{
				print.Add(side.Countries.Count);
				foreach (CUnit unit in side.Units)
				{
					print.Add(unit.Id);
				}
			}
		}
		foreach (CWar war in state.Wars)
		{
			print.Add(war.Attackers.Count);
			foreach (CCountryTag tag in war.Attackers)
			{
				print.Add(tag);
			}
			print.Add(war.Defenders.Count);
			foreach (CCountryTag tag in war.Defenders)
			{
				print.Add(tag);
			}
		}
		print.Add(state.SunkShips.Count);
		CPlaythroughPacts.Print(state, ref print);
		return print.ToHashCode();
	}

	/// <summary>
	/// The game as it stands, set aside without telling anything - the history tells what happens after: called as a new
	/// game is made (<c>CGameStateLoader.LoadStart</c>) and as a save has been loaded whole (<c>CSaveLoader</c>), and else at
	/// the first hour recorded. Nothing where the game does not record or this was done.
	/// </summary>
	public void Start(CGameState state)
	{
		if (IsRecording(state) && !_begun)
		{
			Begin(state);
		}
	}

	private void Begin(CGameState state)
	{
		bool empty = Rows == 0;
		if (empty)
		{
			BeganAtLoad = state.LoadedFromSave;
		}
		LookAtUnits(state, first: true, tellStart: empty);
		LookAtLeaders(state, first: true);
		// A record going on from a save sets its wars beside them as the save had them, before entering took the landless
		// off (KeepSidesAtEntry): those countries' leaving is told at the load, as it would have been had the record begun.
		List<(List<CCountryTag> Attackers, List<CCountryTag> Defenders)>? atEntry = empty ? null : _sidesAtEntry;
		_sidesAtEntry = null;
		LookAtWars(state, first: true, atEntry);
		LookAtCountries(state, first: true);
		TellStart(state, empty);
		_sunkSeen = state.SunkShips.Count;
		Pacts.Begin(state, _reopenedHour);
		SetHourBack(state);
		TellLeftAtEntry(state, atEntry);
		TellWarsFoundOver(state);
		// The battles a loaded save had open keep their numbers; one not found is told as starting now.
		foreach (CCombat combat in state.Combats)
		{
			if (_reopened.FirstOrDefault(open => open.Kind == (int)combat.Kind && open.Province == combat.Province) is { Battle: > 0 } open)
			{
				_battles[combat] = open.Battle;
				continue;
			}
			Battle(state, combat);
		}
		_reopened.Clear();
		SetBattlesBack();
		Analysis.SetBack(_battles);
		Ships.SetBack(_battles);
		// A save from before the record kept land battles' damage: those it had open write the game's count, as then.
		if (!ReopenedLandDealt)
		{
			_legacyLand.UnionWith(_battles.Keys.Where(combat => combat.Kind == ECombatKind.Land));
		}
		// And those a save made since kept as such (legacy_land), so that a second save and load changes nothing.
		_legacyLand.UnionWith(_battles.Where(pair => pair.Key.Kind == ECombatKind.Land && _reopenedLegacy.Contains(pair.Value)).Select(pair => pair.Key));
		_reopenedLegacy.Clear();
		ReopenedLandDealt = true;
		Pockets.Begin(state);
		Intel.Begin(state);
		SetDayBack();
		_begun = true;
	}

	// ---- Units ------------------------------------------------------------------------------------------------------

	/// <summary>
	/// Every unit and brigade set beside the hour before. At the first look nothing is told - but where the record begins
	/// empty (<paramref name="tellStart"/>), every unit and brigade in service is told as made then, so that a unit of the
	/// game's start has its name, type and owner kept like any other.
	/// </summary>
	private void LookAtUnits(CGameState state, bool first, bool tellStart = false)
	{
		long hour = state.TotalHours;
		_unitsNow.Clear();
		_brigadesNow.Clear();
		// The brigades the last look saw that are still here: fewer than it saw, and some are gone.
		int stillHere = 0;
		foreach (CCountry country in state.Countries)
		{
			foreach (CUnit unit in country.AllUnits())
			{
				var look = new UnitLook(Tag(unit.Owner), unit.Location, unit.Parent?.Id ?? 0, unit.Leader?.Id ?? 0, unit.Name);
				_unitsNow[unit.Id] = look;
				LookAtMission(unit, hour, tell: !first || tellStart);
				int heading = HasHeading(unit) ? HeadingOf(unit) : 0;
				if (HasHeading(unit))
				{
					_headingsNow[unit.Id] = heading;
				}
				foreach (CSubUnit brigade in unit.SubUnits)
				{
					_brigadesNow[brigade.Id] = unit.Id;
					bool seen = _brigades.ContainsKey(brigade.Id);
					if (seen)
					{
						stillHere++;
					}
					if ((!first || tellStart) && !seen)
					{
						_brigadeCreated.Add(hour, brigade.Id, unit.Id, look.Owner, Texts.Of(brigade.Type.Key), Texts.Of(brigade.Name));
					}
				}
				if (first && !tellStart)
				{
					continue;
				}
				if (first || !_units.TryGetValue(unit.Id, out UnitLook was))
				{
					string type = unit.SubUnits.Count > 0 ? unit.SubUnits[0].Type.Key : unit.Kind.ToString();
					_unitCreated.Add(hour, unit.Id, look.Owner, (int)unit.Kind, unit.Location, Texts.Of(type), Texts.Of(unit.Name), look.Parent);
					// A unit made with its leader - or in service as the record begins - is told given that leader, as any other.
					if (look.Leader != 0)
					{
						_unitLeader.Add(hour, unit.Id, 0, look.Leader);
					}
					// And setting out as made, where it has a heading: from where it was made, an arrival of no row's.
					if (heading != 0)
					{
						_unitSetOut.Add(hour, unit.Id, heading);
					}
					continue;
				}
				if (was.Owner != look.Owner)
				{
					_unitOwner.Add(hour, unit.Id, was.Owner, look.Owner);
				}
				if (was.Location != look.Location)
				{
					_unitMoved.Add(hour, unit.Id, look.Location);
				}
				// A march that goes straight on from an arrival sets out at that arrival, which unit_moved tells.
				else if (HasHeading(unit) && _headings.GetValueOrDefault(unit.Id) != heading)
				{
					_unitSetOut.Add(hour, unit.Id, heading);
				}
				if (was.Parent != look.Parent)
				{
					_unitParent.Add(hour, unit.Id, was.Parent, look.Parent);
				}
				if (was.Leader != look.Leader)
				{
					_unitLeader.Add(hour, unit.Id, was.Leader, look.Leader);
				}
				if (!ReferenceEquals(was.Name, look.Name) && was.Name != look.Name)
				{
					_unitRenamed.Add(hour, unit.Id, Texts.Of(look.Name));
				}
			}
		}
		if (!first)
		{
			// Gone without the game saying why: every way out of the game tells it (UnitRemoved), so this is the exception.
			foreach ((int id, UnitLook look) in _units)
			{
				if (!_unitsNow.ContainsKey(id) && !_removedTold.Contains(id))
				{
					_unitRemoved.Add(hour, id, look.Owner, look.Location, (int)EUnitRemoval.Unknown, look.Leader);
				}
			}
			foreach ((int brigade, int unit) in _brigadesNow)
			{
				if (_brigades.TryGetValue(brigade, out int was) && was != unit)
				{
					_brigadeMoved.Add(hour, brigade, was, unit);
				}
			}
			if (stillHere < _brigades.Count)
			{
				BrigadesGoneUntold(state, hour);
			}
		}
		_removedTold.Clear();
		_brigadesRemovedTold.Clear();
		(_units, _unitsNow) = (_unitsNow, _units);
		(_brigades, _brigadesNow) = (_brigadesNow, _brigades);
		(_missions, _missionsNow) = (_missionsNow, _missions);
		_missionsNow.Clear();
		(_headings, _headingsNow) = (_headingsNow, _headings);
		_headingsNow.Clear();
	}

	/// <summary>
	/// Told by <c>CCombatRetreat.RemoveFromGame</c>, as a unit goes and while it is whole: why. A unit the history never saw
	/// - made and removed within one hour, a convoy's fleet for a raid - is passed over.
	/// </summary>
	public void UnitRemoved(CGameState state, CUnit unit, EUnitRemoval reason)
	{
		if (!Recorded(state))
		{
			return;
		}
		// Its brigades go with it, each told - a fleet's ships but, which go on the list of the sunk (ship_sunk).
		if (unit.Kind != EUnitKind.Navy)
		{
			foreach (CSubUnit brigade in unit.SubUnits)
			{
				TellBrigadeGone(state, unit, brigade, reason);
			}
		}
		if (!_units.ContainsKey(unit.Id) || !_removedTold.Add(unit.Id))
		{
			return;
		}
		_unitRemoved.Add(state.TotalHours, unit.Id, Tag(unit.Owner), unit.Location, (int)reason, unit.Leader?.Id ?? 0);
		Pockets.UnitRemoved(state, unit, reason);
	}

	/// <summary>Why each unit queued for removal at the hour's end is going (<see cref="CPendingUnitRemovals.Queue"/>).</summary>
	private readonly Dictionary<int, EUnitRemoval> _queued = new();

	public void Queued(int unit, EUnitRemoval reason)
	{
		Told();
		_queued.TryAdd(unit, reason);
	}

	/// <summary>Why a queued unit goes, as it is taken off the queue; <see cref="EUnitRemoval.Unknown"/> where not said.</summary>
	public EUnitRemoval QueuedReason(int unit)
	{
		Told();
		return _queued.Remove(unit, out EUnitRemoval reason) ? reason : EUnitRemoval.Unknown;
	}

	/// <summary>
	/// Whether the game's telling is recorded: the record has begun and the game records. Every telling from the game asks
	/// it first, which is where one from beside the look read aside is thrown (<see cref="Told"/>).
	/// </summary>
	private bool Recorded(CGameState state)
	{
		Told();
		return _begun && IsRecording(state);
	}

	/// <summary>Told where strength is taken off a brigade, ship or air wing, how much and why (<see cref="CStrengthTrace"/>).</summary>
	public void StrengthLost(CGameState state, CSubUnit brigade, long strength, ELossCause cause, CCombat? battle = null)
	{
		if (!Recorded(state))
		{
			return;
		}
		int unit = brigade.Unit?.Id ?? 0;
		string owner = brigade.Unit?.Owner.Value ?? "";
		_monthLosses[(unit, owner, cause)] = _monthLosses.GetValueOrDefault((unit, owner, cause)) + strength;
		// In a battle of the game's - a convoy raid's fight is told as the raid - the loss is the battle's too, by unit, so
		// that its countries' losses are each their own whatever the kind; and a ship's last battle this hour is the one it
		// sank in, if it sinks.
		if (battle is null || battle.IsConvoyBattle || brigade.Unit is not { } lost)
		{
			return;
		}
		int number = Battle(state, battle);
		if (!_battleLosses.TryGetValue(battle, out var units))
		{
			_battleLosses[battle] = units = new Dictionary<int, (int Owner, int Side, long Lost)>();
		}
		(int Owner, int Side, long Lost) was = units.GetValueOrDefault(lost.Id, (Tag(lost.Owner), SideOf(battle, lost), 0L));
		units[lost.Id] = (was.Owner, was.Side, was.Lost + strength);
		if (brigade.Type.Branch == EUnitBranch.Naval)
		{
			_shipBattle[brigade.Id] = number;
		}
	}

	/// <summary>Strength lost in each battle being fought, by unit: its owner, its side and what it lost, until written.</summary>
	private readonly Dictionary<CCombat, Dictionary<int, (int Owner, int Side, long Lost)>> _battleLosses = new(ReferenceEqualityComparer.Instance);

	/// <summary>The battle each ship lost strength in this hour, which a ship sunk this hour sank in. Emptied each hour.</summary>
	private readonly Dictionary<int, int> _shipBattle = new();

	/// <summary>The war each battle being fought belongs to, its number, 0 for none found yet.</summary>
	private readonly Dictionary<CCombat, int> _battleWars = new(ReferenceEqualityComparer.Instance);

	/// <summary>A unit's strength lost in a battle, taken out of what is kept: 0 where it lost none.</summary>
	private long TakeLost(CCombat battle, int unit)
	{
		if (_battleLosses.TryGetValue(battle, out var units) && units.Remove(unit, out var kept))
		{
			return kept.Lost;
		}
		return 0;
	}

	/// <summary>
	/// The war a battle belongs to: the one its two sides' leading countries are on opposite sides of, else the first any
	/// two of its countries are; its number, 0 for none - rebels, a war never declared.
	/// </summary>
	private static int WarOf(CGameState state, CCombat battle)
	{
		var pairs = new List<(CCountryTag, CCountryTag)>();
		if (battle.Attacker.Countries.Count > 0 && battle.Defender.Countries.Count > 0)
		{
			pairs.Add((battle.Attacker.Countries[0], battle.Defender.Countries[0]));
		}
		foreach (CCountryTag attacker in battle.Attacker.Countries)
		{
			foreach (CCountryTag defender in battle.Defender.Countries)
			{
				pairs.Add((attacker, defender));
			}
		}
		foreach ((CCountryTag attacker, CCountryTag defender) in pairs)
		{
			if (Wars.CWarSides.Between(state, attacker, defender) is { } war)
			{
				return state.Wars.IndexOf(war) + 1;
			}
		}
		return 0;
	}

	private void LookAtSunk(CGameState state)
	{
		for (; _sunkSeen < state.SunkShips.Count; _sunkSeen++)
		{
			CSunkShip sunk = state.SunkShips[_sunkSeen];
			_shipSunk.Add(state.TotalHours, sunk.Ship.Id, Tag(sunk.Owner), Texts.Of(sunk.Ship.Type.Key), sunk.Ship.SunkById,
				_shipBattle.GetValueOrDefault(sunk.Ship.Id));
		}
		_shipBattle.Clear();
	}

	// ---- Battles ----------------------------------------------------------------------------------------------------

	/// <summary>A battle's number, given and its start told the first time it is met.</summary>
	private int Battle(CGameState state, CCombat combat)
	{
		if (_battles.TryGetValue(combat, out int number))
		{
			return number;
		}
		number = NextBattle++;
		_battles[combat] = number;
		_battleWars[combat] = WarOf(state, combat);
		(int weather, int temperature, int frozen, int mud, int night, int season) = Weather(state, combat.Province);
		int defenderTheatre = state.Province(combat.Province).TheatreId;
		int attackerTheatre = combat.Attacker.Units.Count > 0 ? state.Province(combat.Attacker.Units[0].Location).TheatreId : 0;
		_battleStarted.Add(state.TotalHours, number, (int)combat.Kind, combat.Province, Strength(combat.Attacker), Strength(combat.Defender),
			weather, temperature, frozen, mud, night, season, attackerTheatre, defenderTheatre);
		return number;
	}

	/// <summary>
	/// A province's weather as it stands: its picture (<see cref="Weather.EWeatherPicture"/>, worked out as the map works
	/// it out, a loaded game's being unset until its first hour), its temperature in thousandths of a degree, its ground's
	/// frost and mud in thousandths, night 1 or 0, and its season (<see cref="CProvince.Climate"/>).
	/// </summary>
	private static (int Picture, int Temperature, int Frozen, int Mud, int Night, int Season) Weather(CGameState state, int province)
	{
		Provinces.CProvince p = state.Province(province);
		return ((int)Sim.Weather.CProvinceWeather.Picture(state, p.Weather), Whole(p.Weather.Temperature.Raw), Whole(p.Weather.Frozen.Raw),
			Whole(p.Weather.Muddyness.Raw), p.IsNight ? 1 : 0, p.Climate);
	}

	/// <summary>Told by <c>CProvinceHands.SetController</c> as a province changes hands, before the change.</summary>
	public void ControllerChanged(CGameState state, Provinces.CProvince province, CCountryTag? from, CCountryTag? to)
	{
		if (Recorded(state))
		{
			_provinceController.Add(state.TotalHours, province.Id, Tag(from), Tag(to));
		}
	}

	/// <summary>A unit's strength, its brigades' together, in thousandths.</summary>
	public static long Strength(CUnit unit)
	{
		long strength = 0;
		foreach (CSubUnit brigade in unit.SubUnits)
		{
			strength += brigade.Strength.Raw;
		}
		return strength;
	}

	private static int Strength(CCombatSide side)
	{
		long strength = 0;
		foreach (CUnit unit in side.Units)
		{
			foreach (CSubUnit brigade in unit.SubUnits)
			{
				strength += brigade.Strength.Raw;
			}
		}
		return (int)Math.Min(strength, int.MaxValue);
	}

	private void LookAtBattles(CGameState state)
	{
		foreach (CCombat combat in state.Combats)
		{
			Battle(state, combat);
			// Each side's countries, and the owner of every unit on it - one whose owner changed in the battle stands on the
			// side as that owner, as a load puts it there (CountriesOf).
			foreach (CCombatSide side in new[] { combat.Attacker, combat.Defender })
			{
				List<int> countries = CountriesOf(side);
				foreach (CUnit unit in side.Units)
				{
					int owner = Tag(unit.Owner);
					if (!countries.Contains(owner))
					{
						countries.Add(owner);
					}
				}
			}
		}
	}

	/// <summary>
	/// The countries each side of each battle being fought fought as, by the record: every country the game put on the side
	/// (<see cref="CCombatSide.Countries"/>), in the order it did, and every owner a unit on it had at an hour's end - kept by
	/// a save with the battles (2026-12-05). The game keeps a side's countries when their units leave, but the original's
	/// save does not, and a load makes them again from the units still on it: so a country whose units had all left before
	/// a save would be no side's at the battle's end after a load, and the record goes by its own list. Of the game's list
	/// the record has taken the first <see cref="SideKept.Taken"/>: all of it in a game played through, and after a load
	/// only what joins after it, the rest being the saved list's already.
	/// </summary>
	private readonly Dictionary<CCombatSide, SideKept> _sideCountries = new(ReferenceEqualityComparer.Instance);

	private sealed class SideKept
	{
		public List<int> Countries { get; } = new();
		public int Taken { get; set; }
	}

	/// <summary>A side's countries by the record (<see cref="_sideCountries"/>), with any the game has put on it since taken.</summary>
	private List<int> CountriesOf(CCombatSide side)
	{
		if (!_sideCountries.TryGetValue(side, out SideKept? kept))
		{
			_sideCountries[side] = kept = new SideKept();
		}
		for (; kept.Taken < side.Countries.Count; kept.Taken++)
		{
			int country = Tag(side.Countries[kept.Taken]);
			if (!kept.Countries.Contains(country))
			{
				kept.Countries.Add(country);
			}
		}
		return kept.Countries;
	}

	/// <summary>A side's countries by the record as <see cref="CountriesOf"/> reads them, changing nothing: for a page.</summary>
	private List<string> CountriesNow(CCombatSide side)
	{
		var countries = new List<string>();
		int taken = 0;
		if (_sideCountries.TryGetValue(side, out SideKept? kept))
		{
			countries.AddRange(kept.Countries.Select(Texts.Text));
			taken = kept.Taken;
		}
		foreach (CCountryTag country in side.Countries.Skip(taken))
		{
			if (!countries.Contains(country.Value))
			{
				countries.Add(country.Value);
			}
		}
		return countries;
	}

	/// <summary>Told by <see cref="CCombatSide.Remove"/> as a unit leaves a battle before its end, its damage still kept.</summary>
	public void LeftBattle(CGameState state, CCombatSide side, CUnit unit)
	{
		// A convoy raid's fight is no battle of the game's - on no list, never finished - and is told as the raid
		// (ConvoyRaided); numbered here, it would stay open for good.
		if (!Recorded(state) || side.Combat.IsConvoyBattle)
		{
			return;
		}
		int battle = Battle(state, side.Combat);
		Took(state, battle, side, unit);
		// A fleet leaving a battle at sea takes its ships' rows with it (battle_ship).
		Ships.Left(state.TotalHours, battle, side.Combat, unit);
	}

	private void Took(CGameState state, int battle, CCombatSide side, CUnit unit)
	{
		// Every battle's damage is the record's own (Shot, Taken; for land ShotAtUnit, TakenUnit, from 2026-12-04) - but a land
		// battle a save from before had open, whose damage up to the save only the game kept (CBattleDamage): that as before.
		Dealt d = TakeDealt(side.Combat, unit.Id);
		if (_legacyLand.Contains(side.Combat))
		{
			CBattleDamage? damage = unit.BattleDamage is { } kept && kept.Combat == side.Combat ? kept : null;
			d = d with
			{
				StrengthDealt = damage?.StrengthDealt ?? 0, StrengthTaken = damage?.StrengthTaken ?? 0,
				OrganisationDealt = damage?.OrganisationDealt ?? 0, OrganisationTaken = damage?.OrganisationTaken ?? 0,
			};
		}
		_battleUnit.Add(state.TotalHours, battle, unit.Id, Tag(unit.Owner), side.IsAttacker ? 1 : 2, unit.Leader?.Id ?? 0,
			Whole(Written(side.Combat, d.StrengthDealt)), Whole(d.StrengthTaken), Whole(Written(side.Combat, d.OrganisationDealt)), Whole(d.OrganisationTaken),
			Whole(TakeLost(side.Combat, unit.Id)));
		WriteBombing(state.TotalHours, battle, side.Combat, unit.Id);
	}

	/// <summary>
	/// Dealt as <c>battle_unit</c> keeps it: a land battle's <see cref="CBattleDamage.Fine"/> times finer than taken, as the
	/// game's own count was kept there before the record's (an older save's rows read the same); any other's in thousandths.
	/// </summary>
	private static long Written(CCombat battle, long dealt) => battle.Kind == ECombatKind.Land ? dealt : dealt / CBattleDamage.Fine;

	/// <summary>
	/// The land battles a save from before 2026-12-04 had open, as it is loaded: their damage up to the save was the game's
	/// alone (<see cref="CBattleDamage"/>, saved), so they write it as before; every other is the record's own.
	/// </summary>
	private readonly HashSet<CCombat> _legacyLand = new(ReferenceEqualityComparer.Instance);

	/// <summary>Set by the save's reader: whether its open part keeps land battles' damage (<c>land_dealt</c>), a save from before not.</summary>
	public bool ReopenedLandDealt { get; set; } = true;

	/// <summary>Told by <see cref="CCombats.Finish"/> as a battle ends, while its units, their damage and its leaders stand.</summary>
	public void BattleEnded(CGameState state, CCombat combat)
	{
		if (!Recorded(state))
		{
			return;
		}
		int battle = Battle(state, combat);
		_battles.Remove(combat);
		long hour = state.TotalHours;
		foreach (CCombatSide side in new[] { combat.Attacker, combat.Defender })
		{
			foreach (CUnit unit in side.Units)
			{
				Took(state, battle, side, unit);
			}
			foreach (int country in CountriesOf(side))
			{
				_battleCountry.Add(hour, battle, country, side.IsAttacker ? 1 : 2);
			}
		}
		_sideCountries.Remove(combat.Attacker);
		_sideCountries.Remove(combat.Defender);
		// A unit that lost strength in it and is on neither side now, nor was told leaving, is written with what it lost -
		// by its id, as a save keeps them, so that a game loaded writes them in the order it would have unsaved.
		// So is one that dealt or took damage in a battle of another kind than land, with it (2026-12-03).
		_battleLosses.Remove(combat, out var left);
		_battleDealt.Remove(combat, out var dealtLeft);
		_shipsHit.Remove(combat);
		bool legacy = _legacyLand.Remove(combat);
		// A legacy land battle's (_legacyLand) as before: those that lost strength, with what they lost alone.
		if (legacy)
		{
			dealtLeft = null;
		}
		foreach (int unit in (left?.Keys ?? Enumerable.Empty<int>()).Union(dealtLeft?.Keys ?? Enumerable.Empty<int>()).OrderBy(id => id))
		{
			Dealt d = dealtLeft is not null && dealtLeft.TryGetValue(unit, out Dealt kept) ? kept : default;
			(int owner, int side, long lost) = left is not null && left.TryGetValue(unit, out var l) ? l : (d.Owner, d.Side, 0L);
			_battleUnit.Add(hour, battle, unit, owner, side, 0, Whole(Written(combat, d.StrengthDealt)), Whole(d.StrengthTaken),
				Whole(Written(combat, d.OrganisationDealt)), Whole(d.OrganisationTaken), Whole(lost));
		}
		WriteBombing(hour, battle, combat, unit: null);
		int war = _battleWars.Remove(combat, out int found) && found > 0 ? found : WarOf(state, combat);
		int winner = !combat.IsConcluded ? 0 : combat.AttackerLost ? 2 : 1;
		var end = Weather(state, combat.Province);
		_battleEnded.Add(hour, battle, (int)combat.Kind, combat.Province,
			CCombatLeaders.HighestRanked(combat.Attacker)?.Id ?? 0, CCombatLeaders.HighestRanked(combat.Defender)?.Id ?? 0,
			winner, Whole(combat.Attacker.Losses.Raw), Whole(combat.Defender.Losses.Raw), war, end.Picture, end.Temperature, end.Night);
		Analysis.Ended(state, combat, battle);
		Ships.Ended(hour, battle, combat);
	}

	/// <summary>
	/// Told by <see cref="CConvoyRaid.Resolve"/>: a convoy raided - fought, its escorts and transports before and after - or
	/// found too strong and left alone. Convoy raids are not battles of the game's list, so this is the history's only sight.
	/// </summary>
	public void ConvoyRaided(CGameState state, CUnit raider, CConvoy convoy, int escortsBefore, int transportsBefore,
		long raiderStrengthBefore, bool beatenOff)
	{
		if (!Recorded(state))
		{
			return;
		}
		long after = 0;
		foreach (CSubUnit brigade in raider.SubUnits)
		{
			after += brigade.Strength.Raw;
		}
		_convoyRaid.Add(state.TotalHours, raider.Id, Tag(raider.Owner), Tag(convoy.Owner), raider.Location, convoy.Start, convoy.End,
			escortsBefore, convoy.Escorts, transportsBefore, convoy.Transports, Whole(raiderStrengthBefore - after), beatenOff ? 1 : 0,
			Wars.CWarSides.Between(state, raider.Owner, convoy.Owner) is { } war ? state.Wars.IndexOf(war) + 1 : 0);
	}

	// ---- Leaders, wars, countries -----------------------------------------------------------------------------------

	private void LookAtLeaders(CGameState state, bool first)
	{
		var active = new HashSet<int>();
		foreach (CCountry country in state.Countries)
		{
			foreach (CLeader leader in country.ActiveLeaders)
			{
				active.Add(leader.Id);
			}
		}
		long hour = state.TotalHours;
		foreach (CLeader leader in state.Leaders.Values)
		{
			var now = (leader.Rank, leader.Skill, leader.Traits.Count, active.Contains(leader.Id));
			if (!first && _leaders.TryGetValue(leader.Id, out var was))
			{
				if (was.Rank != now.Rank)
				{
					_leaderRank.Add(hour, leader.Id, was.Rank, now.Rank);
				}
				if (was.Skill != now.Skill)
				{
					_leaderSkill.Add(hour, leader.Id, was.Skill, now.Skill);
				}
				for (int i = was.Traits; i < now.Count; i++)
				{
					_leaderTrait.Add(hour, leader.Id, Texts.Of(leader.Traits[i].Key));
				}
				if (was.Active && !now.Item4)
				{
					_leaderLeft.Add(hour, leader.Id, Tag(leader.Country));
				}
			}
			_leaders[leader.Id] = now;
			LookAtLeaderCountry(leader, hour, first);
		}
	}

	/// <summary>
	/// A war's number is its place in <see cref="CGameState.Wars"/>, which a war never leaves and the save keeps in order. The
	/// first look takes each war's sides as the baseline, telling nothing - as <paramref name="atEntry"/> has them where given,
	/// the sides as the save had them before entering the game took the landless off (<see cref="TellLeftAtEntry"/>).
	/// </summary>
	private void LookAtWars(CGameState state, bool first, List<(List<CCountryTag> Attackers, List<CCountryTag> Defenders)>? atEntry = null)
	{
		long hour = state.TotalHours;
		for (int i = 0; i < state.Wars.Count; i++)
		{
			CWar war = state.Wars[i];
			if (i >= _wars.Count)
			{
				_wars.Add((new HashSet<string>(StringComparer.Ordinal), new HashSet<string>(StringComparer.Ordinal), false));
				if (!first)
				{
					_warStarted.Add(hour, i + 1, Tag(war.Attackers.FirstOrDefault()), Tag(war.Defenders.FirstOrDefault()));
				}
			}
			var (attackers, defenders, ended) = _wars[i];
			bool atEntryHeld = first && atEntry is not null && i < atEntry.Count;
			IReadOnlyList<CCountryTag> seenAttackers = atEntryHeld ? atEntry![i].Attackers : war.Attackers;
			IReadOnlyList<CCountryTag> seenDefenders = atEntryHeld ? atEntry![i].Defenders : war.Defenders;
			Sides(hour, i + 1, seenAttackers, attackers, attacking: true, first);
			Sides(hour, i + 1, seenDefenders, defenders, attacking: false, first);
			// Told here where no country's leaving was told as it left (LeftWar): how, not known.
			if (!ended && (seenAttackers.Count == 0 || seenDefenders.Count == 0))
			{
				if (!first)
				{
					_warEnded.Add(hour, i + 1, (int)ESettlement.Unknown, 0, 0);
				}
				_wars[i] = (attackers, defenders, true);
			}
		}
	}

	private void Sides(long hour, int war, IReadOnlyList<CCountryTag> now, HashSet<string> before, bool attacking, bool first)
	{
		foreach (CCountryTag tag in now)
		{
			if (before.Add(tag.Value) && !first)
			{
				_warSide.Add(hour, war, Texts.Of(tag.Value), attacking ? 1 : 0, 1, 0, 0);
			}
		}
		if (before.Count == now.Count)
		{
			return;
		}
		foreach (string tag in before.Where(tag => !now.Any(other => other.Value == tag)).ToList())
		{
			before.Remove(tag);
			if (!first)
			{
				_warSide.Add(hour, war, Texts.Of(tag), attacking ? 1 : 0, 0, (int)ESettlement.Unknown, 0);
			}
		}
	}

	/// <summary>Each war's sides as a loaded save had them, kept as the game is entered (<see cref="KeepSidesAtEntry"/>), and the hour.</summary>
	private List<(List<CCountryTag> Attackers, List<CCountryTag> Defenders)>? _sidesAtEntry;
	private long _sidesAtEntryHour;

	/// <summary>
	/// Told by <c>CSaveLoader</c> as a loaded game is entered, just before <see cref="CWarSides.RemoveLandless"/>: each war's
	/// sides as the save had them. The record, not yet going on, is told of nobody's leaving there; where it goes on from
	/// the save's rows, it sets its wars beside these as it starts, at the same hour, and tells the leaving then
	/// (<see cref="TellLeftAtEntry"/>). Nothing is saved: a second load finds the sides as the first left them.
	/// </summary>
	public void KeepSidesAtEntry(CGameState state)
	{
		_sidesAtEntry = _begun ? null : state.Wars.Select(war => (war.Attackers.ToList(), war.Defenders.ToList())).ToList();
		_sidesAtEntryHour = state.TotalHours;
	}

	/// <summary>
	/// The countries entering a loaded game took off its wars - each owning no land, not in exile - told as left at the load,
	/// as <see cref="LeftWar"/> would have told them had the record been going on: in the order the entry takes them, a
	/// country's every war before the next country's, how and by whom not known, and a war's end where its leaving emptied
	/// a side. Only those the record had on a side; nothing where it starts empty or no sides were kept at this hour.
	/// </summary>
	private void TellLeftAtEntry(CGameState state, List<(List<CCountryTag> Attackers, List<CCountryTag> Defenders)>? atEntry)
	{
		if (atEntry is null || _sidesAtEntryHour != state.TotalHours)
		{
			return;
		}
		long hour = state.TotalHours;
		int count = Math.Min(Math.Min(atEntry.Count, _wars.Count), state.Wars.Count);
		// Each war's sides as the entry leaves them country by country, so that the leaving that emptied a side ends the war.
		var left = atEntry.Take(count).Select(sides => (Attackers: sides.Attackers.Count, Defenders: sides.Defenders.Count)).ToList();
		foreach (CCountry country in state.Countries)
		{
			for (int i = 0; i < count; i++)
			{
				CWar war = state.Wars[i];
				bool attacking = atEntry[i].Attackers.Contains(country.Tag) && !war.Attackers.Contains(country.Tag);
				if (!attacking && !(atEntry[i].Defenders.Contains(country.Tag) && !war.Defenders.Contains(country.Tag)))
				{
					continue;
				}
				left[i] = attacking ? (left[i].Attackers - 1, left[i].Defenders) : (left[i].Attackers, left[i].Defenders - 1);
				var (attackers, defenders, ended) = _wars[i];
				if (!(attacking ? attackers : defenders).Remove(country.Tag.Value))
				{
					continue;
				}
				_warSide.Add(hour, i + 1, Tag(country.Tag), attacking ? 1 : 0, 0, (int)ESettlement.Unknown, 0);
				if (!ended && (left[i].Attackers == 0 || left[i].Defenders == 0))
				{
					_warEnded.Add(hour, i + 1, (int)ESettlement.Unknown, Tag(country.Tag), 0);
					_wars[i] = (attackers, defenders, true);
				}
			}
		}
	}

	/// <summary>
	/// Each war the record holds as over - a side empty as it began or went on from a save - with no end of its own told: its
	/// end written now, as found over before the record (<see cref="ESettlement.BeforeRecord"/>), so that every page asking
	/// whether a war is over is answered, and none tells a day it ended. Once a war: a second load finds its end told.
	/// </summary>
	private void TellWarsFoundOver(CGameState state)
	{
		int column = _warEnded.ColumnOf("war");
		for (int i = 0; i < _wars.Count && i < state.Wars.Count; i++)
		{
			if (_wars[i].Ended && _warEnded.Where(column, i + 1).Count == 0)
			{
				_warEnded.Add(state.TotalHours, i + 1, (int)ESettlement.BeforeRecord, 0, 0);
			}
		}
	}

	// ---- How wars are left and land changes owner -------------------------------------------------------------------

	/// <summary>What the game is doing, innermost last, with its two parties: each one's "by" is the other.</summary>
	private readonly List<(ESettlement How, CCountryTag? First, CCountryTag? Second)> _settling = new();

	/// <summary>
	/// Told by what may end a war or move land - a peace, a capitulation, an annexation, a puppet made, a release, a
	/// script's effect - for as long as it runs: how a war left or a province given away in it was, and to whom. Disposed,
	/// it is done; the innermost tells. Nothing where the game does not record.
	/// </summary>
	public CPlaythroughSettling Settling(CGameState state, ESettlement how, CCountryTag? first = null, CCountryTag? second = null)
	{
		Told();
		if (!IsRecording(state))
		{
			return default;
		}
		_settling.Add((how, first, second));
		return new CPlaythroughSettling(this);
	}

	internal void EndSettling()
	{
		if (_settling.Count > 0)
		{
			_settling.RemoveAt(_settling.Count - 1);
		}
	}

	/// <summary>
	/// How a country is leaving or losing what it is, and to whom: the other party of what the game is doing - the
	/// innermost, but a script's effect run inside something else is that something's: a war goal's <c>on_completion</c>
	/// ending the war in a capitulation is the capitulation.
	/// </summary>
	private (ESettlement How, CCountryTag? By) SettlingOf(CCountryTag party)
	{
		if (_settling.Count == 0)
		{
			return (ESettlement.Unknown, null);
		}
		int at = _settling.FindLastIndex(settling => settling.How != ESettlement.Script);
		var (how, first, second) = _settling[at >= 0 ? at : _settling.Count - 1];
		return (how, first == party ? second : first);
	}

	/// <summary>
	/// Told by <see cref="CWarSides.Leave"/> as a country leaves a war, after it has: its leaving told now, how and to whom,
	/// and the war's end where its side is empty. A war the record has not yet looked at - begun this hour - is left to the
	/// hour's look, which tells its sides as it finds them.
	/// </summary>
	public void LeftWar(CGameState state, CWar war, CCountryTag tag, bool attacking)
	{
		if (!Recorded(state))
		{
			return;
		}
		int index = state.Wars.IndexOf(war);
		if (index < 0 || index >= _wars.Count)
		{
			return;
		}
		var (attackers, defenders, ended) = _wars[index];
		if (!(attacking ? attackers : defenders).Remove(tag.Value))
		{
			return;
		}
		(ESettlement how, CCountryTag? by) = SettlingOf(tag);
		long hour = state.TotalHours;
		_warSide.Add(hour, index + 1, Tag(tag), attacking ? 1 : 0, 0, (int)how, Tag(by));
		if (!ended && (war.Attackers.Count == 0 || war.Defenders.Count == 0))
		{
			_warEnded.Add(hour, index + 1, (int)how, Tag(tag), Tag(by));
			_wars[index] = (attackers, defenders, true);
		}
	}

	/// <summary>Told by <c>CProvinceHands.ChangeOwner</c> as a province's owner changes, after it has, and how.</summary>
	public void OwnerChanged(CGameState state, Provinces.CProvince province, CCountryTag? from, CCountryTag to)
	{
		if (Recorded(state))
		{
			_provinceOwner.Add(state.TotalHours, province.Id, Tag(from), Tag(to), (int)SettlingOf(to).How);
		}
	}

	/// <summary>
	/// Told by <see cref="CSurrender.RunDaily(CGameState, CCountry)"/> as a country surrenders, before its capitulation: to
	/// whom, in which war, and what brought it - the share of its cores' victory points occupied, in thousandths, and its
	/// national unity, in thousandths of a point.
	/// </summary>
	public void Surrendered(CGameState state, CCountry country, CCountry victor)
	{
		if (Recorded(state))
		{
			int war = CWarSides.Between(state, victor.Tag, country.Tag) is { } fought ? state.Wars.IndexOf(fought) + 1 : 0;
			_surrender.Add(state.TotalHours, Tag(country.Tag), Tag(victor.Tag), war, Whole(CSurrender.Occupied(country)),
				Whole(country.NationalUnity.Raw));
		}
	}

	// The facts kept per country, by a key that is a text's number: a post, a law's group, a technology, or one of these.
	private const string FactionKey = " faction";
	private const string OverlordKey = " overlord";
	private const string CapitalKey = " capital";

	private void LookAtCountries(CGameState state, bool first)
	{
		long hour = state.TotalHours;
		foreach (CCountry country in state.Countries)
		{
			int tag = Tag(country.Tag);
			foreach ((EFact kind, string key, int now) in Facts(country))
			{
				if (!Changed(tag, key, now, out int was) || first)
				{
					continue;
				}
				switch (kind)
				{
					case EFact.Minister:
						_minister.Add(hour, tag, Texts.Of(key), now, was);
						break;
					case EFact.Law:
						_law.Add(hour, tag, Texts.Of(key), now, was);
						break;
					case EFact.Technology when now > 0:
						_technology.Add(hour, tag, Texts.Of(key), now);
						break;
					case EFact.Faction:
						_faction.Add(hour, tag, was, now);
						break;
					case EFact.Overlord:
						_overlord.Add(hour, tag, was, now);
						break;
					case EFact.Capital:
						_capitalMoved.Add(hour, tag, was, now);
						break;
				}
			}
		}
	}

	private enum EFact
	{
		Minister,
		Law,
		Technology,
		Faction,
		Overlord,
		Capital,
	}

	/// <summary>
	/// What the day's pass sets beside the day before of a country: each post's minister, each group's law, each
	/// technology's level, its faction and its overlord - a law, a faction and an overlord as a text's number.
	/// </summary>
	private IEnumerable<(EFact Kind, string Key, int Now)> Facts(CCountry country)
	{
		foreach ((string post, CMinister minister) in country.Government)
		{
			yield return (EFact.Minister, post, minister.Id);
		}
		foreach ((string group, CLaw law) in country.Laws)
		{
			yield return (EFact.Law, group, Texts.Of(law.Name));
		}
		foreach ((string technology, int level) in country.TechnologyLevels)
		{
			yield return (EFact.Technology, technology, level);
		}
		yield return (EFact.Faction, FactionKey, Texts.Of(country.Faction));
		yield return (EFact.Overlord, OverlordKey, Tag(country.Overlord));
		yield return (EFact.Capital, CapitalKey, country.Capital);
	}

	/// <summary>Whether a country's fact is other than it was, kept as it is now; what it was, 0 where none.</summary>
	private bool Changed(int country, string key, int now, out int was)
	{
		var where = (country, Texts.Of(key));
		bool known = _countryFacts.TryGetValue(where, out was);
		if (known && was == now)
		{
			return false;
		}
		_countryFacts[where] = now;
		return true;
	}

	/// <summary>Told by <see cref="CAnnexation.Annex"/>.</summary>
	public void Annexed(CGameState state, CCountry annexed, CCountry by)
	{
		if (Recorded(state))
		{
			_annexed.Add(state.TotalHours, Tag(annexed.Tag), Tag(by.Tag));
		}
	}

	/// <summary>Told as an event fires (<see cref="CGameState.RaiseEventFired"/>).</summary>
	public void EventFired(CGameState state, Script.CEvent fired, Script.CEventScope scope)
	{
		if (Recorded(state))
		{
			_event.Add(state.TotalHours, Tag(scope.Country), fired.Id, scope.Province);
		}
	}

	/// <summary>
	/// Told as an event is answered - a person's choice, the AI's, or the choice made for one left too long
	/// (<see cref="CGameState.RaiseEventAnswered"/>): which option, by its place in the event's list.
	/// </summary>
	public void EventAnswered(CGameState state, Script.CEvent answered, Script.CEventScope scope, int option) =>
		EventAnswered(state, answered, scope, option, EEventAnswerer.Unknown);

	/// <summary>The same, with who answered (<see cref="EEventAnswerer"/>): the column <c>by</c>, from 4 December 2026.</summary>
	public void EventAnswered(CGameState state, Script.CEvent answered, Script.CEventScope scope, int option, EEventAnswerer by)
	{
		if (Recorded(state))
		{
			_eventAnswer.Add(state.TotalHours, Tag(scope.Country), answered.Id, option, (int)by);
		}
	}

	/// <summary>
	/// Told as a decision is taken (<see cref="CGameState.RaiseDecisionTaken"/>), with who took it (<see cref="EDecisionTaker"/>):
	/// the column <c>by</c>, from 5 December 2026.
	/// </summary>
	public void DecisionTaken(CGameState state, Script.CDecision taken, Script.CEventScope scope, EDecisionTaker by)
	{
		if (Recorded(state))
		{
			_decision.Add(state.TotalHours, Tag(scope.Country), Texts.Of(taken.Name), (int)by);
		}
	}

	// ---- Monthly ----------------------------------------------------------------------------------------------------

	private void MonthlySnapshots(CGameState state)
	{
		long hour = state.TotalHours;
		// Every theatre: whose, how much land, its headquarters, the province it would be named after (the HQ's naming:
		// the most victory points), and whether it faces an enemy.
		foreach (Theatres.CTheatre theatre in state.Theatres.Values)
		{
			int named = 0, best = -1;
			foreach (int province in theatre.Provinces)
			{
				if (state.Province(province).Points > best)
				{
					(named, best) = (province, state.Province(province).Points);
				}
			}
			_theatreMonth.Add(hour, Tag(theatre.Country), theatre.Id, theatre.Provinces.Count, theatre.Headquarters, named, theatre.IsHot ? 1 : 0);
		}
		// Written at the month's turn, the rows are the month before's: a page counts them to the month they close.
		foreach (((int unit, string ownerTag, ELossCause cause), long strength) in _monthLosses)
		{
			int owner = ownerTag.Length > 0 ? Texts.Of(ownerTag) : _units.TryGetValue(unit, out UnitLook look) ? look.Owner : 0;
			_losses.Add(hour, unit, owner, (int)cause, Whole(strength));
		}
		_monthLosses.Clear();
		WriteReinforced(state, hour);

		var onFront = new Dictionary<(int Country, int Province), int>();
		foreach (Theatres.CTheatre theatre in state.Theatres.Values)
		{
			int country = Tag(theatre.Country);
			for (int front = 0; front < theatre.Fronts.Count; front++)
			{
				Theatres.CFront line = theatre.Fronts[front];
				_frontMonth.Add(hour, country, theatre.Id, front, Tag(line.Enemy), line.IsHot ? 1 : 0, line.Provinces.Count);
				foreach (int province in line.Provinces)
				{
					_frontProvince.Add(hour, country, theatre.Id, front, province);
					onFront.TryAdd((country, province), front);
				}
			}
		}
		foreach (CCountry country in state.Countries)
		{
			int tag = Tag(country.Tag);
			foreach (CUnit unit in country.AllUnits())
			{
				long strength = 0;
				foreach (CSubUnit brigade in unit.SubUnits)
				{
					strength += brigade.Strength.Raw;
				}
				// Its organisation and experience, its brigades' averages in thousandths of a point (2026-12-03).
				_unitMonth.Add(hour, unit.Id, tag, Whole(strength), unit.Location, state.Province(unit.Location).TheatreId,
					onFront.TryGetValue((tag, unit.Location), out int front) ? front : -1,
					Whole(CUnitTotals.AverageOrganisation(unit).Raw), Whole(CUnitTotals.AverageExperience(unit).Raw));
			}
			// A country holding no land - annexed, or not yet risen - has no month: its figures stand still or grow unseen.
			if (state.Stockpile(country) is { } pool && Countries.CCountryLists.OwnedCount(state, country.Tag) > 0)
			{
				// Goods as whole units, not thousandths: a big stockpile's thousandths are past a 32-bit number. Then the home
				// front, in thousandths of a point: unity, dissent, war exhaustion, neutrality as it is and as threat leaves it,
				// the threat felt from the country it fears most and that one, the most any country feels from it; the officer
				// ratio; and the IC's shares, in thousandths of the whole.
				CCountry? feared = state.Country(country.MostThreatening);
				_countryMonth.Add(hour, tag, country.TotalIc, Whole(country.Manpower.Raw), Goods(pool[EGoods.Supplies]), Goods(pool[EGoods.Fuel]),
					Goods(pool[EGoods.Money]), Goods(pool[EGoods.CrudeOil]), Goods(pool[EGoods.Metal]), Goods(pool[EGoods.Energy]),
					Goods(pool[EGoods.RareMaterials]),
					Whole(country.NationalUnity.Raw), Whole(country.Dissent.Raw), Whole(country.WarExhaustion.Raw), Whole(country.Neutrality.Raw),
					Whole(country.EffectiveNeutrality.Raw), feared is null ? 0 : Whole(CGameState.Status(country, feared).Threat.Raw),
					Tag(feared?.Tag), Whole(ThreatPosed(state, country)), Whole(country.OfficerRatio.Raw),
					Share(country, 0), Share(country, 1), Share(country, 2), Share(country, 3), Share(country, 4), Share(country, 5));
				// Each party's popularity, in thousandths of a point: a party of none has no row.
				foreach (Politics.CIdeology ideology in state.Ideologies)
				{
					long popularity = country.Popularity[ideology.Index];
					if (ideology.Index > 0 && ideology.Name.Length > 0 && popularity != 0)
					{
						_partyMonth.Add(hour, tag, Texts.Of(ideology.Name), Whole(popularity));
					}
				}
			}
		}
	}

	/// <summary>A share of a country's IC by its place - lend-lease, consumer goods, production, supplies, reinforcement, upgrades - in thousandths.</summary>
	private static int Share(CCountry country, int index) => Whole(country.ProductionShares[index].ToThousandths().Raw);

	/// <summary>The most threat any country feels from this one, in thousandths of a point.</summary>
	private static long ThreatPosed(CGameState state, CCountry country)
	{
		long most = 0;
		foreach (CCountry other in state.Countries)
		{
			if (other != country && other.Diplomacy.Length > country.Index)
			{
				most = Math.Max(most, CGameState.Status(other, country).Threat.Raw);
			}
		}
		return most;
	}

	private static int Goods(CFixedPoint goods) => Whole(goods.Raw / CFixedPoint.Scale);

	/// <summary>A figure as a 32-bit number, held to its range.</summary>
	private static int Whole(long figure) => (int)Math.Clamp(figure, int.MinValue, int.MaxValue);

	// ---- What stays open over a save --------------------------------------------------------------------------------

	/// <summary>
	/// The battles being fought - each one's number, kind and province - and the month's losses not yet written: what a save
	/// keeps of the history beyond its rows, so that a game saved and loaded records on as it would have
	/// (<c>docs/mechanics/playthrough.md</c>, section 5).
	/// </summary>
	public (IReadOnlyList<(int Battle, int Kind, int Province)> Battles, IReadOnlyList<(int Unit, string Owner, int Cause, long Strength)> Losses) Open()
	{
		var battles = _battles.Select(pair => (pair.Value, (int)pair.Key.Kind, pair.Key.Province)).OrderBy(b => b.Value).ToList();
		var losses = _monthLosses.Select(pair => (pair.Key.Unit, pair.Key.Owner, (int)pair.Key.Cause, pair.Value)).ToList();
		return (battles, losses);
	}

	/// <summary>
	/// A save's open part, read with its rows: the next battle's number, its month's losses, and its battles being fought -
	/// matched by kind and province, one of a kind to a province at most, to the loaded game's own when the history starts
	/// (<see cref="Start"/>), the save's battles being read after this.
	/// </summary>
	public void Reopen(int nextBattle, IEnumerable<(int Battle, int Kind, int Province)> battles,
		IEnumerable<(int Unit, string Owner, int Cause, long Strength)> losses)
	{
		NextBattle = Math.Max(1, nextBattle);
		_reopened.Clear();
		_reopened.AddRange(battles);
		foreach ((int unit, string owner, int cause, long strength) in losses)
		{
			_monthLosses[(unit, owner, (ELossCause)cause)] = strength;
		}
	}

	private readonly List<(int Battle, int Kind, int Province)> _reopened = new();

	/// <summary>
	/// Each battle being fought's war and what its units have lost in it so far: the battle's number, its war, and each
	/// unit's id, owner, side and strength lost - kept by a save with the battles, so a battle saved half fought tells
	/// its whole losses at its end after a load.
	/// </summary>
	public IReadOnlyList<(int Battle, int War, IReadOnlyList<(int Unit, string Owner, int Side, long Lost)> Units)> OpenBattleLosses()
	{
		var open = new List<(int, int, IReadOnlyList<(int, string, int, long)>)>();
		foreach ((CCombat combat, int number) in _battles.OrderBy(pair => pair.Value))
		{
			var units = _battleLosses.TryGetValue(combat, out var kept)
				? kept.OrderBy(pair => pair.Key).Select(pair => (pair.Key, Texts.Text(pair.Value.Owner), pair.Value.Side, pair.Value.Lost)).ToList()
				: new List<(int, string, int, long)>();
			open.Add((number, _battleWars.GetValueOrDefault(combat), units));
		}
		return open;
	}

	/// <summary>
	/// The engagements being fought, read from the game now, as a page needs them before their end writes them: each
	/// one's number, war, countries by side and highest-ranked leaders, in the order they began. Asked only while the game
	/// runs no hours.
	/// </summary>
	public IReadOnlyList<CPlaythroughOpenBattle> OpenBattles(CGameState state)
	{
		var open = new List<CPlaythroughOpenBattle>();
		foreach ((CCombat combat, int number) in _battles.OrderBy(pair => pair.Value))
		{
			var countries = new List<(string, int)>();
			foreach (CCombatSide side in new[] { combat.Attacker, combat.Defender })
			{
				foreach (string country in CountriesNow(side))
				{
					countries.Add((country, side.IsAttacker ? 1 : 2));
				}
			}
			int war = _battleWars.TryGetValue(combat, out int known) && known > 0 ? known : WarOf(state, combat);
			open.Add(new CPlaythroughOpenBattle(number, war, countries,
				CCombatLeaders.HighestRanked(combat.Attacker)?.Id ?? 0, CCombatLeaders.HighestRanked(combat.Defender)?.Id ?? 0));
		}
		return open;
	}

	/// <summary>A save's battles' wars and losses (<see cref="OpenBattleLosses"/>), matched to the game's battles as the record starts.</summary>
	public void ReopenBattleLosses(IEnumerable<(int Battle, int War, IReadOnlyList<(int Unit, string Owner, int Side, long Lost)> Units)> open)
	{
		_reopenedLosses.Clear();
		_reopenedLosses.AddRange(open);
	}

	private readonly List<(int Battle, int War, IReadOnlyList<(int Unit, string Owner, int Side, long Lost)> Units)> _reopenedLosses = new();

	/// <summary>
	/// Each battle being fought's countries by side as the record keeps them (<see cref="_sideCountries"/>): the battle's
	/// number, the side, 1 or 2, and the country, by battle, side and the order they came - kept by a save.
	/// </summary>
	public IReadOnlyList<(int Battle, int Side, string Country)> OpenBattleCountries()
	{
		var open = new List<(int, int, string)>();
		foreach ((CCombat combat, int number) in _battles.OrderBy(pair => pair.Value))
		{
			foreach (CCombatSide side in new[] { combat.Attacker, combat.Defender })
			{
				if (_sideCountries.TryGetValue(side, out SideKept? kept))
				{
					open.AddRange(kept.Countries.Select(country => (number, side.IsAttacker ? 1 : 2, Texts.Text(country))));
				}
			}
		}
		return open;
	}

	/// <summary>A save's battles' countries (<see cref="OpenBattleCountries"/>), set back with its battles as the record starts.</summary>
	public void ReopenBattleCountries(IEnumerable<(int Battle, int Side, string Country)> open)
	{
		_reopenedCountries.Clear();
		_reopenedCountries.AddRange(open);
	}

	private readonly List<(int Battle, int Side, string Country)> _reopenedCountries = new();

	private void SetBattlesBack()
	{
		// Each side's countries as the save kept them; of the game's list, made again from the units on the side, the record
		// takes only what joins after this.
		foreach ((int battle, int on, string country) in _reopenedCountries)
		{
			if (on is not (1 or 2) || _battles.FirstOrDefault(pair => pair.Value == battle).Key is not { } combat)
			{
				continue;
			}
			CCombatSide side = on == 1 ? combat.Attacker : combat.Defender;
			if (!_sideCountries.TryGetValue(side, out SideKept? kept))
			{
				_sideCountries[side] = kept = new SideKept { Taken = side.Countries.Count };
			}
			int tag = Texts.Of(country);
			if (!kept.Countries.Contains(tag))
			{
				kept.Countries.Add(tag);
			}
		}
		_reopenedCountries.Clear();
		foreach ((int battle, int war, var units) in _reopenedLosses)
		{
			if (_battles.FirstOrDefault(pair => pair.Value == battle).Key is not { } combat)
			{
				continue;
			}
			_battleWars[combat] = war;
			if (units.Count > 0)
			{
				_battleLosses[combat] = units.ToDictionary(u => u.Unit, u => (Texts.Of(u.Owner), u.Side, u.Lost));
			}
		}
		_reopenedLosses.Clear();
		SetDealtBack();
	}

	/// <summary>
	/// What the day's pass will set beside the game at the next day's turn, where it is other than the game now: each
	/// leader as it stood at the last turn, and each country's fact as it stood - its value, a text's as its text, or
	/// none, not known then. A save keeps these, so that a game saved within a day tells at its turn what the game would
	/// have told unsaved: a minister changed, a law, a faction joined that morning.
	/// </summary>
	public (IReadOnlyList<(int Leader, int Rank, int Skill, int Traits, bool Active)> Leaders,
		IReadOnlyList<(string Country, string Key, char Kind, string Was)> Facts) OpenDay(CGameState state)
	{
		var leaders = new List<(int, int, int, int, bool)>();
		var facts = new List<(string, string, char, string)>();
		if (!_begun)
		{
			return (leaders, facts);
		}
		var active = new HashSet<int>(state.Countries.SelectMany(country => country.ActiveLeaders).Select(leader => leader.Id));
		foreach (CLeader leader in state.Leaders.Values)
		{
			var now = (leader.Rank, leader.Skill, leader.Traits.Count, active.Contains(leader.Id));
			if (_leaders.TryGetValue(leader.Id, out var was) && was != now)
			{
				leaders.Add((leader.Id, was.Rank, was.Skill, was.Traits, was.Active));
			}
		}
		foreach (CCountry country in state.Countries)
		{
			int tag = Tag(country.Tag);
			foreach ((EFact kind, string key, int now) in Facts(country))
			{
				bool known = _countryFacts.TryGetValue((tag, Texts.Of(key)), out int was);
				if (known && was == now)
				{
					continue;
				}
				bool isText = kind is EFact.Law or EFact.Faction or EFact.Overlord;
				facts.Add((country.Tag.Value, key, !known ? DayUnknown : isText ? DayText : DayNumber,
					!known ? "" : isText ? Texts.Text(was) : was.ToString(System.Globalization.CultureInfo.InvariantCulture)));
			}
		}
		return (leaders, facts);
	}

	/// <summary>A save's open day (<see cref="OpenDay"/>), set back over the loaded game's own when the record starts.</summary>
	public void ReopenDay(IEnumerable<(int Leader, int Rank, int Skill, int Traits, bool Active)> leaders,
		IEnumerable<(string Country, string Key, char Kind, string Was)> facts)
	{
		_reopenedLeaders.Clear();
		_reopenedLeaders.AddRange(leaders);
		_reopenedFacts.Clear();
		_reopenedFacts.AddRange(facts);
	}

	private readonly List<(int Leader, int Rank, int Skill, int Traits, bool Active)> _reopenedLeaders = new();

	private readonly List<(string Country, string Key, char Kind, string Was)> _reopenedFacts = new();

	private void SetDayBack()
	{
		foreach ((int leader, int rank, int skill, int traits, bool active) in _reopenedLeaders)
		{
			_leaders[leader] = (rank, skill, traits, active);
		}
		foreach ((string country, string key, char kind, string was) in _reopenedFacts)
		{
			var where = (Texts.Of(country), Texts.Of(key));
			if (kind == DayText)
			{
				_countryFacts[where] = Texts.Of(was);
			}
			else if (kind == DayNumber && int.TryParse(was, System.Globalization.NumberStyles.Integer,
				System.Globalization.CultureInfo.InvariantCulture, out int number))
			{
				_countryFacts[where] = number;
			}
			else
			{
				_countryFacts.Remove(where);
			}
		}
		_reopenedLeaders.Clear();
		_reopenedFacts.Clear();
		SetLeaderCountriesBack();
	}

	/// <summary>An open day's fact: not known at the last turn, held as a text, held as a number.</summary>
	public const char DayUnknown = 'x', DayText = 't', DayNumber = 'n';

	/// <summary>What the history holds in memory: every table's columns and indexes, and the texts.</summary>
	public long MemoryBytes() => _tables.Sum(table => table.MemoryBytes()) + Texts.MemoryBytes();

	/// <summary>Every row of every table.</summary>
	public long Rows => _tables.Sum(table => (long)table.Count);

	/// <summary>
	/// The number a battle being fought was given - the Wiki's battle page is at it - or 0 for one not numbered yet (one
	/// is at the end of the hour it was first seen in) or over. Read only while no hours run.
	/// </summary>
	public int EngagementOf(CCombat combat) => _battles.GetValueOrDefault(combat);

	/// <summary>
	/// What the hour's look will set beside the game at the next hour, where it is other than the game now: what commands
	/// run since the last hour changed (<see cref="CPlaythroughOpenHour"/>). Empty where nothing did - a save made on the
	/// hour - and where the record has not begun. Asked only while the game runs no hours.
	/// </summary>
	public CPlaythroughOpenHour OpenHour(CGameState state)
	{
		var open = new CPlaythroughOpenHour();
		if (!_begun)
		{
			return open;
		}
		var inGame = new HashSet<int>();
		var brigadesInGame = new HashSet<int>();
		foreach (CCountry country in state.Countries)
		{
			foreach (CUnit unit in country.AllUnits())
			{
				inGame.Add(unit.Id);
				// Found, not given a number: a save writes the record and adds nothing to it.
				var look = new UnitLook(Texts.Find(unit.Owner.Value), unit.Location, unit.Parent?.Id ?? 0, unit.Leader?.Id ?? 0, unit.Name);
				if (!_units.TryGetValue(unit.Id, out UnitLook was))
				{
					open.NewUnits.Add(unit.Id);
				}
				else if (was != look)
				{
					open.Units.Add(Kept(unit.Id, was));
				}
				if (_missions.TryGetValue(unit.Id, out (int Order, int Province) had) && had != MissionOf(unit))
				{
					open.Missions.Add((unit.Id, had.Order, had.Province));
				}
				if (_headings.TryGetValue(unit.Id, out int heading) && heading != HeadingOf(unit))
				{
					open.Headings.Add((unit.Id, heading));
				}
				foreach (CSubUnit brigade in unit.SubUnits)
				{
					brigadesInGame.Add(brigade.Id);
					if (!_brigades.TryGetValue(brigade.Id, out int wasIn))
					{
						open.NewBrigades.Add(brigade.Id);
					}
					else if (wasIn != unit.Id)
					{
						open.Brigades.Add((brigade.Id, wasIn));
					}
				}
			}
		}
		// Gone since, in the look's order: told at the next hour as gone unexplained, unless told as it went.
		foreach ((int id, UnitLook was) in _units)
		{
			if (!inGame.Contains(id))
			{
				open.Units.Add(Kept(id, was));
			}
		}
		open.RemovedTold.AddRange(_removedTold.OrderBy(id => id));
		open.RemovedBrigadesTold.AddRange(_brigadesRemovedTold.OrderBy(id => id));
		foreach ((int brigade, int unit) in _brigades)
		{
			if (!brigadesInGame.Contains(brigade))
			{
				open.Brigades.Add((brigade, unit));
			}
		}
		if (_wars.Count < state.Wars.Count)
		{
			open.Wars = _wars.Count;
		}
		for (int i = 0; i < _wars.Count && i < state.Wars.Count; i++)
		{
			var (attackers, defenders, ended) = _wars[i];
			CWar war = state.Wars[i];
			// Set beside what the first look makes of the war now, in the order it would make it.
			if (!attackers.SequenceEqual(war.Attackers.Select(tag => tag.Value).Distinct())
				|| !defenders.SequenceEqual(war.Defenders.Select(tag => tag.Value).Distinct())
				|| ended != (war.Attackers.Count == 0 || war.Defenders.Count == 0))
			{
				open.WarSides.Add((i + 1, ended, attackers.ToList(), defenders.ToList()));
			}
		}
		open.UnseenSunk = Math.Max(0, state.SunkShips.Count - _sunkSeen);
		Pacts.Open(state, open);
		return open;
	}

	private (int, string, int, int, int, string) Kept(int unit, UnitLook was) =>
		(unit, Texts.Text(was.Owner), was.Location, was.Parent, was.Leader, was.Name);

	/// <summary>A save's open hour (<see cref="OpenHour"/>), set back over the loaded game's own when the record starts.</summary>
	public void ReopenHour(CPlaythroughOpenHour open) => _reopenedHour = open;

	private CPlaythroughOpenHour? _reopenedHour;

	/// <summary>
	/// The open hour a save kept, over the baseline the first look made of the loaded game: the units and brigades it
	/// did not know taken out, the rest as it knew them - a unit gone since put back after those still in the game - the
	/// wars begun since forgotten and the sides as they were, and the ships sunk since left to be seen.
	/// </summary>
	private void SetHourBack(CGameState state)
	{
		if (_reopenedHour is not { } open)
		{
			return;
		}
		_reopenedHour = null;
		if (open.NewUnits.Count > 0 || open.Units.Count > 0)
		{
			var fresh = new HashSet<int>(open.NewUnits);
			var kept = new Dictionary<int, UnitLook>();
			foreach ((int unit, string owner, int location, int parent, int leader, string name) in open.Units)
			{
				kept[unit] = new UnitLook(Texts.Of(owner), location, parent, leader, name);
			}
			// Made again in order, which the units gone unexplained are told in.
			var units = new Dictionary<int, UnitLook>();
			foreach ((int id, UnitLook look) in _units)
			{
				if (!fresh.Contains(id))
				{
					units[id] = kept.Remove(id, out UnitLook was) ? was : look;
				}
			}
			foreach ((int unit, _, _, _, _, _) in open.Units)
			{
				if (kept.Remove(unit, out UnitLook gone))
				{
					units[unit] = gone;
				}
			}
			_units = units;
		}
		_removedTold.UnionWith(open.RemovedTold);
		_brigadesRemovedTold.UnionWith(open.RemovedBrigadesTold);
		// A unit's order as the last look saw it; one it did not see is told with its order as made at the next hour.
		foreach (int unit in open.NewUnits)
		{
			_missions.Remove(unit);
		}
		foreach ((int unit, int order, int province) in open.Missions)
		{
			_missions[unit] = (order, province);
		}
		// A land unit's heading likewise; a save without the list - one from before - keeps the loaded game's.
		foreach (int unit in open.NewUnits)
		{
			_headings.Remove(unit);
		}
		foreach ((int unit, int province) in open.Headings)
		{
			if (_headings.ContainsKey(unit))
			{
				_headings[unit] = province;
			}
		}
		foreach (int brigade in open.NewBrigades)
		{
			_brigades.Remove(brigade);
		}
		foreach ((int brigade, int unit) in open.Brigades)
		{
			_brigades[brigade] = unit;
		}
		if (open.Wars >= 0 && open.Wars < _wars.Count)
		{
			_wars.RemoveRange(open.Wars, _wars.Count - open.Wars);
		}
		foreach ((int war, bool ended, List<string> attackers, List<string> defenders) in open.WarSides)
		{
			if (war >= 1 && war <= _wars.Count)
			{
				_wars[war - 1] = (new HashSet<string>(attackers, StringComparer.Ordinal), new HashSet<string>(defenders, StringComparer.Ordinal), ended);
			}
		}
		_sunkSeen = Math.Max(0, state.SunkShips.Count - open.UnseenSunk);
	}

	// ---- Damage dealt beyond land, bombing, missions, carrying (2026-12-03) -----------------------------------------

	private readonly CPlaythroughTable _bombing, _unitMission, _unitCarried, _shipHit;

	/// <summary>
	/// What a unit dealt and took in a battle of another kind than land, until written with it: its owner and side as first
	/// counted, and what it dealt - strength and organisation, <see cref="CBattleDamage.Fine"/> times finer than taken, as
	/// a land battle's are kept - and what it took, organisation summed over its brigades.
	/// </summary>
	private record struct Dealt(int Owner, int Side, long StrengthDealt, long OrganisationDealt, long StrengthTaken, long OrganisationTaken);

	/// <summary>
	/// The enemy ships each unit's fire has hit in each battle being fought, as (unit, ship) - told once a battle in
	/// <c>ship_hit</c> as the first hit lands, and kept until the battle ends so that it is told no second time
	/// (2026-12-04).
	/// </summary>
	private readonly Dictionary<CCombat, HashSet<(int Unit, int Ship)>> _shipsHit = new(ReferenceEqualityComparer.Instance);

	/// <summary>What each unit has dealt and taken in each battle of another kind than land being fought, by unit.</summary>
	private readonly Dictionary<CCombat, Dictionary<int, Dealt>> _battleDealt = new(ReferenceEqualityComparer.Instance);

	/// <summary>The hour's shots not yet settled, by the brigade, ship or wing they hit: the battle, who fired, what each asked.</summary>
	private readonly Dictionary<int, List<(CCombat Battle, CUnit Attacker, long Strength, long Organisation)>> _shots = new();

	/// <summary>What each unit's bombs took off each battle's province, by kind and target, with its owner as it bombed.</summary>
	private readonly Dictionary<CCombat, Dictionary<(int Unit, EBombingDamage Kind, string Target), (int Owner, long Damage)>> _bombed =
		new(ReferenceEqualityComparer.Instance);

	/// <summary>Each air unit's and fleet's order as the last hour's look saw it, and the look now being made.</summary>
	private Dictionary<int, (int Order, int Province)> _missions = new();
	private Dictionary<int, (int Order, int Province)> _missionsNow = new();

	/// <summary>Each land unit's heading as the last hour's look saw it (<see cref="HeadingOf"/>), and the look now being made.</summary>
	private Dictionary<int, int> _headings = new();
	private Dictionary<int, int> _headingsNow = new();

	private void ClearDealtAndMissions()
	{
		_headings.Clear();
		_headingsNow.Clear();
		_battleDealt.Clear();
		_legacyLand.Clear();
		_reopenedLegacy.Clear();
		ReopenedLandDealt = true;
		_shipsHit.Clear();
		_shots.Clear();
		_bombed.Clear();
		_missions.Clear();
		_missionsNow.Clear();
		_reopenedDealt.Clear();
		_reopenedBombing.Clear();
		_reopenedShips.Clear();
	}

	private static bool Traced(CCombat battle) => battle.Kind != ECombatKind.Land && !battle.IsConvoyBattle;

	/// <summary>
	/// Told by <see cref="CDamageTrace.Shot"/>: a shot of a battle in the air, a bombing or a battle at sea that landed,
	/// what it put on its target's notes and who fired it - kept until the target is settled this hour. A land battle's
	/// are the game's own (<see cref="CBattleDamages"/>), and a convoy raid's fight is told as the raid.
	/// </summary>
	public void Shot(CGameState state, CCombat battle, CUnit attacker, CSubUnit target, long strength, long organisation)
	{
		if (!Recorded(state) || !Traced(battle))
		{
			return;
		}
		if (!_shots.TryGetValue(target.Id, out var shots))
		{
			_shots[target.Id] = shots = new List<(CCombat, CUnit, long, long)>();
		}
		shots.Add((battle, attacker, strength, organisation));
	}

	/// <summary>
	/// Told by <see cref="CDamageTrace.Settled"/> as a brigade, ship or wing is settled in a battle of another kind than land:
	/// what its notes were and what settling really took off it. It is the target's taken in that battle; and it is shared
	/// out to those whose shots this hour hit it, each by its part of the notes - each in the battle it fired in, a wing
	/// hit by fighters and by guns in one hour being settled once - as what each dealt, organisation as its unit's average
	/// (over <paramref name="brigades"/>), as a land battle's is (<see cref="CBattleDamages.Settled"/>). Notes no shot told
	/// of - a province's guns - are no unit's.
	/// </summary>
	public void Taken(CGameState state, CCombat battle, CSubUnit target, long pendingStrength, long pendingOrganisation,
		long strength, long organisation, int brigades)
	{
		if (!Recorded(state) || !Traced(battle))
		{
			return;
		}
		_shots.Remove(target.Id, out var shots);
		// Every ship of a battle at sea is settled each round, hit or not: its figures in the battle (battle_ship, 2026-12-07).
		if (battle.Kind == ECombatKind.Naval && target.Unit is { Kind: EUnitKind.Navy } fleet)
		{
			Ships.Settled(battle, target, fleet, SideOf(battle, fleet), Tag(fleet.Owner), strength, organisation);
		}
		if ((strength <= 0 && organisation <= 0) || target.Unit is not { } unit)
		{
			return;
		}
		Share(state, battle, unit, target, shots, pendingStrength, pendingOrganisation, strength, organisation, brigades);
	}

	/// <summary>
	/// Told by <see cref="CDamageTrace.ShotAtUnit"/>: a shot of a land battle that landed on a unit, which spreads it over its
	/// brigades (<see cref="CCombatDamage.Take"/>), what it asked and who fired it - kept until the unit is settled this hour.
	/// Recorded beside the game's own count (<see cref="CBattleDamages"/>, which keeps one battle a unit for the battle
	/// window's tooltip), so that what a unit dealt is told for each land battle it fought, two at once as well (2026-12-04).
	/// </summary>
	public void ShotAtUnit(CGameState state, CCombat battle, CUnit attacker, CUnit target, long strength, long organisation)
	{
		if (!Recorded(state) || battle.Kind != ECombatKind.Land || battle.IsConvoyBattle)
		{
			return;
		}
		if (!_shots.TryGetValue(target.Id, out var shots))
		{
			_shots[target.Id] = shots = new List<(CCombat, CUnit, long, long)>();
		}
		shots.Add((battle, attacker, strength, organisation));
	}

	/// <summary>
	/// Told by <see cref="CDamageTrace.SettledUnit"/> as a unit is settled in a land battle: its brigades' notes, summed, and
	/// what settling really took off them, summed - shared out as <see cref="Taken"/> shares a ship's or a wing's.
	/// </summary>
	public void TakenUnit(CGameState state, CCombat battle, CUnit unit, long pendingStrength, long pendingOrganisation, long strength, long organisation)
	{
		if (!Recorded(state) || battle.Kind != ECombatKind.Land || battle.IsConvoyBattle)
		{
			return;
		}
		_shots.Remove(unit.Id, out var shots);
		if (strength <= 0 && organisation <= 0)
		{
			return;
		}
		Share(state, battle, unit, null, shots, pendingStrength, pendingOrganisation, strength, organisation, unit.SubUnits.Count);
	}

	/// <summary>
	/// What settling took off a target - a unit's brigade, ship or wing, or a land battle's unit as a whole - its unit's taken
	/// in the battle settling it, shared out to the hour's shots on it by what each asked, each in the battle it was fired in.
	/// </summary>
	private void Share(CGameState state, CCombat battle, CUnit unit, CSubUnit? target, List<(CCombat Battle, CUnit Attacker, long Strength, long Organisation)>? shots,
		long pendingStrength, long pendingOrganisation, long strength, long organisation, int brigades)
	{
		Count(state, battle, unit, (d) => d with { StrengthTaken = d.StrengthTaken + strength, OrganisationTaken = d.OrganisationTaken + organisation });
		if (shots is null)
		{
			return;
		}
		long askedStrength = 0, askedOrganisation = 0;
		foreach (var shot in shots)
		{
			askedStrength += shot.Strength;
			askedOrganisation += shot.Organisation;
		}
		long overStrength = Math.Max(askedStrength, pendingStrength), overOrganisation = Math.Max(askedOrganisation, pendingOrganisation);
		foreach (var shot in shots)
		{
			long dealt = overStrength > 0 ? strength * shot.Strength / overStrength * CBattleDamage.Fine
				+ strength * shot.Strength % overStrength * CBattleDamage.Fine / overStrength : 0;
			long rattled = overOrganisation > 0 && brigades > 0
				? organisation * CBattleDamage.Fine / brigades * shot.Organisation / overOrganisation : 0;
			if (dealt > 0 || rattled > 0)
			{
				Count(state, shot.Battle, shot.Attacker, (d) => d with { StrengthDealt = d.StrengthDealt + dealt, OrganisationDealt = d.OrganisationDealt + rattled });
				// A ship its fire took strength off is a ship it hit: told the first time in the battle, by its id.
				if (dealt > 0 && unit.Kind == EUnitKind.Navy && target is not null)
				{
					HitShip(state, shot.Battle, shot.Attacker, target);
				}
			}
		}
	}

	/// <summary>A unit's figures in a battle, changed: its owner and side taken the first time, as a battle's losses are.</summary>
	private void Count(CGameState state, CCombat battle, CUnit unit, Func<Dealt, Dealt> change)
	{
		Battle(state, battle);
		if (!_battleDealt.TryGetValue(battle, out var units))
		{
			_battleDealt[battle] = units = new Dictionary<int, Dealt>();
		}
		if (!units.TryGetValue(unit.Id, out Dealt was))
		{
			was = new Dealt(Tag(unit.Owner), SideOf(battle, unit), 0, 0, 0, 0);
		}
		units[unit.Id] = change(was);
	}

	/// <summary>
	/// The side a unit fought on in a battle, 1 the attackers', 2 the defenders': the side it is on, or - one that has left
	/// it, its fire or its losses of the hour settled after - the side its owner fought as. Taken as the defenders' for any
	/// unit not on the attackers' list until 2026-12-05, which gave one that left the attackers a second row on the other side.
	/// The countries are the record's (<see cref="CountriesOf"/>), as a load leaves them the same.
	/// </summary>
	private int SideOf(CCombat battle, CUnit unit) =>
		battle.Attacker.Units.Contains(unit) ? 1
		: battle.Defender.Units.Contains(unit) ? 2
		: CountriesOf(battle.Attacker).Contains(Tag(unit.Owner)) && !CountriesOf(battle.Defender).Contains(Tag(unit.Owner)) ? 1 : 2;

	/// <summary>A ship a unit's fire hit in a battle, told in <c>ship_hit</c> the first time it is in that battle.</summary>
	private void HitShip(CGameState state, CCombat battle, CUnit attacker, CSubUnit ship)
	{
		if (!_shipsHit.TryGetValue(battle, out var hit))
		{
			_shipsHit[battle] = hit = new HashSet<(int, int)>();
		}
		if (hit.Add((attacker.Id, ship.Id)))
		{
			_shipHit.Add(state.TotalHours, Battle(state, battle), attacker.Id, ship.Id);
		}
	}

	/// <summary>A unit's figures in a battle, taken out of what is kept: nothing where it has none.</summary>
	private Dealt TakeDealt(CCombat battle, int unit) =>
		_battleDealt.TryGetValue(battle, out var units) && units.Remove(unit, out Dealt kept) ? kept : default;

	/// <summary>
	/// Told by <see cref="CProvinceBombing.Bomb"/> as a wing's bombs take something off the bombing's province: a building's
	/// level, goods lying there or the day's making of them, in thousandths. Summed by unit and target over the bombing,
	/// and written as the unit leaves it or it ends, with its <c>battle_unit</c> row (<c>bombing</c>).
	/// </summary>
	public void Bombed(CGameState state, CCombat bombing, CUnit unit, EBombingDamage kind, string target, long damage)
	{
		if (damage <= 0 || !Recorded(state) || bombing.IsConvoyBattle)
		{
			return;
		}
		Battle(state, bombing);
		if (!_bombed.TryGetValue(bombing, out var done))
		{
			_bombed[bombing] = done = new Dictionary<(int, EBombingDamage, string), (int, long)>();
		}
		var key = (unit.Id, kind, target);
		(int owner, long sum) = done.TryGetValue(key, out var was) ? was : (Tag(unit.Owner), 0L);
		done[key] = (owner, sum + damage);
	}

	/// <summary>A unit's bombing rows of a battle written and forgotten - every unit's, by its number, where none is named.</summary>
	private void WriteBombing(long hour, int battle, CCombat combat, int? unit)
	{
		if (!_bombed.TryGetValue(combat, out var done))
		{
			return;
		}
		var rows = done.Where(pair => unit is null || pair.Key.Unit == unit)
			.OrderBy(pair => pair.Key.Unit).ThenBy(pair => pair.Key.Kind).ThenBy(pair => pair.Key.Target, StringComparer.Ordinal).ToList();
		foreach (var ((id, kind, target), (owner, damage)) in rows)
		{
			_bombing.Add(hour, id, owner, combat.Province, battle, Texts.Of(target), (int)kind, Whole(damage));
			done.Remove((id, kind, target));
		}
		if (done.Count == 0 || unit is null)
		{
			_bombed.Remove(combat);
		}
	}

	/// <summary>
	/// Whether a unit's orders are kept (<c>unit_mission</c>): an air unit's and a fleet's, whose missions are what they do -
	/// a land unit's orders are its moves, which <c>unit_moved</c> keeps (measured 2026-12-03; <c>playthrough.md</c>, section 3).
	/// </summary>
	private static bool HasMissions(CUnit unit) => unit.Kind is EUnitKind.Air or EUnitKind.Navy;

	/// <summary>
	/// An order as kept: its kind and province - but carrier cover's province none, being its carrier's as it sails, which
	/// would be a row at every move (a carrier's group of the base game's 1936-37, 641 rows).
	/// </summary>
	private static (int Order, int Province) MissionOf(CUnit unit) =>
		((int)unit.Order, unit.Order == EUnitOrder.CarrierProtection ? 0 : unit.OrderProvince);

	/// <summary>
	/// Whether a unit's heading is kept (<c>unit_set_out</c>): a land unit's, whose march a map video draws between the
	/// hours it set out and arrived - an air unit's and a fleet's orders are <c>unit_mission</c>'s (2026-12-08).
	/// </summary>
	private static bool HasHeading(CUnit unit) => unit.Kind is not (EUnitKind.Air or EUnitKind.Navy);

	/// <summary>Where a land unit is heading: the first province of its path, the one it is marching into - 0 for none.</summary>
	private static int HeadingOf(CUnit unit) => unit.Path.Count > 0 ? unit.Path[0] : 0;

	/// <summary>An air unit's or fleet's order set beside the last look's, a row where it is other (none as made where it has none).</summary>
	private void LookAtMission(CUnit unit, long hour, bool tell)
	{
		if (!HasMissions(unit))
		{
			return;
		}
		var now = MissionOf(unit);
		_missionsNow[unit.Id] = now;
		var had = _missions.TryGetValue(unit.Id, out var seen) ? seen : (0, 0);
		if (tell && had != now)
		{
			_unitMission.Add(hour, unit.Id, now.Order, now.Province);
		}
	}

	/// <summary>
	/// Told as a land unit boards a fleet or an air unit (<c>CMovement</c>, the load commands) or gets off one
	/// (<see cref="Transport.CTransport.GetOff"/>, <see cref="Transport.CAirTransport.Release"/>): where - the province it
	/// boarded from, the one it comes ashore in - and, getting off, whether it was a landing on an enemy's ground: from the
	/// sea onto land an enemy holds, or dropped on one from the air (<c>unit_carried</c>). A passenger handed to the fleet
	/// its own is merged into is not told.
	/// </summary>
	public void Carried(CGameState state, CUnit unit, CUnit carrier, bool boarded, int province, bool paradropped = false)
	{
		if (!Recorded(state))
		{
			return;
		}
		// Getting off while it still stands at sea: put off on its way ashore, it comes ashore where its way goes on to land;
		// its fleet entering a port (CTransport.Follow), in the port.
		if (!boarded && state.Province(province).IsSea)
		{
			if (unit.Path.Count > 0 && !state.Province(unit.Path[0]).IsSea)
			{
				province = unit.Path[0];
			}
			else if (carrier.Location > 0 && !state.Province(carrier.Location).IsSea)
			{
				province = carrier.Location;
			}
		}
		Provinces.CProvince place = state.Province(province);
		bool landing = !boarded && (paradropped || (carrier.Kind == EUnitKind.Navy && !place.IsSea
			&& Movement.CMovementRules.IsEnemyIn(state, unit.Owner, place.Controller, province)));
		_unitCarried.Add(state.TotalHours, unit.Id, carrier.Id, boarded ? 1 : 0, province, landing ? 1 : 0);
	}

	/// <summary>
	/// What units have dealt and taken in the battles of other kinds than land being fought, and what their bombs have
	/// taken off: each battle's number and each unit's figures, by battle and unit - kept by a save with the battles, so a
	/// battle saved half fought writes its whole at its end after a load.
	/// </summary>
	public (IReadOnlyList<(int Battle, int Unit, string Owner, int Side, long StrengthDealt, long OrganisationDealt, long StrengthTaken, long OrganisationTaken)> Dealt,
		IReadOnlyList<(int Battle, int Unit, string Owner, int Kind, string Target, long Damage)> Bombing) OpenDealt()
	{
		var dealt = new List<(int, int, string, int, long, long, long, long)>();
		var bombing = new List<(int, int, string, int, string, long)>();
		foreach ((CCombat combat, int number) in _battles.OrderBy(pair => pair.Value))
		{
			if (_battleDealt.TryGetValue(combat, out var units))
			{
				dealt.AddRange(units.OrderBy(pair => pair.Key).Select(pair => (number, pair.Key, Texts.Text(pair.Value.Owner), pair.Value.Side,
					pair.Value.StrengthDealt, pair.Value.OrganisationDealt, pair.Value.StrengthTaken, pair.Value.OrganisationTaken)));
			}
			if (_bombed.TryGetValue(combat, out var done))
			{
				bombing.AddRange(done.OrderBy(pair => pair.Key.Unit).ThenBy(pair => pair.Key.Kind).ThenBy(pair => pair.Key.Target, StringComparer.Ordinal)
					.Select(pair => (number, pair.Key.Unit, Texts.Text(pair.Value.Owner), (int)pair.Key.Kind, pair.Key.Target, pair.Value.Damage)));
			}
		}
		return (dealt, bombing);
	}

	/// <summary>A save's open damage and bombing (<see cref="OpenDealt"/>), matched to the game's battles as the record starts.</summary>
	public void ReopenDealt(IEnumerable<(int Battle, int Unit, string Owner, int Side, long StrengthDealt, long OrganisationDealt, long StrengthTaken, long OrganisationTaken)> dealt,
		IEnumerable<(int Battle, int Unit, string Owner, int Kind, string Target, long Damage)> bombing)
	{
		_reopenedDealt.Clear();
		_reopenedDealt.AddRange(dealt);
		_reopenedBombing.Clear();
		_reopenedBombing.AddRange(bombing);
	}

	private readonly List<(int Battle, int Unit, string Owner, int Side, long StrengthDealt, long OrganisationDealt, long StrengthTaken, long OrganisationTaken)> _reopenedDealt = new();

	/// <summary>
	/// The ships each unit's fire has hit in the battles being fought, told already in <c>ship_hit</c>: each battle's
	/// number, the unit and the ship, by battle, unit and ship - kept by a save, so that a ship hit before a save and again
	/// after is told no second time (2026-12-04).
	/// </summary>
	public IReadOnlyList<(int Battle, int Unit, int Ship)> OpenShipsHit()
	{
		var hit = new List<(int, int, int)>();
		foreach ((CCombat combat, int number) in _battles.OrderBy(pair => pair.Value))
		{
			if (_shipsHit.TryGetValue(combat, out var pairs))
			{
				hit.AddRange(pairs.OrderBy(p => p.Unit).ThenBy(p => p.Ship).Select(p => (number, p.Unit, p.Ship)));
			}
		}
		return hit;
	}

	/// <summary>A save's open ships hit (<see cref="OpenShipsHit"/>), set back with its open damage as the record starts.</summary>
	public void ReopenShipsHit(IEnumerable<(int Battle, int Unit, int Ship)> hit)
	{
		_reopenedShips.Clear();
		_reopenedShips.AddRange(hit);
	}

	private readonly List<(int Battle, int Unit, int Ship)> _reopenedShips = new();
	private readonly List<(int Battle, int Unit, string Owner, int Kind, string Target, long Damage)> _reopenedBombing = new();

	private void SetDealtBack()
	{
		CCombat? Of(int battle) => _battles.FirstOrDefault(pair => pair.Value == battle).Key;
		foreach (var d in _reopenedDealt)
		{
			if (Of(d.Battle) is not { } combat)
			{
				continue;
			}
			if (!_battleDealt.TryGetValue(combat, out var units))
			{
				_battleDealt[combat] = units = new Dictionary<int, Dealt>();
			}
			units[d.Unit] = new Dealt(Texts.Of(d.Owner), d.Side, d.StrengthDealt, d.OrganisationDealt, d.StrengthTaken, d.OrganisationTaken);
		}
		foreach (var b in _reopenedBombing)
		{
			if (Of(b.Battle) is not { } combat || !Enum.IsDefined((EBombingDamage)b.Kind))
			{
				continue;
			}
			if (!_bombed.TryGetValue(combat, out var done))
			{
				_bombed[combat] = done = new Dictionary<(int, EBombingDamage, string), (int, long)>();
			}
			done[(b.Unit, (EBombingDamage)b.Kind, b.Target)] = (Texts.Of(b.Owner), b.Damage);
		}
		// The ships hit already told in each battle being fought.
		foreach (var s in _reopenedShips)
		{
			if (Of(s.Battle) is { } combat)
			{
				if (!_shipsHit.TryGetValue(combat, out var hit))
				{
					_shipsHit[combat] = hit = new HashSet<(int, int)>();
				}
				hit.Add((s.Unit, s.Ship));
			}
		}
		_reopenedDealt.Clear();
		_reopenedBombing.Clear();
		_reopenedShips.Clear();
	}

	/// <summary>
	/// Why each land battle went as it did: its factors, shots, tactics and days (<see cref="CPlaythroughBattleAnalysis"/>;
	/// 2026-12-04) - told by the battles, the telling checked as the record's own is (<see cref="Told"/>).
	/// </summary>
	public CPlaythroughBattleAnalysis Analysis
	{
		get
		{
			Told();
			return _analysis;
		}
	}

	private readonly CPlaythroughBattleAnalysis _analysis;

	/// <summary>The land battles being fought and their tallies, by the record's numbers: what a save keeps of them.</summary>
	public IReadOnlyList<(int Battle, CPlaythroughBattleAnalysis.CTally Tally)> OpenAnalysis() => Analysis.OpenTallies(EngagementOf);

	/// <summary>
	/// The land battles being fought that a save from before had open, by the record's numbers in order (<see cref="_legacyLand"/>):
	/// what a save keeps of them (<c>legacy_land</c>), so that they write the game's count at their end however often the game
	/// is saved and loaded before it.
	/// </summary>
	public IReadOnlyList<int> OpenLegacyLand() =>
		_battles.Where(pair => _legacyLand.Contains(pair.Key)).Select(pair => pair.Value).OrderBy(n => n).ToList();

	/// <summary>A save's legacy land battles (<see cref="OpenLegacyLand"/>), matched by number to the game's as the record starts.</summary>
	public void ReopenLegacyLand(IEnumerable<int> battles)
	{
		_reopenedLegacy.Clear();
		_reopenedLegacy.AddRange(battles);
	}

	private readonly List<int> _reopenedLegacy = new();

	/// <summary>The land battles being fought that have no tally, a save from before having had them open, by the record's numbers.</summary>
	public IReadOnlyList<int> OpenPartialAnalysis() => Analysis.PartialBattles(EngagementOf);

	/// <summary>
	/// The ships of the battles at sea being fought and their figures so far, by the record's numbers and by ship: what a
	/// save keeps of them, and what a page shows of an engagement not yet ended - asked while no hours run.
	/// </summary>
	public IReadOnlyList<(int Battle, int Ship, CPlaythroughShipDamage.CShip Figures, string Owner)> OpenShips() => Ships.Open(EngagementOf);

	/// <summary>The battles at sea being fought that keep no ships, a save from before having had them open, by the record's numbers.</summary>
	public IReadOnlyList<int> OpenPartialShips() => Ships.PartialBattles(EngagementOf);

	/// <summary>The tally of the engagement of a number being fought, or null: for a page, asked while no hours run.</summary>
	public CPlaythroughBattleAnalysis.CTally? OpenAnalysisOf(int battle) =>
		_battles.FirstOrDefault(pair => pair.Value == battle).Key is { } combat ? Analysis.Open(combat) : null;

	// ---- Production (2026-12-04) ------------------------------------------------------------------------------------

	private readonly CPlaythroughTable _produced;

	/// <summary>
	/// Told by the production queue as a line delivers a unit to the deployment queue (<c>CBuildQueue</c>): every brigade,
	/// ship or air group of it, by its type, with the unit's id and its own - so that what a country built in its factories is
	/// told apart from what came into service by an event or stood at the start.
	/// </summary>
	/// <param name="upgrade">
	/// A line that builds a brigade again as another type (<c>CBrigadeUpgrades.IsUpgrade</c>): told in <c>produced</c> as
	/// any, but no strength delivered in <c>country_reinforced</c>, the brigade it replaces having left with none lost.
	/// </param>
	public void Produced(CGameState state, CCountry country, CUnit unit, bool upgrade = false)
	{
		if (Recorded(state))
		{
			long delivered = 0;
			foreach (CSubUnit brigade in unit.SubUnits)
			{
				_produced.Add(state.TotalHours, Tag(country.Tag), Texts.Of(brigade.Type.Key), unit.Id, brigade.Id);
				delivered += brigade.Strength.Raw;
			}
			if (!upgrade && delivered > 0)
			{
				Tally(country, unit.Kind, 0, 0, delivered);
			}
		}
	}

	// ---- What a country put back into its units, and every brigade's end (2026-12-04) --------------------------------

	private readonly CPlaythroughTable _countryReinforced, _brigadeRemoved;

	/// <summary>
	/// The month's replacements, by the country that paid for them and the kind of unit they went to: strength brought
	/// back by reinforcement, the manpower it took, and the strength of the units its production lines delivered - written
	/// at the month's turn as <c>country_reinforced</c>, and kept in the save until then.
	/// </summary>
	private readonly Dictionary<(string Country, EUnitKind Kind), (long Strength, long Manpower, long Delivered)> _monthReinforced = new();

	/// <summary>
	/// Whether the month being tallied began before the tally did - a save with no record's block, or one written before
	/// the table was kept, loaded within it - so that its turn writes nothing rather than a part of a month: the Wiki then
	/// reads it as not recorded. Kept in the save while it holds.
	/// </summary>
	public bool ReinforcedPartial { get; private set; }

	/// <summary>The brigades whose leaving was told as they left, since the last look: not told again as gone unexplained.</summary>
	private readonly HashSet<int> _brigadesRemovedTold = new();

	private void Tally(CCountry country, EUnitKind kind, long strength, long manpower, long delivered)
	{
		var key = (country.Tag.Value, kind);
		var was = _monthReinforced.GetValueOrDefault(key);
		_monthReinforced[key] = (was.Strength + strength, was.Manpower + manpower, was.Delivered + delivered);
	}

	/// <summary>
	/// Told by <see cref="CReinforcement.Run"/> once a unit's brigades have been brought back for the day, in the day's
	/// production pass alone (never its count of the need, which a loaded game's entry runs): the strength they gained and
	/// the manpower it took, the game's own <c>ReinforcementManpowerUsed</c> by unit.
	/// </summary>
	public void Reinforced(CGameState state, CCountry country, CUnit unit, long strength, long manpower)
	{
		if (Recorded(state))
		{
			Tally(country, unit.Kind, strength, manpower, 0);
		}
	}

	/// <summary>
	/// Told where a brigade, ship or wing is taken out of a unit that stays - a script's <c>remove_brigade</c>, an upgrade
	/// order, a passenger losing a brigade at sea - while it is still in it. A ship the game puts on the list of the sunk is
	/// told there (<c>ship_sunk</c>) and not here.
	/// </summary>
	public void BrigadeRemoved(CGameState state, CUnit unit, CSubUnit brigade, EUnitRemoval reason)
	{
		if (Recorded(state))
		{
			TellBrigadeGone(state, unit, brigade, reason);
		}
	}

	/// <summary>A brigade the last look saw, told gone once: one made since and gone in the same hour is passed over, as a unit is.</summary>
	private void TellBrigadeGone(CGameState state, CUnit unit, CSubUnit brigade, EUnitRemoval reason)
	{
		if (_brigades.ContainsKey(brigade.Id) && _brigadesRemovedTold.Add(brigade.Id))
		{
			_brigadeRemoved.Add(state.TotalHours, brigade.Id, unit.Id, (int)reason);
		}
	}

	/// <summary>
	/// The brigades the last look saw that are in no unit now and were not told going: gone without the game saying why,
	/// by their id - a ship sunk since the last look is the sunk list's (<c>ship_sunk</c>).
	/// </summary>
	private void BrigadesGoneUntold(CGameState state, long hour)
	{
		var gone = new List<(int Brigade, int Unit)>();
		foreach ((int brigade, int unit) in _brigades)
		{
			if (!_brigadesNow.ContainsKey(brigade) && !_brigadesRemovedTold.Contains(brigade))
			{
				gone.Add((brigade, unit));
			}
		}
		if (gone.Count == 0)
		{
			return;
		}
		var sunk = new HashSet<int>();
		for (int i = Math.Max(0, _sunkSeen); i < state.SunkShips.Count; i++)
		{
			sunk.Add(state.SunkShips[i].Ship.Id);
		}
		foreach ((int brigade, int unit) in gone.OrderBy(g => g.Brigade))
		{
			if (!sunk.Contains(brigade))
			{
				_brigadeRemoved.Add(hour, brigade, unit, (int)EUnitRemoval.Unknown);
			}
		}
	}

	/// <summary>
	/// The month's replacements written at its turn, the month before's as <c>losses</c>' are: every country in the game's
	/// order, a row a kind of unit it put anything into, and a row for its divisions - nought where none - for every country
	/// holding land, so that a month recorded always has rows and a country with none in it replaced nothing.
	/// </summary>
	private void WriteReinforced(CGameState state, long hour)
	{
		if (ReinforcedPartial)
		{
			_monthReinforced.Clear();
			ReinforcedPartial = false;
			return;
		}
		foreach (CCountry country in state.Countries)
		{
			bool holdsLand = Countries.CCountryLists.OwnedCount(state, country.Tag) > 0;
			foreach (EUnitKind kind in Kinds)
			{
				bool kept = _monthReinforced.TryGetValue((country.Tag.Value, kind), out var month);
				if (kept || (kind == EUnitKind.Division && holdsLand))
				{
					_countryReinforced.Add(hour, Tag(country.Tag), (int)kind, Whole(month.Strength), Whole(month.Manpower), Whole(month.Delivered));
				}
			}
		}
		_monthReinforced.Clear();
	}

	private static readonly EUnitKind[] Kinds = Enum.GetValues<EUnitKind>();

	/// <summary>
	/// The month's replacements not yet written, by country and kind, in the tags' order: what a save keeps, so that a month
	/// saved half way writes the whole of it at its turn after a load.
	/// </summary>
	public IReadOnlyList<(string Country, int Kind, long Strength, long Manpower, long Delivered)> OpenReinforced() =>
		_monthReinforced.OrderBy(pair => pair.Key.Country, StringComparer.Ordinal).ThenBy(pair => pair.Key.Kind)
			.Select(pair => (pair.Key.Country, (int)pair.Key.Kind, pair.Value.Strength, pair.Value.Manpower, pair.Value.Delivered)).ToList();

	/// <summary>A save's open replacements (<see cref="OpenReinforced"/>), and whether its month began before the tally did.</summary>
	public void ReopenReinforced(IEnumerable<(string Country, int Kind, long Strength, long Manpower, long Delivered)> open, bool partial)
	{
		_monthReinforced.Clear();
		foreach ((string country, int kind, long strength, long manpower, long delivered) in open)
		{
			if (Enum.IsDefined((EUnitKind)kind))
			{
				_monthReinforced[(country, (EUnitKind)kind)] = (strength, manpower, delivered);
			}
		}
		ReinforcedPartial = partial;
	}

	// ---- Capitals, commanders' countries and the start's technology (2026-12-04) ------------------------------------

	private readonly CPlaythroughTable _capitalMoved, _leaderCountry, _technologyStart;

	/// <summary>Each commander's country as the last day's turn saw it, a text's number: what the next turn sets him beside.</summary>
	private readonly Dictionary<int, int> _leaderCountries = new();

	/// <summary>
	/// What is written as the record begins (<see cref="Begin"/>): where <c>capital_moved</c> holds nothing - a new game, or
	/// the first load of a save from before it was kept - each country's capital as it stands, a row whose <c>from</c> and
	/// <c>to</c> are both it, so that a page knows from which hour the table speaks for every capital; and where the whole
	/// record is empty, each country's technology levels as the record begins (<c>technology_start</c>), what the
	/// <c>technology</c> table's changes are counted from.
	/// </summary>
	private void TellStart(CGameState state, bool empty)
	{
		long hour = state.TotalHours;
		if (_capitalMoved.Count == 0)
		{
			foreach (CCountry country in state.Countries)
			{
				if (country.Capital > 0)
				{
					_capitalMoved.Add(hour, Tag(country.Tag), country.Capital, country.Capital);
				}
			}
		}
		if (!empty)
		{
			return;
		}
		foreach (CCountry country in state.Countries)
		{
			int tag = Tag(country.Tag);
			foreach ((string technology, int level) in country.TechnologyLevels.OrderBy(pair => pair.Key, StringComparer.Ordinal))
			{
				if (level > 0)
				{
					_technologyStart.Add(hour, tag, Texts.Of(technology), level);
				}
			}
		}
	}

	/// <summary>
	/// A commander's country set beside the last day's turn: a change told in <c>leader_country</c>. Nothing in the game
	/// moves a commander to another country today; this keeps the pages exact should anything come to.
	/// </summary>
	private void LookAtLeaderCountry(CLeader leader, long hour, bool first)
	{
		int now = Tag(leader.Country);
		if (!first && _leaderCountries.TryGetValue(leader.Id, out int was) && was != now)
		{
			_leaderCountry.Add(hour, leader.Id, was, now);
		}
		_leaderCountries[leader.Id] = now;
	}

	/// <summary>
	/// The commanders whose country is other now than at the last day's turn, with the country they had then: a save keeps
	/// them, as it keeps the open day's other facts (<see cref="OpenDay"/>).
	/// </summary>
	public IReadOnlyList<(int Leader, string Country)> OpenLeaderCountries(CGameState state)
	{
		var open = new List<(int, string)>();
		if (!_begun)
		{
			return open;
		}
		foreach (CLeader leader in state.Leaders.Values)
		{
			if (_leaderCountries.TryGetValue(leader.Id, out int was) && was != Texts.Find(leader.Country?.Value ?? ""))
			{
				open.Add((leader.Id, Texts.Text(was)));
			}
		}
		return open;
	}

	/// <summary>A save's open commanders' countries, set back over the loaded game's own as the record starts.</summary>
	public void ReopenLeaderCountries(IEnumerable<(int Leader, string Country)> leaders)
	{
		_reopenedLeaderCountries.Clear();
		_reopenedLeaderCountries.AddRange(leaders);
	}

	private readonly List<(int Leader, string Country)> _reopenedLeaderCountries = new();

	private void SetLeaderCountriesBack()
	{
		foreach ((int leader, string country) in _reopenedLeaderCountries)
		{
			_leaderCountries[leader] = Texts.Of(country);
		}
		_reopenedLeaderCountries.Clear();
	}
}
