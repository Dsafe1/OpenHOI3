using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Content.Saves;

/// <summary>
/// An enhanced game's playthrough record in its save (<c>docs/mechanics/playthrough.md</c>, section 5;
/// <c>savegame.md</c>, section 26): a block of ours at the top, <c>openhoi_playthrough</c>, holding for each table that
/// has rows a block of its name with a <c>y</c> for each year - the year, how many rows, and the rows packed
/// (<see cref="CPlaythroughBlock"/>) as a bare word of letters, as the battle record's years are - and the open part: the
/// next battle's number, the battles being fought, the month's losses not yet written, the encirclements followed, and
/// what the next day's turn and the next hour will set beside the game where it is other now (the open day and the open
/// hour), so that a game saved and loaded records on as it would have. A faithful game writes none, its save being the original's key for key.
/// </summary>
public static class CSavePlaythrough
{
	public const string Key = "openhoi_playthrough";
	private const string YearKey = "y";
	private const string NextBattleKey = "next_battle";

	/// <summary>
	/// That the open part keeps land battles' damage as the record's own (2026-12-04): a save without it had the game's count
	/// alone for its open land battles (<c>CBattleDamage</c>), which they then write as before.
	/// </summary>
	private const string LandDealtKey = "land_dealt";
	/// <summary>
	/// The land battles being fought that a save from before <see cref="LandDealtKey"/> had open (2026-12-04): they write the
	/// game's count at their end, and a save made since keeps which they are. Written where there are any.
	/// </summary>
	private const string LegacyLandKey = "legacy_land";

	/// <summary>
	/// That the record began at a load, the game before it unrecorded (<c>CPlaythrough.BeganAtLoad</c>, 2026-12-04): written
	/// where it did; a save without it is read as a record begun with its game.
	/// </summary>
	private const string BeganAtLoadKey = "began_at_load";
	private const string OpenBattlesKey = "open_battles";
	/// <summary>The month's losses as an older save wrote them, with no owner: still read.</summary>
	private const string OpenLossesKey = "open_losses";

	/// <summary>The month's losses: each unit, its owner when it lost, the cause and the strength.</summary>
	private const string OpenMonthLossesKey = "open_month_losses";
	private const string OpenLeadersKey = "open_leaders";
	private const string OpenFactsKey = "open_facts";

	private const string OpenBattleLossesKey = "open_battle_losses";
	private const string BattleKey = "b";
	private const string NextPocketKey = "next_pocket";
	private const string OpenPocketsKey = "open_pockets";
	private const string PocketKey = "p";
	private const string HomeKey = "home_yesterday";
	private const string OpenHourKey = "open_hour";

	/// <summary>Each unit's damage dealt and taken in the battles of other kinds than land being fought (2026-12-03).</summary>
	private const string OpenBattleDealtKey = "open_battle_dealt";

	/// <summary>What each unit's bombs have taken off the bombings being fought (2026-12-03).</summary>
	private const string OpenBombingKey = "open_bombing";

	/// <summary>
	/// The ships each unit's fire has hit in the battles of other kinds than land being fought (2026-12-04), beside
	/// <see cref="OpenBattleDealtKey"/>: a key of its own, that block's entries keeping their length for a save from before.
	/// </summary>
	private const string OpenShipsHitKey = "open_ships_hit";

	/// <summary>
	/// Each battle being fought's countries by side as the record keeps them (2026-12-05): battle, side, country. The
	/// original's save keeps none, a load making them again from the units on each side; a save without this key has its
	/// battles' countries so.
	/// </summary>
	private const string OpenBattleCountriesKey = "open_battle_countries";

	/// <summary>Each commander whose country changed since the last day's turn, and the one he had then (2026-12-04).</summary>
	private const string OpenLeaderCountriesKey = "open_leader_countries";

	/// <summary>
	/// That the month being tallied for <c>country_reinforced</c> is kept whole (<c>yes</c>) or began before the tally did
	/// (<c>partial</c>), its turn writing nothing (2026-12-04): a save without it is one from before, read as partial.
	/// </summary>
	private const string ReinforcedKey = "reinforced";

	/// <summary>
	/// The hour from which the record keeps pacts and what wars' ends gave (<c>CPlaythroughPacts.KeptFrom</c>, 2026-12-04),
	/// written once it does: a save without it is read from its rows - its first pact told standing - as before.
	/// </summary>
	private const string PactsKeptKey = "pacts_kept";

	/// <summary>The month's replacements not yet written: each country, kind of unit, strength, manpower and strength delivered.</summary>
	private const string OpenReinforcedKey = "open_reinforced";

	/// <summary>In the open hour: the brigades told gone since the last look (2026-12-04).</summary>
	private const string RemovedBrigadesToldKey = "removed_brigades_told";

	/// <summary>In the open hour: each land unit's heading as the last look saw it, where it is other now (2026-12-08).</summary>
	private const string HeadingsKey = "headings";

	/// <summary>
	/// The record's block, in an enhanced game that records: none where the record is turned off (the tool's
	/// <c>noplaythrough</c>), which kept no land damage and none of the tallies the block would claim - loaded into a
	/// recording game, such a save's open battles are those of a save with no block (<c>playthrough.md</c>, section 7).
	/// </summary>
	public static void Write(CSaveTextWriter writer, CGameState state)
	{
		if (!CPlaythrough.IsRecording(state))
		{
			return;
		}
		CPlaythrough playthrough = state.Playthrough;
		writer.Begin(Key);
		writer.Int(NextBattleKey, playthrough.NextBattle);
		writer.Bool(LandDealtKey, true);
		if (playthrough.BeganAtLoad)
		{
			writer.Bool(BeganAtLoadKey, true);
		}
		var legacy = playthrough.OpenLegacyLand();
		if (legacy.Count > 0)
		{
			writer.Numbers(LegacyLandKey, legacy.Select(n => (long)n));
		}
		// Each table's years, packed side by side - each block alone, reading the record and changing nothing - and written in
		// their order: the same text as one after another, where deflating them was most of a long game's save, 6.9 s of
		// 8.5 on BlackICE's 1944 save (docs/performance.md, section 23).
		var blocks = new List<(CPlaythroughTable Table, long Year, int First, int End)>();
		foreach (CPlaythroughTable table in playthrough.Tables.Where(table => table.Count > 0))
		{
			int first = 0;
			while (first < table.Count)
			{
				long year = table.Hours[first] / CSaveCombatReports.HoursInYear;
				int end = table.FirstAtOrAfter((year + 1) * CSaveCombatReports.HoursInYear);
				blocks.Add((table, year, first, end));
				first = end;
			}
		}
		var packed = new string[blocks.Count];
		System.Threading.Tasks.Parallel.For(0, blocks.Count, index =>
		{
			(CPlaythroughTable table, _, int first, int end) = blocks[index];
			packed[index] = CSaveStatistics.Letters(CPlaythroughBlock.Pack(table, first, end, playthrough.Texts));
		});
		for (int index = 0; index < blocks.Count; index++)
		{
			(CPlaythroughTable table, long year, int first, int end) = blocks[index];
			if (index == 0 || blocks[index - 1].Table != table)
			{
				writer.Begin(table.Name);
			}
			writer.Words(YearKey, new[] { Whole(year), Whole(end - first), packed[index] });
			if (index == blocks.Count - 1 || blocks[index + 1].Table != table)
			{
				writer.End();
			}
		}
		var (battles, losses) = playthrough.Open();
		if (battles.Count > 0)
		{
			writer.Words(OpenBattlesKey, battles.SelectMany(b => new[] { Whole(b.Battle), Whole(b.Kind), Whole(b.Province) }));
		}
		if (losses.Count > 0)
		{
			writer.Words(OpenMonthLossesKey, losses.SelectMany(l => new[] { Whole(l.Unit), Quote(l.Owner), Whole(l.Cause), Whole(l.Strength) }));
		}
		// Each battle being fought: its number and war, then each unit's id, owner, side and strength lost so far.
		var battleLosses = playthrough.OpenBattleLosses();
		if (battleLosses.Count > 0)
		{
			writer.Begin(OpenBattleLossesKey);
			foreach ((int battle, int war, var units) in battleLosses)
			{
				writer.Words(BattleKey, new[] { Whole(battle), Whole(war) }.Concat(units.SelectMany(u => new[]
					{ Whole(u.Unit), Quote(u.Owner), Whole(u.Side), Whole(u.Lost) })));
			}
			writer.End();
		}
		// And each one's countries by side: battle, side, country.
		var battleCountries = playthrough.OpenBattleCountries();
		if (battleCountries.Count > 0)
		{
			writer.Words(OpenBattleCountriesKey, battleCountries.SelectMany(c => new[] { Whole(c.Battle), Whole(c.Side), Quote(c.Country) }));
		}
		// Each battle of another kind than land being fought: each unit's damage dealt and taken so far, and its bombs'.
		var (dealt, bombing) = playthrough.OpenDealt();
		if (dealt.Count > 0)
		{
			writer.Words(OpenBattleDealtKey, dealt.SelectMany(d => new[] { Whole(d.Battle), Whole(d.Unit), Quote(d.Owner), Whole(d.Side),
				Whole(d.StrengthDealt), Whole(d.OrganisationDealt), Whole(d.StrengthTaken), Whole(d.OrganisationTaken) }));
		}
		if (bombing.Count > 0)
		{
			writer.Words(OpenBombingKey, bombing.SelectMany(b => new[] { Whole(b.Battle), Whole(b.Unit), Quote(b.Owner), Whole(b.Kind),
				Quote(b.Target), Whole(b.Damage) }));
		}
		// And the ships each unit's fire has hit in them, each once: battle, unit, ship.
		var shipsHit = playthrough.OpenShipsHit();
		if (shipsHit.Count > 0)
		{
			writer.Numbers(OpenShipsHitKey, shipsHit.SelectMany(s => new[] { (long)s.Battle, s.Unit, s.Ship }));
		}
		CSaveBattleAnalysis.Write(writer, playthrough);
		CSaveShipDamage.Write(writer, playthrough);
		// The hour pacts are kept from, once they are.
		if (playthrough.Pacts.KeptFrom >= 0)
		{
			writer.Int(PactsKeptKey, playthrough.Pacts.KeptFrom);
		}
		// The month's replacements so far, and whether the month is whole.
		writer.Word(ReinforcedKey, playthrough.ReinforcedPartial ? "partial" : "yes");
		var reinforced = playthrough.OpenReinforced();
		if (reinforced.Count > 0)
		{
			writer.Words(OpenReinforcedKey, reinforced.SelectMany(t => new[] { Quote(t.Country), Whole(t.Kind), Whole(t.Strength),
				Whole(t.Manpower), Whole(t.Delivered) }));
		}
		// The encirclements followed, and the land that was home at the last look, a bit a province.
		CPlaythroughPockets pockets = playthrough.Pockets;
		writer.Int(NextPocketKey, pockets.NextPocket);
		if (pockets.Open.Count > 0)
		{
			writer.Begin(OpenPocketsKey);
			foreach (CPlaythroughPockets.CPocket pocket in pockets.Open)
			{
				// A pocket followed: its number (0 till it has lasted), holder, start, men; as it formed; its land and units;
				// and the divisions lost in it before it counted.
				writer.Begin(PocketKey);
				writer.Int("number", pocket.Number);
				writer.Quoted("country", pocket.Country.Value);
				writer.Int("started", pocket.Started);
				writer.Int("men", pocket.Men);
				writer.Quoted("encircler", pocket.Encircler?.Value ?? "");
				writer.Int("war", pocket.War);
				writer.Int("named", pocket.Named);
				writer.Int("first_provinces", pocket.FirstProvinces);
				writer.Int("first_divisions", pocket.FirstDivisions);
				writer.Int("first_men", pocket.FirstMen);
				writer.Bool("by_sea", pocket.BySea);
				writer.Numbers("provinces", pocket.Provinces.OrderBy(p => p).Select(p => (long)p));
				writer.Numbers("units", pocket.Units.OrderBy(u => u).Select(u => (long)u));
				if (pocket.Lost.Count > 0)
				{
					writer.Words("lost", pocket.Lost.SelectMany(l => new[] { Whole(l.Hour), Whole(l.Unit), Quote(l.Owner.Value), Whole(l.Reason) }));
				}
				// Its land as it formed and at its largest, which its map shows as it ends; a save from before has none.
				if (pocket.FormedLand.Count > 0)
				{
					writer.Numbers("formed_land", pocket.FormedLand.OrderBy(p => p).Select(p => (long)p));
				}
				if (pocket.LargestLand.Count > 0)
				{
					writer.Numbers("largest_land", pocket.LargestLand.OrderBy(p => p).Select(p => (long)p));
					writer.Int("largest_divisions", pocket.LargestDivisions);
					writer.Int("largest_hour", pocket.LargestHour);
				}
				writer.End();
			}
			writer.End();
		}
		if (pockets.HomeYesterday.Count > 0)
		{
			var bits = new byte[pockets.HomeYesterday.Max() / 8 + 1];
			foreach (int province in pockets.HomeYesterday)
			{
				bits[province / 8] |= (byte)(1 << (province % 8));
			}
			writer.Word(HomeKey, CSaveStatistics.Letters(bits));
		}
		var (leaders, facts) = playthrough.OpenDay(state);
		if (leaders.Count > 0)
		{
			writer.Words(OpenLeadersKey, leaders.SelectMany(l => new[]
				{ Whole(l.Leader), Whole(l.Rank), Whole(l.Skill), Whole(l.Traits), l.Active ? "1" : "0" }));
		}
		if (facts.Count > 0)
		{
			// Quoted: a key of the record's own begins with a space, so that no post, law group or technology is named so.
			writer.Words(OpenFactsKey, facts.SelectMany(f => new[] { Quote(f.Country), Quote(f.Key), Quote(f.Kind.ToString()), Quote(f.Was) }));
		}
		var leaderCountries = playthrough.OpenLeaderCountries(state);
		if (leaderCountries.Count > 0)
		{
			writer.Words(OpenLeaderCountriesKey, leaderCountries.SelectMany(l => new[] { Whole(l.Leader), Quote(l.Country) }));
		}
		WriteOpenHour(writer, playthrough.OpenHour(state));
		writer.End();
	}

	/// <summary>
	/// What commands changed since the last hour, which the next hour tells (<see cref="CPlaythroughOpenHour"/>): written
	/// only where there is any, so a save made on the hour - and one from before it was kept - has none, and the loaded
	/// game is then the next hour's baseline.
	/// </summary>
	private static void WriteOpenHour(CSaveTextWriter writer, CPlaythroughOpenHour open)
	{
		if (open.IsEmpty)
		{
			return;
		}
		writer.Begin(OpenHourKey);
		if (open.NewUnits.Count > 0)
		{
			writer.Numbers("new_units", open.NewUnits.Select(u => (long)u));
		}
		if (open.Units.Count > 0)
		{
			// Each unit as the last hour saw it: id, owner, province, higher unit, leader and name.
			writer.Words("units", open.Units.SelectMany(u => new[]
				{ Whole(u.Unit), Quote(u.Owner), Whole(u.Location), Whole(u.Parent), Whole(u.Leader), Quote(u.Name) }));
		}
		if (open.RemovedTold.Count > 0)
		{
			writer.Numbers("removed_told", open.RemovedTold.Select(u => (long)u));
		}
		if (open.NewBrigades.Count > 0)
		{
			writer.Numbers("new_brigades", open.NewBrigades.Select(b => (long)b));
		}
		if (open.Brigades.Count > 0)
		{
			writer.Numbers("brigades", open.Brigades.SelectMany(b => new[] { (long)b.Brigade, b.Unit }));
		}
		if (open.Wars >= 0)
		{
			writer.Int("wars", open.Wars);
		}
		// Each war whose sides the last hour saw otherwise: its number, whether it was over, how many attackers, then the
		// attackers' tags and the defenders'.
		foreach ((int war, bool ended, List<string> attackers, List<string> defenders) in open.WarSides)
		{
			writer.Words("war", new[] { Whole(war), ended ? "1" : "0", Whole(attackers.Count) }
				.Concat(attackers.Select(Quote)).Concat(defenders.Select(Quote)));
		}
		if (open.UnseenSunk > 0)
		{
			writer.Int("sunk", open.UnseenSunk);
		}
		if (open.Missions.Count > 0)
		{
			// Each air unit's and fleet's order as the last hour saw it: id, order and province.
			writer.Numbers("missions", open.Missions.SelectMany(m => new[] { (long)m.Unit, m.Order, m.Province }));
		}
		if (open.RemovedBrigadesTold.Count > 0)
		{
			writer.Numbers(RemovedBrigadesToldKey, open.RemovedBrigadesTold.Select(b => (long)b));
		}
		if (open.Pacts.Count > 0)
		{
			// Each pact the last hour saw and gone since (1), or standing now and unseen (0): kind, countries, seen, start.
			writer.Words("pacts", open.Pacts.SelectMany(p => new[] { Whole((int)p.Kind), Quote(p.Country), Quote(p.Other), p.Seen ? "1" : "0", Whole(p.Since) }));
		}
		if (open.Headings.Count > 0)
		{
			// Each land unit's heading as the last hour saw it: id and province, 0 for none. A list of its own, so that the
			// units' stride stays as older engines read it.
			writer.Numbers(HeadingsKey, open.Headings.SelectMany(h => new[] { (long)h.Unit, h.Province }));
		}
		writer.End();
	}

	/// <summary>A save's open hour read back; what does not read is reported and left out.</summary>
	private static CPlaythroughOpenHour ReadOpenHour(ClausewitzNode node, CSaveReport report)
	{
		var open = new CPlaythroughOpenHour();
		foreach (ClausewitzNode child in node.Children)
		{
			List<string> w = child.IsBlock ? child.Children.Select(entry => entry.Value ?? "").ToList() : new List<string>();
			switch (child.Key)
			{
				case "new_units" when child.IsBlock:
					open.NewUnits.AddRange(Numbers(child).Select(u => (int)u));
					break;
				case "units" when child.IsBlock:
					for (int i = 0; i + 5 < w.Count; i += 6)
					{
						if (int.TryParse(w[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out int unit)
							&& int.TryParse(w[i + 2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int location)
							&& int.TryParse(w[i + 3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int parent)
							&& int.TryParse(w[i + 4], NumberStyles.Integer, CultureInfo.InvariantCulture, out int leader))
						{
							open.Units.Add((unit, w[i + 1], location, parent, leader, w[i + 5]));
						}
						else
						{
							report.Unread(Key, $"{OpenHourKey}, a unit");
						}
					}
					break;
				case "removed_told" when child.IsBlock:
					open.RemovedTold.AddRange(Numbers(child).Select(u => (int)u));
					break;
				case "new_brigades" when child.IsBlock:
					open.NewBrigades.AddRange(Numbers(child).Select(b => (int)b));
					break;
				case "brigades" when child.IsBlock:
					List<long> b = Numbers(child);
					for (int i = 0; i + 1 < b.Count; i += 2)
					{
						open.Brigades.Add(((int)b[i], (int)b[i + 1]));
					}
					break;
				case "wars" when !child.IsBlock:
					if (int.TryParse(child.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int wars))
					{
						open.Wars = wars;
					}
					break;
				case "war" when child.IsBlock:
					if (w.Count < 3 || !int.TryParse(w[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int war)
						|| !int.TryParse(w[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int attackers)
						|| attackers < 0 || 3 + attackers > w.Count)
					{
						report.Unread(Key, $"{OpenHourKey}, a war");
						break;
					}
					open.WarSides.Add((war, w[1] != "0", w.Skip(3).Take(attackers).ToList(), w.Skip(3 + attackers).ToList()));
					break;
				case "sunk" when !child.IsBlock:
					if (int.TryParse(child.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int sunk))
					{
						open.UnseenSunk = sunk;
					}
					break;
				case "missions" when child.IsBlock:
					List<long> m = Numbers(child);
					for (int i = 0; i + 2 < m.Count; i += 3)
					{
						open.Missions.Add(((int)m[i], (int)m[i + 1], (int)m[i + 2]));
					}
					break;
				case RemovedBrigadesToldKey when child.IsBlock:
					open.RemovedBrigadesTold.AddRange(Numbers(child).Select(b => (int)b));
					break;
				case HeadingsKey when child.IsBlock:
					List<long> h = Numbers(child);
					for (int i = 0; i + 1 < h.Count; i += 2)
					{
						open.Headings.Add(((int)h[i], (int)h[i + 1]));
					}
					break;
				case "pacts" when child.IsBlock:
					for (int i = 0; i + 4 < w.Count; i += 5)
					{
						if (int.TryParse(w[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out int kind) && System.Enum.IsDefined(typeof(EPact), kind)
							&& int.TryParse(w[i + 4], NumberStyles.Integer, CultureInfo.InvariantCulture, out int since))
						{
							open.Pacts.Add(((EPact)kind, w[i + 1], w[i + 2], w[i + 3] != "0", since));
						}
						else
						{
							report.Unread(Key, $"{OpenHourKey}, a pact");
						}
					}
					break;
				default:
					report.Unread(Key, $"{OpenHourKey}, {child.Key}");
					break;
			}
		}
		return open;
	}

	/// <summary>The block read back: a year whose letters are no block of its table, or a table not known, is reported and left out.</summary>
	public static void Read(CGameState state, ClausewitzNode node, CSaveReport report)
	{
		// A save that holds a record is a game with the rule on: one written before the record followed the rule
		// (2026-12-04) may say collect=no beside its record, and keeps its Wiki - read after the statistics' block, which
		// the save writes first (playthrough.md, section 7).
		state.GamePlay.CollectStatistics = true;
		CPlaythrough playthrough = state.Playthrough;
		int nextBattle = 1;
		var battles = new List<(int, int, int)>();
		var losses = new List<(int, string, int, long)>();
		var leaders = new List<(int, int, int, int, bool)>();
		var facts = new List<(string, string, char, string)>();
		var leaderCountries = new List<(int, string)>();
		var battleLosses = new List<(int, int, IReadOnlyList<(int, string, int, long)>)>();
		var shipsHit = new List<(int, int, int)>();
		var battleCountries = new List<(int, int, string)>();
		bool landDealt = false;
		var legacyLand = new List<int>();
		var partial = new List<int>();
		int nextPocket = 1;
		var pockets = new List<CPlaythroughPockets.CPocket>();
		var home = new List<int>();
		var dealt = new List<(int, int, string, int, long, long, long, long)>();
		var bombed = new List<(int, int, string, int, string, long)>();
		bool analysisKept = false;
		var analysis = new List<(int, CPlaythroughBattleAnalysis.CTally)>();
		bool shipsKept = false;
		var ships = new List<(int, int, CPlaythroughShipDamage.CShip, string)>();
		var partialShips = new List<int>();
		bool reinforcedWhole = false;
		var reinforced = new List<(string, int, long, long, long)>();
		long? pactsKept = null;
		var buffer = new CPlaythroughBlockBuffer();
		foreach (ClausewitzNode child in node.Children)
		{
			switch (child.Key)
			{
				case ReinforcedKey when !child.IsBlock:
					reinforcedWhole = child.Value == "yes";
					break;
				case PactsKeptKey when !child.IsBlock:
					if (long.TryParse(child.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out long kept) && kept >= 0)
					{
						pactsKept = kept;
					}
					else
					{
						report.Unread(Key, PactsKeptKey);
					}
					break;
				case OpenReinforcedKey when child.IsBlock:
					List<string> rw = child.Children.Select(entry => entry.Value ?? "").ToList();
					for (int i = 0; i + 4 < rw.Count; i += 5)
					{
						if (int.TryParse(rw[i + 1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int kind)
							&& long.TryParse(rw[i + 2], NumberStyles.Integer, CultureInfo.InvariantCulture, out long strength)
							&& long.TryParse(rw[i + 3], NumberStyles.Integer, CultureInfo.InvariantCulture, out long manpower)
							&& long.TryParse(rw[i + 4], NumberStyles.Integer, CultureInfo.InvariantCulture, out long delivered))
						{
							reinforced.Add((rw[i], kind, strength, manpower, delivered));
						}
						else
						{
							report.Unread(Key, $"{OpenReinforcedKey}, a country");
						}
					}
					break;
				case CSaveBattleAnalysis.KeptKey when !child.IsBlock:
					analysisKept = child.Value == "yes";
					break;
				case CSaveBattleAnalysis.OpenKey when child.IsBlock:
					analysis.AddRange(CSaveBattleAnalysis.Read(child, report));
					break;
				case LandDealtKey when !child.IsBlock:
					landDealt = child.Value == "yes";
					break;
				case BeganAtLoadKey when !child.IsBlock:
					playthrough.BeganAtLoad = child.Value == "yes";
					break;
				case LegacyLandKey when child.IsBlock:
					legacyLand.AddRange(Numbers(child).Select(n => (int)n));
					break;
				case CSaveBattleAnalysis.PartialKey when child.IsBlock:
					partial.AddRange(Numbers(child).Select(n => (int)n));
					break;
				case CSaveShipDamage.KeptKey when !child.IsBlock:
					shipsKept = child.Value == "yes";
					break;
				case CSaveShipDamage.OpenKey when child.IsBlock:
					ships.AddRange(CSaveShipDamage.Read(child, report));
					break;
				case CSaveShipDamage.PartialKey when child.IsBlock:
					partialShips.AddRange(Numbers(child).Select(n => (int)n));
					break;
				case NextBattleKey when !child.IsBlock:
					int.TryParse(child.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out nextBattle);
					break;
				case OpenBattlesKey when child.IsBlock:
					List<long> b = Numbers(child);
					for (int i = 0; i + 2 < b.Count; i += 3)
					{
						battles.Add(((int)b[i], (int)b[i + 1], (int)b[i + 2]));
					}
					break;
				case OpenLossesKey when child.IsBlock:
					List<long> l = Numbers(child);
					for (int i = 0; i + 2 < l.Count; i += 3)
					{
						losses.Add(((int)l[i], "", (int)l[i + 1], l[i + 2]));
					}
					break;
				case OpenMonthLossesKey when child.IsBlock:
					List<string> m = child.Children.Select(entry => entry.Value ?? "").ToList();
					for (int i = 0; i + 3 < m.Count; i += 4)
					{
						if (int.TryParse(m[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out int unit)
							&& int.TryParse(m[i + 2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int cause)
							&& long.TryParse(m[i + 3], NumberStyles.Integer, CultureInfo.InvariantCulture, out long strength))
						{
							losses.Add((unit, m[i + 1], cause, strength));
						}
					}
					break;
				case NextPocketKey when !child.IsBlock:
					int.TryParse(child.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out nextPocket);
					break;
				case OpenPocketsKey when child.IsBlock:
					foreach (ClausewitzNode entry in child.Children.Where(e => e.Key == PocketKey && e.IsBlock))
					{
						string Value(string key) => entry.Children.FirstOrDefault(e => e.Key == key && !e.IsBlock)?.Value ?? "";
						long Number(string key) => long.TryParse(Value(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out long n) ? n : 0;
						List<long> List(string key) => entry.Children.FirstOrDefault(e => e.Key == key && e.IsBlock) is { } list ? Numbers(list) : new List<long>();
						if (Value("country").Length == 0)
						{
							report.Unread(Key, $"{OpenPocketsKey}, a pocket");
							continue;
						}
						var pocket = new CPlaythroughPockets.CPocket
						{
							Number = (int)Number("number"), Country = new OpenHOI3.Sim.Countries.CCountryTag(Value("country")), Started = Number("started"),
							Men = Number("men"), Encircler = Value("encircler").Length > 0 ? new OpenHOI3.Sim.Countries.CCountryTag(Value("encircler")) : null,
							War = (int)Number("war"), Named = (int)Number("named"), FirstProvinces = (int)Number("first_provinces"),
							FirstDivisions = (int)Number("first_divisions"), FirstMen = Number("first_men"), BySea = Value("by_sea") == "yes",
							Provinces = new HashSet<int>(List("provinces").Select(p => (int)p)), Units = new HashSet<int>(List("units").Select(u => (int)u)),
							// None in a save from before they were kept: the land as it stands stands in for them (CPocket.Stage).
							FormedLand = new HashSet<int>(List("formed_land").Select(p => (int)p)), LargestLand = new HashSet<int>(List("largest_land").Select(p => (int)p)),
							LargestDivisions = (int)Number("largest_divisions"), LargestHour = Number("largest_hour"),
						};
						if (entry.Children.FirstOrDefault(e => e.Key == "lost" && e.IsBlock) is { } lost)
						{
							List<string> w = lost.Children.Select(e => e.Value ?? "").ToList();
							for (int i = 0; i + 3 < w.Count; i += 4)
							{
								if (long.TryParse(w[i], out long hour) && int.TryParse(w[i + 1], out int unit) && int.TryParse(w[i + 3], out int reason))
								{
									pocket.Lost.Add((hour, unit, new OpenHOI3.Sim.Countries.CCountryTag(w[i + 2]), reason));
								}
							}
						}
						pockets.Add(pocket);
					}
					break;
				case HomeKey when !child.IsBlock:
					if (CSaveStatistics.Bytes(child.Value ?? "") is { } bits)
					{
						for (int i = 0; i < bits.Length * 8; i++)
						{
							if ((bits[i / 8] & (1 << (i % 8))) != 0)
							{
								home.Add(i);
							}
						}
					}
					break;
				case OpenBattleLossesKey when child.IsBlock:
					foreach (ClausewitzNode battle in child.Children.Where(entry => entry.Key == BattleKey && entry.IsBlock))
					{
						List<string> w = battle.Children.Select(entry => entry.Value ?? "").ToList();
						if (w.Count < 2 || !int.TryParse(w[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int number)
							|| !int.TryParse(w[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int war))
						{
							report.Unread(Key, $"{OpenBattleLossesKey}, a battle");
							continue;
						}
						var units = new List<(int, string, int, long)>();
						for (int i = 2; i + 3 < w.Count; i += 4)
						{
							if (int.TryParse(w[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out int unit)
								&& int.TryParse(w[i + 2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int side)
								&& long.TryParse(w[i + 3], NumberStyles.Integer, CultureInfo.InvariantCulture, out long lost))
							{
								units.Add((unit, w[i + 1], side, lost));
							}
						}
						battleLosses.Add((number, war, units));
					}
					break;
				case OpenBattleDealtKey when child.IsBlock:
					List<string> dw = child.Children.Select(entry => entry.Value ?? "").ToList();
					for (int i = 0; i + 7 < dw.Count; i += 8)
					{
						if (int.TryParse(dw[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out int battle)
							&& int.TryParse(dw[i + 1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int unit)
							&& int.TryParse(dw[i + 3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int side)
							&& long.TryParse(dw[i + 4], NumberStyles.Integer, CultureInfo.InvariantCulture, out long strengthDealt)
							&& long.TryParse(dw[i + 5], NumberStyles.Integer, CultureInfo.InvariantCulture, out long organisationDealt)
							&& long.TryParse(dw[i + 6], NumberStyles.Integer, CultureInfo.InvariantCulture, out long strengthTaken)
							&& long.TryParse(dw[i + 7], NumberStyles.Integer, CultureInfo.InvariantCulture, out long organisationTaken))
						{
							dealt.Add((battle, unit, dw[i + 2], side, strengthDealt, organisationDealt, strengthTaken, organisationTaken));
						}
						else
						{
							report.Unread(Key, $"{OpenBattleDealtKey}, a unit");
						}
					}
					break;
				case OpenBattleCountriesKey when child.IsBlock:
					List<string> cw = child.Children.Select(entry => entry.Value ?? "").ToList();
					for (int i = 0; i + 2 < cw.Count; i += 3)
					{
						if (int.TryParse(cw[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out int battle)
							&& int.TryParse(cw[i + 1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int side) && side is 1 or 2)
						{
							battleCountries.Add((battle, side, cw[i + 2]));
						}
						else
						{
							report.Unread(Key, $"{OpenBattleCountriesKey}, a country");
						}
					}
					break;
				case OpenShipsHitKey when child.IsBlock:
					List<long> s = Numbers(child);
					for (int i = 0; i + 2 < s.Count; i += 3)
					{
						shipsHit.Add(((int)s[i], (int)s[i + 1], (int)s[i + 2]));
					}
					break;
				case OpenBombingKey when child.IsBlock:
					List<string> bw = child.Children.Select(entry => entry.Value ?? "").ToList();
					for (int i = 0; i + 5 < bw.Count; i += 6)
					{
						if (int.TryParse(bw[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out int battle)
							&& int.TryParse(bw[i + 1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int unit)
							&& int.TryParse(bw[i + 3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int kind)
							&& long.TryParse(bw[i + 5], NumberStyles.Integer, CultureInfo.InvariantCulture, out long damage))
						{
							bombed.Add((battle, unit, bw[i + 2], kind, bw[i + 4], damage));
						}
						else
						{
							report.Unread(Key, $"{OpenBombingKey}, a target");
						}
					}
					break;
				case OpenLeadersKey when child.IsBlock:
					List<long> d = Numbers(child);
					for (int i = 0; i + 4 < d.Count; i += 5)
					{
						leaders.Add(((int)d[i], (int)d[i + 1], (int)d[i + 2], (int)d[i + 3], d[i + 4] != 0));
					}
					break;
				case OpenHourKey when child.IsBlock:
					playthrough.ReopenHour(ReadOpenHour(child, report));
					break;
				case OpenLeaderCountriesKey when child.IsBlock:
					List<string> lc = child.Children.Select(entry => entry.Value ?? "").ToList();
					for (int i = 0; i + 1 < lc.Count; i += 2)
					{
						if (int.TryParse(lc[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out int leader))
						{
							leaderCountries.Add((leader, lc[i + 1]));
						}
						else
						{
							report.Unread(Key, $"{OpenLeaderCountriesKey}, a commander");
						}
					}
					break;
				case OpenFactsKey when child.IsBlock:
					List<string> f = child.Children.Select(entry => entry.Value ?? "").ToList();
					for (int i = 0; i + 3 < f.Count; i += 4)
					{
						facts.Add((f[i], f[i + 1], f[i + 2].Length == 1 ? f[i + 2][0] : CPlaythrough.DayUnknown, f[i + 3]));
					}
					break;
				default:
					if (!child.IsBlock || playthrough.TableNamed(child.Key) is not { } table)
					{
						report.Unread(Key, child.Key);
						break;
					}
					// The table's room made at once for the rows its years say they hold - each count held to eight rows a
					// letter, past anything a year packs to, so that a damaged one cannot ask for more - and each year's
					// letters decoded and inflated through the same buffers, straight into the columns (playthrough.md, section 4).
					long declared = 0;
					foreach (ClausewitzNode year in child.Children)
					{
						if (year.Key == YearKey && year.IsBlock && year.Children.Count >= 3 && LettersLength(year.Children[2]) is int letters
							&& int.TryParse(year.Children[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int count)
							&& count > 0 && count <= 8L * letters)
						{
							declared += count;
						}
					}
					table.Reserve((int)Math.Min(declared, int.MaxValue / 2));
					foreach (ClausewitzNode year in child.Children)
					{
						if (year.Key != YearKey || !year.IsBlock)
						{
							continue;
						}
						if (year.Children.Count < 3 || BlockBytes(year.Children[2], buffer) is not int length
							|| !CPlaythroughBlock.Unpack(buffer.Packed, length, table, playthrough.Texts, buffer))
						{
							report.Unread(Key, $"{child.Key}, a year");
						}
					}
					break;
			}
		}
		// The rows read, each column holds them exactly: the room its doubling left as the years came in is given back.
		foreach (CPlaythroughTable table in playthrough.Tables)
		{
			table.TrimExcess();
		}
		playthrough.Reopen(nextBattle, battles, losses);
		playthrough.ReopenDay(leaders, facts);
		playthrough.ReopenLeaderCountries(leaderCountries);
		playthrough.ReopenBattleLosses(battleLosses);
		playthrough.ReopenBattleCountries(battleCountries);
		playthrough.ReopenDealt(dealt, bombed);
		playthrough.ReopenShipsHit(shipsHit);
		playthrough.ReopenedLandDealt = landDealt;
		playthrough.ReopenLegacyLand(legacyLand);
		playthrough.Pockets.Reopen(nextPocket, pockets, home);
		playthrough.Analysis.Reopen(analysis, analysisKept);
		playthrough.Analysis.ReopenPartial(partial);
		playthrough.Ships.Reopen(ships, shipsKept);
		playthrough.Ships.ReopenPartial(partialShips);
		playthrough.ReopenReinforced(reinforced, partial: !reinforcedWhole);
		// A save from before the hour was kept: read from its rows, its record's first hour where it kept pacts but told none standing.
		long began = playthrough.Tables.Where(t => t.Count > 0).Select(t => (long)t.Hours[0]).DefaultIfEmpty(-1).Min();
		playthrough.Pacts.Reopen(pactsKept ?? playthrough.Pacts.KeptFromRows(began));
	}

	/// <summary>
	/// A year's letters (<see cref="CSaveStatistics.Letters"/>: base64 with - and _ for its + and /, no = at its end)
	/// decoded into the buffer's packed room, with no string made of them: the number of bytes, or null where they are no
	/// such word - as <see cref="CSaveStatistics.Bytes(ClausewitzNode)"/> reads them, a + or / and up to two = at the end
	/// taken as well. Read from the letters' own bytes where the reader kept the word so
	/// (<see cref="ClausewitzNode.TryGetValueBytes"/>), as it keeps every long one: its value would be a string made anew.
	/// </summary>
	private static int? BlockBytes(ClausewitzNode word, CPlaythroughBlockBuffer buffer)
	{
		if (word.TryGetValueBytes(out ReadOnlySpan<byte> bytes))
		{
			return BlockBytes(bytes, buffer);
		}
		if (word.Value is not { } letters)
		{
			return null;
		}
		byte[] latin = new byte[letters.Length];
		for (int i = 0; i < letters.Length; i++)
		{
			if (letters[i] > 0xFF)
			{
				return null;
			}
			latin[i] = (byte)letters[i];
		}
		return BlockBytes(latin, buffer);
	}

	/// <summary>The length of a word's letters, with no string made of them where the reader kept their bytes; null for a block.</summary>
	private static int? LettersLength(ClausewitzNode word) =>
		word.TryGetValueBytes(out ReadOnlySpan<byte> bytes) ? bytes.Length : word.Value?.Length;

	private static int? BlockBytes(ReadOnlySpan<byte> letters, CPlaythroughBlockBuffer buffer)
	{
		int length = letters.Length;
		int padded = (length + 3) & ~3;
		byte[] room = buffer.PackedRoom(padded);
		for (int i = 0; i < length; i++)
		{
			byte letter = letters[i];
			if (letter > 0x7F)
			{
				return null;
			}
			room[i] = letter switch { (byte)'-' => (byte)'+', (byte)'_' => (byte)'/', _ => letter };
		}
		for (int i = length; i < padded; i++)
		{
			room[i] = (byte)'=';
		}
		return System.Buffers.Text.Base64.DecodeFromUtf8InPlace(room.AsSpan(0, padded), out int written) == System.Buffers.OperationStatus.Done
			? written
			: null;
	}

	private static List<long> Numbers(ClausewitzNode node)
	{
		var numbers = new List<long>();
		foreach (ClausewitzNode entry in node.Children)
		{
			if (long.TryParse(entry.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out long number))
			{
				numbers.Add(number);
			}
		}
		return numbers;
	}

	/// <summary>
	/// A text quoted for a list of words, its backslashes and quotes escaped as the reader reads them back
	/// (<c>ClausewitzParser</c>: a doubled backslash, or one before a quote, is an escape): a unit's name holding a quote -
	/// which the player may type - would otherwise end the word there and shift every entry after it in its list.
	/// </summary>
	private static string Quote(string text) => "\"" + text.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

	private static string Whole(long value) => value.ToString(CultureInfo.InvariantCulture);
}
