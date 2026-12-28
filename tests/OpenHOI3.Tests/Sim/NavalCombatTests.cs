using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// A battle between fleets against <c>docs/mechanics/navalcombat.md</c>, on a small sea:
///
///     1 Kiel --- 3 Bight --- 4 Deep --- 2 Gdynia (Poland's)
///                               \
///                                5 Far
///
/// Kiel's port opens onto the Bight and Gdynia's onto the Deep.
/// </summary>
public class NavalCombatTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");

	private const int Kiel = 1;
	private const int Gdynia = 2;
	private const int Bight = 3;
	private const int Deep = 4;
	private const int Far = 5;

	private static readonly CBuilding NavalBase = new(0, "naval_base", 10, "", CFixedPoint.Zero);

	private static CProvinceEdge Edge(int to)
	{
		return new CProvinceEdge(to, EProvinceEdgeKind.Plain, 0, CFixedPoint.FromInt(10));
	}

	private static CProvince Port(int id, string name, CCountryTag owner, int x, int portSea, int seaIndex, params CProvinceEdge[] edges)
	{
		var province = new CProvince(id, name, isSea: false)
		{
			Owner = owner, Controller = owner, CentreX = x, CentreY = 10, PortSea = portSea, SeaIndex = seaIndex, Edges = edges,
		};
		province.SetBuildingLevel(NavalBase, CFixedPoint.FromInt(2));
		return province;
	}

	private static CProvince Sea(int id, string name, int x, int seaIndex, params CProvinceEdge[] edges)
	{
		return new CProvince(id, name, isSea: true) { CentreX = x, CentreY = 20, SeaIndex = seaIndex, Edges = edges };
	}

	private static CGameState State(out CCountry germany, out CCountry poland, bool atWar = true,
		IReadOnlyList<CCombatTactic>? navalTactics = null)
	{
		germany = new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" };
		poland = new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "" };
		var defines = new CDefines();
		void Military(string name, string value) => defines.Set(CManpower.MilitarySection, name, CFixedPoint.Parse(value));
		Military(CMovementSpeed.NavalSpeedModifier, "0.5");
		Military(CNavalBattle.HullLimit, "16");
		Military(CNavalBattle.HullPenalty, "0.04");
		Military(CNavalBattle.MostPenalty, "0.8");
		Military(CNavalFire.OrganisationDice, "1");
		Military(CNavalFire.StrengthDice, "10");
		Military(CNavalFire.CriticalChance, "10");
		Military(CNavalFire.CriticalDamage, "10");
		Military(CNavalFire.StrengthDamage, "0.12");
		Military(CNavalFire.OrganisationDamage, "1");
		Military(CNavalFire.AvoidChance, "48");
		Military(CNavalModifiers.SurpriseChance, "30");
		Military(CNavalModifiers.SurpriseBonus, "5");
		Military(CNavalModifiers.SurpriseRounds, "3");
		Military(CNavalModifiers.PrideBonus, "10");
		Military(CCombatModifiers.NightPenalty, "-0.5");
		var wars = new List<CWar>();
		if (atWar)
		{
			var war = new CWar("war");
			war.Attackers.Add(Ger);
			war.Defenders.Add(Pol);
			wars.Add(war);
		}
		return new CGameState(new CDate(1936, 6, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				Port(Kiel, "Kiel", Ger, 10, Bight, 0, Edge(Bight)),
				Port(Gdynia, "Gdynia", Pol, 70, Deep, 1, Edge(Deep)),
				Sea(Bight, "Bight", 30, 2, Edge(Kiel), Edge(Deep)),
				Sea(Deep, "Deep", 50, 3, Edge(Bight), Edge(Gdynia), Edge(Far)),
				Sea(Far, "Far", 50, 4, Edge(Deep)),
			},
			new[] { germany, poland }, buildings: new[] { NavalBase }, defines: defines, wars: wars)
		{
			MapWidth = 1000,
			MapHeight = 1000,
			NavalTactics = navalTactics ?? System.Array.Empty<CCombatTactic>(),
		};
	}

	private static CSubUnitType Type(string key, string attack = "10", string hull = "1", string distance = "0.2",
		string priority = "4", bool capital = false, bool submarine = false, bool transport = false, string carrier = "0")
	{
		var type = new CSubUnitType(key, EUnitBranch.Naval);
		void Set(string name, string value) => type.Stats.Values.Set(name, CFixedPoint.Parse(value));
		Set(CMovementSpeed.MaximumSpeed, "20");
		Set(CUnitOrders.Range, "1000");
		Set(CSubUnitType.MaxStrength, "100");
		Set(CSubUnitType.DefaultOrganisation, "30");
		Set(CNavalFire.SeaAttack, attack);
		Set(CNavalTargets.SubAttack, "2");
		Set(CNavalBattle.Hull, hull);
		Set(CNavalBattle.FiringDistance, distance);
		Set(CNavalTargets.Priority, priority);
		Set(CNavalSpotting.SurfaceDetection, "100");
		Set(CNavalSpotting.SubDetection, "100");
		Set(CNavalSpotting.Visibility, "1000");
		Set(CShipCensus.CarrierSize, carrier);
		type.Flags[CShipCensus.CapitalFlag] = capital;
		type.Flags[CShipCensus.SubmarineFlag] = submarine;
		type.Flags[CShipCensus.TransportFlag] = transport;
		return type;
	}

	private static readonly CSubUnitType Destroyer = Type("destroyer");
	private static readonly CSubUnitType Battleship = Type("battleship", attack: "15", hull: "1.5", distance: "0.32", priority: "9", capital: true);
	private static readonly CSubUnitType Submarine = Type("submarine", attack: "3", hull: "0.5", distance: "0.15", priority: "3", submarine: true);
	private static readonly CSubUnitType Transport = Type("transport_ship", attack: "0", priority: "1", transport: true);
	private static readonly CSubUnitType Carrier = Type("carrier", attack: "1", distance: "1", priority: "10", capital: true, carrier: "2");

	private static CUnit Fleet(CGameState state, CCountry country, int province, params CSubUnitType[] ships)
	{
		var fleet = new CUnit(EUnitKind.Navy, country.Tag)
		{
			Id = ++state.LastUnitId, Location = province, Base = country.Tag == Ger ? Kiel : Gdynia, Name = country.Tag + " fleet",
		};
		foreach (CSubUnitType type in ships)
		{
			var ship = new CSubUnit(type)
			{
				Id = ++state.LastUnitId, Unit = fleet, Strength = CFixedPoint.FromInt(100),
				Organisation = CFixedPoint.FromInt(30), Experience = CFixedPoint.Zero, Name = type.Key,
			};
			ship.Stats.CopyFrom(type.Stats);
			fleet.SubUnits.Add(ship);
		}
		country.Units.Add(fleet);
		state.ForgetPositions();
		return fleet;
	}

	/// <summary>Two fleets in the Bight with the battle between them already made.</summary>
	private static CCombat Battle(CGameState state, CUnit attacker, CUnit defender)
	{
		var combat = new CCombat(attacker.Location, ECombatKind.Naval);
		state.Combats.Add(combat);
		CNavalBattle.Join(state, combat, combat.Attacker, attacker);
		CNavalBattle.Join(state, combat, combat.Defender, defender);
		return combat;
	}

	[Fact]
	public void FriendlyFireEndsOnTheSidesLastShipAndAnEnhancedGamesOnTheShipItsRollPointsTo()
	{
		CGameState state = State(out CCountry germany, out CCountry poland);
		CUnit first = Fleet(state, germany, Bight, Destroyer, Destroyer);
		CUnit second = Fleet(state, germany, Bight, Destroyer, Destroyer);
		CCombat combat = Battle(state, first, Fleet(state, poland, Bight, Destroyer));
		CNavalBattle.Join(state, combat, combat.Attacker, second);
		CSubUnit shooter = first.SubUnits[0];
		CSubUnit last = second.SubUnits[1];

		// The original's walk: whatever the roll, the last ship of the last fleet - but a roll past every ship, which is none.
		Assert.Same(last, CNavalTargets.Friend(combat.Attacker, shooter, 0, stopsAtItsRoll: false));
		Assert.Same(last, CNavalTargets.Friend(combat.Attacker, shooter, 2, stopsAtItsRoll: false));
		Assert.Null(CNavalTargets.Friend(combat.Attacker, shooter, 3, stopsAtItsRoll: false));
		// The shooter himself last: the ship before him.
		Assert.Same(second.SubUnits[0], CNavalTargets.Friend(combat.Attacker, last, 0, stopsAtItsRoll: false));

		// The fix: the ship the roll points to, the shooter passed over.
		Assert.Same(first.SubUnits[1], CNavalTargets.Friend(combat.Attacker, shooter, 0, stopsAtItsRoll: true));
		Assert.Same(second.SubUnits[0], CNavalTargets.Friend(combat.Attacker, shooter, 1, stopsAtItsRoll: true));
		Assert.Same(last, CNavalTargets.Friend(combat.Attacker, shooter, 2, stopsAtItsRoll: true));
		Assert.Null(CNavalTargets.Friend(combat.Attacker, shooter, 3, stopsAtItsRoll: true));
	}

	// --- what starts one ---

	[Fact]
	public void AShipIsTheFirstSortItAnswersTo()
	{
		CGameState state = State(out CCountry germany, out _);
		CUnit fleet = Fleet(state, germany, Bight, Battleship, Carrier, Submarine, Transport, Destroyer, Destroyer);

		// A carrier that is a capital ship is counted with the capital ships.
		Assert.Equal(new CShipCensus(Capitals: 2, Transports: 1, Submarines: 1, Carriers: 0, Screens: 2), CShipCensus.Of(fleet));
	}

	[Fact]
	public void AnIdleFleetOfACountryNobodyPlaysStartsNoBattle()
	{
		CGameState state = State(out CCountry germany, out CCountry poland);
		Fleet(state, germany, Bight, Destroyer);
		Fleet(state, poland, Bight, Destroyer);

		CTick.RunHour(state);
		Assert.Empty(state.Combats);

		// Played by a person, the same fleet looks every hour - and these two cannot miss.
		state.Played.Add(Ger);
		CTick.RunHour(state);
		CCombat combat = Assert.Single(state.Combats);
		Assert.Equal(ECombatKind.Naval, combat.Kind);
		Assert.Equal(Ger, combat.Attacker.Units[0].Owner);
		Assert.Equal(Pol, combat.Defender.Units[0].Owner);
	}

	[Fact]
	public void FleetsAtPeaceOrInPortDoNotFight()
	{
		CGameState peace = State(out CCountry germany, out CCountry poland, atWar: false);
		peace.Played.Add(Ger);
		Fleet(peace, germany, Bight, Destroyer);
		Fleet(peace, poland, Bight, Destroyer);
		CTick.RunHour(peace);
		Assert.Empty(peace.Combats);

		CGameState state = State(out germany, out poland);
		state.Played.Add(Ger);
		CUnit ours = Fleet(state, germany, Kiel, Destroyer);
		CUnit theirs = Fleet(state, poland, Bight, Destroyer);
		CTick.RunHour(state);
		Assert.Empty(state.Combats);
		Assert.False(CNavalBattle.MayEngage(state, ours, ours));
		Assert.True(CNavalBattle.MayEngage(state, ours, theirs));
	}

	[Fact]
	public void SubmarinesDoNotAttackAFleetWithScreensEnough()
	{
		CGameState state = State(out CCountry germany, out CCountry poland);
		state.Played.Add(Ger);
		CUnit wolves = Fleet(state, germany, Bight, Submarine, Submarine, Submarine);
		CUnit screened = Fleet(state, poland, Bight, Destroyer, Destroyer);
		CUnit bare = Fleet(state, poland, Deep, Destroyer);

		// Three submarines: more than one screen is too many.
		Assert.False(CNavalSpotting.ShouldStart(state, wolves, screened));
		Assert.True(CNavalSpotting.ShouldStart(state, wolves, bare));
	}

	[Fact]
	public void AFleetUnderBombsIsSeenWithNoRoll()
	{
		CGameState state = State(out CCountry germany, out CCountry poland);
		state.Played.Add(Ger);
		state.FogOfWar = true;
		CUnit ours = Fleet(state, germany, Bight, Destroyer);
		CUnit theirs = Fleet(state, poland, Bight, Destroyer, Destroyer, Destroyer);
		theirs.Bombing = new CCombat(Bight, ECombatKind.NavalBombing);

		long draws = state.Random.Draws;
		Assert.True(CNavalSpotting.ShouldStart(state, ours, theirs));
		Assert.Equal(draws, state.Random.Draws);
	}

	[Fact]
	public void AFleetStillWaitingAfterABattleStartsNone()
	{
		CGameState state = State(out CCountry germany, out CCountry poland);
		state.Played.Add(Ger);
		CUnit ours = Fleet(state, germany, Bight, Destroyer);
		CUnit theirs = Fleet(state, poland, Bight, Destroyer);
		ours.EngageWait = 3;

		Assert.False(CNavalSpotting.ShouldStart(state, ours, theirs));
		CTick.RunHour(state);
		CTick.RunHour(state);
		Assert.Empty(state.Combats);
		Assert.Equal(1, ours.EngageWait);
		CTick.RunHour(state);
		CTick.RunHour(state);
		Assert.Single(state.Combats);
	}

	// --- where the ships stand ---

	[Fact]
	public void ShipsAreDrawnUpByTheirReach()
	{
		CGameState state = State(out CCountry germany, out CCountry poland);
		CUnit ours = Fleet(state, germany, Bight, Battleship, Destroyer, Destroyer, Destroyer, Destroyer);
		CUnit theirs = Fleet(state, poland, Bight, Destroyer);
		Battle(state, ours, theirs);

		// A battleship reaches 32: it stands at 16 or up to 0.3 x 16 x 5 = 24 further out.
		long line = ours.SubUnits[0].Distance.Raw;
		Assert.InRange(line, 16000, 16000 + 23000);
		// A destroyer reaches 20: before the line or behind it by 10 to 24, and never nearer than 1.
		foreach (CSubUnit destroyer in ours.SubUnits.Skip(1))
		{
			long off = destroyer.Distance.Raw - line;
			Assert.True(destroyer.Distance.Raw == 1000 || (System.Math.Abs(off) >= 10000 && System.Math.Abs(off) <= 24000),
				$"a destroyer at {destroyer.Distance} with the line at {new CFixedPoint(line)}");
		}
		Assert.Equal(32000, CNavalBattle.Reach(ours.SubUnits[0]));
	}

	[Fact]
	public void AFleetThatJoinsLateStartsAHundredFurtherOut()
	{
		CGameState state = State(out CCountry germany, out CCountry poland);
		CUnit ours = Fleet(state, germany, Bight, Battleship);
		CUnit theirs = Fleet(state, poland, Bight, Destroyer);
		CCombat combat = Battle(state, ours, theirs);
		combat.Hour = 0;
		long line = ours.SubUnits[0].Distance.Raw;

		CUnit late = Fleet(state, germany, Bight, Battleship);
		Assert.True(CCombats.Offer(state, combat, late));
		Assert.Contains(late, combat.Attacker.Units);
		Assert.InRange(late.SubUnits[0].Distance.Raw, 100000 + 16000, 100000 + 16000 + 23000);
		Assert.Equal(line, ours.SubUnits[0].Distance.Raw);
	}

	[Fact]
	public void PositioningIsARollOnFourTenthsLessWhatACrowdCosts()
	{
		CGameState state = State(out CCountry germany, out CCountry poland);
		CUnit few = Fleet(state, germany, Bight, Battleship, Destroyer);
		// Fourteen battleships are 21 hull: five over the limit, at 0.04 each.
		CUnit many = Fleet(state, poland, Bight, Enumerable.Repeat(Battleship, 14).ToArray());
		CCombat combat = Battle(state, few, many);

		Assert.Equal(0, CNavalBattle.StackingPenalty(state, combat.Attacker));
		Assert.Equal(200, CNavalBattle.StackingPenalty(state, combat.Defender));

		CNavalBattle.Begin(state, combat);
		Assert.InRange(combat.Attacker.Positioning.Raw, 400, 590);
		Assert.Equal(combat.Attacker.PositioningRoll.Raw + 400, combat.Attacker.Positioning.Raw);
		Assert.Equal(combat.Defender.PositioningRoll.Raw + 200, combat.Defender.Positioning.Raw);
		Assert.Equal(0, combat.Attacker.PositioningRoll.Raw % 10);
	}

	// --- who a ship shoots at ---

	[Fact]
	public void AShipReachesAnotherWhenTheirDistancesTogetherAreWithinItsReach()
	{
		CGameState state = State(out CCountry germany, out CCountry poland);
		CUnit ours = Fleet(state, germany, Bight, Destroyer);
		CUnit theirs = Fleet(state, poland, Bight, Destroyer, Destroyer, Submarine);
		CCombat combat = Battle(state, ours, theirs);
		CSubUnit ship = ours.SubUnits[0];
		ship.Distance = CFixedPoint.FromInt(8);
		theirs.SubUnits[0].Distance = CFixedPoint.FromInt(12);       // 20 together: just in reach
		theirs.SubUnits[1].Distance = CFixedPoint.Parse("12.001");   // a hair too far
		theirs.SubUnits[2].Distance = CFixedPoint.FromInt(1);
		theirs.SubUnits[2].TargetId = ours.SubUnits[0].Id;           // a submarine that is shooting is seen

		CNavalTargets.Collect(state, combat.Defender, combat.Attacker, ship);
		Assert.Equal(new[] { theirs.SubUnits[0], theirs.SubUnits[2] }, combat.Attacker.Targets);

		// A ship already sunk on this hour's notes is not shot at again.
		theirs.SubUnits[0].PendingStrengthDamage = 100001;
		CNavalTargets.Collect(state, combat.Defender, combat.Attacker, ship);
		Assert.Equal(new[] { theirs.SubUnits[2] }, combat.Attacker.Targets);
	}

	[Fact]
	public void TheBestTargetIsTheMostValuableAndOfTwoAlikeTheMoreDamaged()
	{
		CGameState state = State(out CCountry germany, out CCountry poland);
		CUnit ours = Fleet(state, germany, Bight, Destroyer);
		CUnit theirs = Fleet(state, poland, Bight, Destroyer, Battleship, Battleship);
		CCombat combat = Battle(state, ours, theirs);
		combat.Attacker.Targets.AddRange(theirs.SubUnits);

		// Of two battleships alike, the first.
		Assert.Same(theirs.SubUnits[1], CNavalTargets.Best(state, combat.Attacker));
		theirs.SubUnits[2].Strength = CFixedPoint.FromInt(60);
		Assert.Same(theirs.SubUnits[2], CNavalTargets.Best(state, combat.Attacker));
		// A destroyer has to be badly hurt to be worth more than a whole battleship:
		// 4 x (0.25 + 0.01 x 90) is 4.6 against 9 x 0.65.
		theirs.SubUnits[0].Strength = CFixedPoint.FromInt(10);
		Assert.Same(theirs.SubUnits[2], CNavalTargets.Best(state, combat.Attacker));
	}

	// --- the hour ---

	// --- an enhanced game's tactics at sea (navalcombat.md, section 3.1) ---

	private static CCombatTactic NavalTactic(int number, string name, bool? attacker, string attack = "0", string defence = "0",
		string counteredBy = "")
	{
		CCombatCondition? condition = null;
		if (attacker is { } side)
		{
			condition = new CCombatCondition(ECombatCondition.All);
			condition.Children.Add(new CCombatCondition(ECombatCondition.IsAttacker, side));
		}
		return new CCombatTactic(name, number)
		{
			Base = CFixedPoint.FromInt(10), Attacker = CFixedPoint.Parse(attack), Defender = CFixedPoint.Parse(defence),
			CounteredBy = counteredBy, Condition = condition,
		};
	}

	[Fact]
	public void ASeaBattlePicksTacticsOnlyWhereTheGameHasThemAndAgainEverySoManyHours()
	{
		// With none - a faithful game always - nothing is picked and no roll made for it.
		CGameState faithful = State(out CCountry germany, out CCountry poland);
		CCombat plain = Battle(faithful, Fleet(faithful, germany, Bight, Destroyer), Fleet(faithful, poland, Bight, Destroyer));
		Assert.False(CCombatTactics.IsDue(faithful, plain));
		CNavalBattle.RunHour(faithful, plain);
		Assert.Null(plain.Attacker.Tactic);
		Assert.Null(plain.Defender.Tactic);

		var tactics = new List<CCombatTactic>
		{
			NavalTactic(1, "naval_attack", attacker: true, attack: "0.5"),
			NavalTactic(2, "naval_defend", attacker: false, defence: "0.25"),
		};
		CCombatTactics.Link(tactics);
		CGameState state = State(out germany, out poland, navalTactics: tactics);
		CCombat combat = Battle(state, Fleet(state, germany, Bight, Destroyer), Fleet(state, poland, Bight, Destroyer));
		Assert.Same(tactics, CCombatTactics.Of(state, combat));
		Assert.True(CCombatTactics.IsDue(state, combat));
		// The pick makes four rolls, two for each side, as on land.
		long before = state.Random.Draws;
		CCombatTactics.Pick(state, combat);
		Assert.Equal(before + 4, state.Random.Draws);
		combat.Attacker.Tactic = null;
		CNavalBattle.RunHour(state, combat);
		Assert.Same(tactics[0], combat.Attacker.Tactic);
		Assert.Same(tactics[1], combat.Defender.Tactic);
		Assert.Equal(CFixedPoint.Parse("0.5"), combat.TacticAttacker);
		Assert.Equal(CFixedPoint.Parse("0.25"), combat.TacticDefender);

		// Again every OPENHOI_NAVAL_TACTIC_SWAP_FREQUENCY hours, the land's TACTIC_SWAP_FREQUENCEY where it is not given.
		state.Defines.Set(CManpower.MilitarySection, CCombatTactics.SwapFrequency, CFixedPoint.FromInt(24));
		Assert.False(CCombatTactics.IsDue(state, combat));
		combat.Duration = 24;
		Assert.True(CCombatTactics.IsDue(state, combat));
		state.Defines.Set(CManpower.MilitarySection, CCombatTactics.NavalSwapFrequency, CFixedPoint.FromInt(4));
		combat.Duration = 26;
		Assert.False(CCombatTactics.IsDue(state, combat));
		combat.Duration = 28;
		Assert.True(CCombatTactics.IsDue(state, combat));
		// A land battle picks from the land's tactics, of which this game has none.
		var land = new CCombat(Bight, ECombatKind.Land);
		Assert.Empty(CCombatTactics.Of(state, land));
	}

	[Fact]
	public void ATacticAtSeaMakesASidesHitsDoMoreAndOneCounteredDoesNothing()
	{
		var tactics = new List<CCombatTactic>
		{
			NavalTactic(1, "naval_attack", attacker: true, attack: "0.5", counteredBy: "naval_counter"),
			NavalTactic(2, "naval_counter", attacker: false, attack: "-2", defence: "0.25"),
		};
		CCombatTactics.Link(tactics);
		CGameState state = State(out CCountry germany, out CCountry poland, navalTactics: tactics);
		CCombat combat = Battle(state, Fleet(state, germany, Bight, Destroyer), Fleet(state, poland, Bight, Destroyer));

		combat.Attacker.Tactic = tactics[0];
		combat.Defender.Tactic = tactics[1];
		CCombatTactics.SumEffects(combat);
		// The attacker's is countered: only the defender's counts, on both sides' hits.
		Assert.Equal(CFixedPoint.Parse("-2"), combat.TacticAttacker);
		Assert.Equal(CFixedPoint.Parse("0.25"), combat.TacticDefender);
		Assert.Equal(1250, CNavalFire.ByTactics(combat, combat.Defender, 1000));
		// Never below nought.
		Assert.Equal(0, CNavalFire.ByTactics(combat, combat.Attacker, 1000));

		combat.Defender.Tactic = null;
		CCombatTactics.SumEffects(combat);
		Assert.Equal(1500, CNavalFire.ByTactics(combat, combat.Attacker, 1000));
		Assert.Equal(1000, CNavalFire.ByTactics(combat, combat.Defender, 1000));
	}

	[Fact]
	public void TheSubmarinesSurpriseIsRolledOnceAndHoldsThreeRounds()
	{
		CGameState state = State(out CCountry germany, out CCountry poland);
		state.Defines.Set(CManpower.MilitarySection, CNavalModifiers.SurpriseChance, CFixedPoint.FromInt(100));
		CUnit wolves = Fleet(state, germany, Bight, Submarine, Destroyer);
		CUnit theirs = Fleet(state, poland, Bight, Submarine);
		CCombat combat = Battle(state, wolves, theirs);

		for (int hour = 0; hour < 3; hour++)
		{
			combat.Hour = hour;
			CNavalModifiers.Apply(state, combat, combat.Attacker);
			CNavalModifiers.Apply(state, combat, combat.Defender);
			Assert.Equal(CFixedPoint.FromInt(6), wolves.SubUnits[0].CombatAttack);
			Assert.Equal(CFixedPoint.One, wolves.SubUnits[1].CombatAttack);
			// Only the attacker's submarines are ever a surprise.
			Assert.Equal(CFixedPoint.One, theirs.SubUnits[0].CombatAttack);
		}
		combat.Hour = 3;
		CNavalModifiers.Apply(state, combat, combat.Attacker);
		Assert.Equal(CFixedPoint.One, wolves.SubUnits[0].CombatAttack);
	}

	[Fact]
	public void AnEnhancedGamesSurpriseChanceLosesPointsForEachAttackingSubmarinePastTheFreeOnesToItsLeast()
	{
		CGameState state = State(out CCountry germany, out CCountry poland);
		state.Defines.Set(CManpower.MilitarySection, CNavalModifiers.SurpriseChance, CFixedPoint.FromInt(100));
		CUnit wolves = Fleet(state, germany, Bight, Submarine, Submarine, Submarine, Submarine, Submarine, Destroyer);
		CUnit more = Fleet(state, germany, Bight, Submarine, Submarine, Submarine, Submarine);
		CUnit theirs = Fleet(state, poland, Bight, Destroyer);
		CCombat combat = Battle(state, wolves, theirs);
		combat.Attacker.Units.Add(more);
		state.Defines.Set(CManpower.MilitarySection, CNavalModifiers.SurpriseLostPerSubmarine, CFixedPoint.FromInt(5));
		state.Defines.Set(CManpower.MilitarySection, CNavalModifiers.SurpriseSubmarinesFree, CFixedPoint.FromInt(3));

		// A faithful game reads nothing of the defines.
		Assert.Equal(100_000, CNavalModifiers.SurpriseChanceFor(state, combat.Attacker));

		state.Rules.CopyFrom(Enhanced);
		// Nine submarines over both fleets, three free: six times five off - the destroyer counts for nothing.
		Assert.Equal(70_000, CNavalModifiers.SurpriseChanceFor(state, combat.Attacker));
		// Never below the least.
		state.Defines.Set(CManpower.MilitarySection, CNavalModifiers.SurpriseLostPerSubmarine, CFixedPoint.FromInt(20));
		state.Defines.Set(CManpower.MilitarySection, CNavalModifiers.SurpriseLeastChance, CFixedPoint.FromInt(10));
		Assert.Equal(10_000, CNavalModifiers.SurpriseChanceFor(state, combat.Attacker));
		// Nor raised to it from below.
		state.Defines.Set(CManpower.MilitarySection, CNavalModifiers.SurpriseChance, CFixedPoint.FromInt(5));
		Assert.Equal(5_000, CNavalModifiers.SurpriseChanceFor(state, combat.Attacker));
		// The defender's side has no submarines and loses nothing.
		state.Defines.Set(CManpower.MilitarySection, CNavalModifiers.SurpriseChance, CFixedPoint.FromInt(100));
		Assert.Equal(100_000, CNavalModifiers.SurpriseChanceFor(state, combat.Defender));
	}

	[Fact]
	public void AnEnhancedGamesSubmarinesRollTheSurpriseEachForItselfWhereTheModAsks()
	{
		CGameState state = State(out CCountry germany, out CCountry poland);
		state.Defines.Set(CManpower.MilitarySection, CNavalModifiers.SurpriseChance, CFixedPoint.FromInt(50));
		CUnit wolves = Fleet(state, germany, Bight, Submarine, Submarine, Submarine, Submarine, Submarine, Submarine,
			Submarine, Submarine, Destroyer);
		CUnit theirs = Fleet(state, poland, Bight, Submarine);
		CCombat combat = Battle(state, wolves, theirs);
		var submarines = wolves.SubUnits.Take(8).ToList();

		// A faithful game has no choice of a mod's: one roll for the fleet, every submarine alike.
		combat.Hour = 0;
		state.Random.Seed(7);
		long draws = state.Random.Draws;
		CNavalModifiers.Apply(state, combat, combat.Attacker);
		Assert.Equal(draws + 1, state.Random.Draws);
		Assert.Single(submarines.Select(ship => ship.CombatAttack).Distinct());

		// An enhanced one whose mod names the choice: a roll for each attacking submarine and none for the destroyer, some
		// winning and some not.
		state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(System.Array.Empty<OpenHOI3.Sim.Rules.EFix>(),
			new[] { OpenHOI3.Sim.Rules.EChoice.SubSurprisePerShip }));
		combat.Attacker.HadSurprise = false;
		state.Random.Seed(7);
		draws = state.Random.Draws;
		CNavalModifiers.Apply(state, combat, combat.Attacker);
		CNavalModifiers.Apply(state, combat, combat.Defender);
		Assert.Equal(draws + 8, state.Random.Draws);
		var surprised = submarines.Where(ship => ship.CombatAttack == CFixedPoint.FromInt(6)).ToList();
		Assert.NotEmpty(surprised);
		Assert.True(surprised.Count < submarines.Count);
		Assert.All(submarines.Except(surprised), ship => Assert.Equal(CFixedPoint.One, ship.CombatAttack));
		Assert.Equal(CFixedPoint.One, wolves.SubUnits[8].CombatAttack);
		Assert.Equal(CFixedPoint.One, theirs.SubUnits[0].CombatAttack);

		// The same submarines keep it for the define's rounds, drawing nothing more, and then lose it.
		for (int hour = 1; hour < 3; hour++)
		{
			combat.Hour = hour;
			draws = state.Random.Draws;
			CNavalModifiers.Apply(state, combat, combat.Attacker);
			Assert.Equal(draws, state.Random.Draws);
			Assert.Equal(surprised, submarines.Where(ship => ship.CombatAttack == CFixedPoint.FromInt(6)).ToList());
		}
		combat.Hour = 3;
		CNavalModifiers.Apply(state, combat, combat.Attacker);
		Assert.All(submarines, ship => Assert.Equal(CFixedPoint.One, ship.CombatAttack));
		Assert.Empty(combat.Attacker.SurprisedShips);

		// An enhanced game whose mod does not name it plays the original's rule.
		state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(System.Array.Empty<OpenHOI3.Sim.Rules.EFix>()));
		Assert.False(CNavalModifiers.SurpriseIsPerShip(state));
	}

	[Fact]
	public void EnteringABattleSavedBeforeItsFirstRoundRollsEachSubmarineAndTheFirstRoundKeepsWhatItWon()
	{
		// Under the choice a battle entered before its first round rolls each submarine as it is entered and again in that
		// round, and a win of either stands - the side's own two chances (savegame.md, section 20).
		CGameState state = State(out CCountry germany, out CCountry poland);
		state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(System.Array.Empty<OpenHOI3.Sim.Rules.EFix>(),
			new[] { OpenHOI3.Sim.Rules.EChoice.SubSurprisePerShip }));
		state.Defines.Set(CManpower.MilitarySection, CNavalModifiers.SurpriseChance, CFixedPoint.FromInt(50));
		CUnit wolves = Fleet(state, germany, Bight, Submarine, Submarine, Submarine, Submarine, Submarine, Submarine,
			Submarine, Submarine, Destroyer);
		CUnit theirs = Fleet(state, poland, Bight, Submarine);
		CCombat combat = Battle(state, wolves, theirs);
		var submarines = wolves.SubUnits.Take(8).ToList();
		List<CSubUnit> Surprised() => submarines.Where(ship => ship.CombatAttack == CFixedPoint.FromInt(6)).ToList();

		// Saved before its first round: a draw for each attacking submarine, none for the destroyer or the defender.
		combat.Hour = CCombat.NotStarted;
		state.Random.Seed(7);
		long draws = state.Random.Draws;
		CCombats.ApplyModifiers(state, combat);
		Assert.Equal(draws + 8, state.Random.Draws);
		List<CSubUnit> entered = Surprised();
		Assert.NotEmpty(entered);
		Assert.True(entered.Count < submarines.Count);

		// Its first round draws for each again. With no chance left none can win this time, and those that won as the
		// battle was entered have it still.
		state.Defines.Set(CManpower.MilitarySection, CNavalModifiers.SurpriseChance, CFixedPoint.Zero);
		combat.Hour = 0;
		draws = state.Random.Draws;
		CNavalModifiers.Apply(state, combat, combat.Attacker);
		Assert.Equal(draws + 8, state.Random.Draws);
		Assert.Equal(entered, Surprised());

		// And one that lost as the battle was entered may win in the round.
		state.Defines.Set(CManpower.MilitarySection, CNavalModifiers.SurpriseChance, CFixedPoint.FromInt(100));
		draws = state.Random.Draws;
		CNavalModifiers.Apply(state, combat, combat.Attacker);
		Assert.Equal(draws + 8, state.Random.Draws);
		Assert.Equal(submarines, Surprised());

		// Saved after its rounds began: nothing is drawn, and what each won, which the save does not keep, is gone.
		combat.Hour = 1;
		combat.Attacker.SurprisedShips.Clear();
		draws = state.Random.Draws;
		CCombats.ApplyModifiers(state, combat);
		Assert.Equal(draws, state.Random.Draws);
		Assert.Empty(Surprised());
	}

	[Fact]
	public void EnteringABattleSavedBeforeItsFirstRoundRollsTheSurpriseAndOneSavedLaterDoesNot()
	{
		// Entering a game asks every battle's modifiers again, the attacker first (savegame.md, section 20).
		CGameState state = State(out CCountry germany, out CCountry poland);
		state.Defines.Set(CManpower.MilitarySection, CNavalModifiers.SurpriseChance, CFixedPoint.FromInt(100));
		CUnit wolves = Fleet(state, germany, Bight, Submarine, Destroyer);
		CUnit theirs = Fleet(state, poland, Bight, Submarine);
		CCombat combat = Battle(state, wolves, theirs);

		// Saved before its first round: one draw for the attacker's fleet with a submarine, none for the defender's.
		combat.Hour = CCombat.NotStarted;
		long draws = state.Random.Draws;
		CCombats.ApplyModifiers(state, combat);
		Assert.Equal(draws + 1, state.Random.Draws);
		Assert.Equal(CFixedPoint.FromInt(6), wolves.SubUnits[0].CombatAttack);
		Assert.True(combat.Attacker.HadSurprise);

		// Saved after its rounds began: nothing is drawn, and a surprise the save does not keep is gone.
		combat.Hour = 1;
		combat.Attacker.HadSurprise = false;
		draws = state.Random.Draws;
		CCombats.ApplyModifiers(state, combat);
		Assert.Equal(draws, state.Random.Draws);
		Assert.Equal(CFixedPoint.One, wolves.SubUnits[0].CombatAttack);
		Assert.False(combat.Attacker.HadSurprise);
	}

	[Fact]
	public void ACapitalShipWithTooFewScreensDefendsWorseAndAnExperiencedShipDoesBoth()
	{
		CGameState state = State(out CCountry germany, out CCountry poland);
		CUnit ours = Fleet(state, germany, Bight, Battleship, Battleship, Destroyer);
		CUnit theirs = Fleet(state, poland, Bight, Destroyer);
		CCombat combat = Battle(state, ours, theirs);
		combat.Hour = 5;
		ours.SubUnits[2].Experience = CFixedPoint.FromInt(20);

		CNavalModifiers.Apply(state, combat, combat.Attacker);
		// One screen to two capital ships: (1 - 0.5) / 3 off their defence, and nothing off their attack.
		CSubUnit battleship = ours.SubUnits[0];
		bool night = OpenHOI3.Sim.Weather.CDaylight.IsNight(state, state.Province(Bight));
		Assert.Contains(battleship.CombatModifiers, m => m.Kind == ECombatModifier.PoorScreens && m.Defence.Raw == -166 && m.Attack.Raw == 0);
		Assert.Equal(night ? 500 : 1000, battleship.CombatAttack.Raw);
		// Twenty experience is a fifth more of both.
		Assert.Contains(ours.SubUnits[2].CombatModifiers, m => m.Kind == ECombatModifier.Experience && m.Attack.Raw == 200 && m.Defence.Raw == 200);
	}

	private static void SeaBlock(CSubUnit ship, string terrain, string attack, string defence)
	{
		var block = new OpenHOI3.Sim.Modifiers.CModifier(terrain);
		block.Set(CCombatModifiers.AttackOf, CFixedPoint.Parse(attack));
		block.Set(CCombatModifiers.DefenceOf, CFixedPoint.Parse(defence));
		ship.Stats.Adjusters[terrain] = block;
	}

	[Fact]
	public void TheSeaOfABattleCountsForAShipOnlyUnderTheFixSeaTerrainCombat()
	{
		CGameState state = State(out CCountry germany, out CCountry poland);
		CUnit ours = Fleet(state, germany, Bight, Destroyer, Destroyer, Destroyer);
		CUnit theirs = Fleet(state, poland, Bight, Destroyer);
		state.Province(Bight).Terrain = new CTerrain("arctic_sea", isWater: true, default)
		{
			Attack = CFixedPoint.Parse("-0.05"), Defence = CFixedPoint.Parse("0.02"),
		};
		// The first of ours has a way with this sea, the second with another, the third's makes up for the sea's own.
		SeaBlock(ours.SubUnits[0], "arctic_sea", "-0.25", "-0.1");
		SeaBlock(ours.SubUnits[1], "north_sea", "-0.4", "-0.4");
		SeaBlock(ours.SubUnits[2], "arctic_sea", "0.05", "-0.02");
		SeaBlock(theirs.SubUnits[0], "arctic_sea", "0.3", "0.076");
		// What a technology gives the type for this sea is in the ship's figures, as many times over as the ship's level.
		var gives = new CSubUnitStats();
		var givesHere = new OpenHOI3.Sim.Modifiers.CModifier("arctic_sea");
		givesHere.Set(CCombatModifiers.DefenceOf, CFixedPoint.Parse("0.012"));
		gives.Adjusters["arctic_sea"] = givesHere;
		theirs.SubUnits[0].Stats.Add(gives, 2);
		CCombat combat = Battle(state, ours, theirs);
		combat.Hour = 5;

		void Hour()
		{
			CNavalModifiers.Apply(state, combat, combat.Attacker);
			CNavalModifiers.Apply(state, combat, combat.Defender);
		}
		(long Attack, long Defence)? Sea(CSubUnit ship)
		{
			int index = ship.CombatModifiers.FindIndex(m => m.Kind == ECombatModifier.Terrain);
			return index < 0 ? null : (ship.CombatModifiers[index].Attack.Raw, ship.CombatModifiers[index].Defence.Raw);
		}

		// The original's: the sea is asked by nothing, whatever the files say.
		Hour();
		Assert.All(ours.SubUnits.Concat(theirs.SubUnits), ship => Assert.Null(Sea(ship)));
		long plainAttack = ours.SubUnits[0].CombatAttack.Raw;
		long plainDefence = ours.SubUnits[0].CombatDefence.Raw;
		long plainDefender = theirs.SubUnits[0].CombatAttack.Raw;

		// An enhanced game that goes without the fix: the same.
		state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(System.Array.Empty<OpenHOI3.Sim.Rules.EFix>()));
		Hour();
		Assert.All(ours.SubUnits.Concat(theirs.SubUnits), ship => Assert.Null(Sea(ship)));

		// With it: the sea's attack and the ship's own on its attack, the two defences on its defence ...
		state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(System.Array.Empty<OpenHOI3.Sim.Rules.EFix>(), new[] { OpenHOI3.Sim.Rules.EChoice.SeaTerrainCombat }));
		Hour();
		Assert.Equal<(long, long)?>((-300, -80), Sea(ours.SubUnits[0]));
		Assert.Equal(plainAttack * 700 / 1000, ours.SubUnits[0].CombatAttack.Raw);
		Assert.Equal(plainDefence * 920 / 1000, ours.SubUnits[0].CombatDefence.Raw);
		// ... a block for another sea is nothing here, so the sea's own alone ...
		Assert.Equal<(long, long)?>((-50, 20), Sea(ours.SubUnits[1]));
		// ... and what comes to nothing both ways is not noted.
		Assert.Null(Sea(ours.SubUnits[2]));
		// The other side's ship the same way, whichever side it is on: its attack 0.3 with the sea's -0.05, and for its
		// defence the sea's 0.02, the ship's 0.076 and two levels of 0.012.
		Assert.Equal<(long, long)?>((250, 120), Sea(theirs.SubUnits[0]));
		Assert.Equal(plainDefender * 1250 / 1000, theirs.SubUnits[0].CombatAttack.Raw);
		// It stands where the land has it: before the weather and the night.
		int at = theirs.SubUnits[0].CombatModifiers.FindIndex(m => m.Kind == ECombatModifier.Terrain);
		Assert.DoesNotContain(theirs.SubUnits[0].CombatModifiers.Take(at),
			m => m.Kind is ECombatModifier.Weather or ECombatModifier.Night or ECombatModifier.Leader);

		// A sea with no terrain is nothing.
		state.Province(Bight).Terrain = null;
		Hour();
		Assert.All(ours.SubUnits.Concat(theirs.SubUnits), ship => Assert.Null(Sea(ship)));
	}

	[Fact]
	public void AnEnhancedGamesShipMeetsAsManyShotsAsItsDefenceIsWholeAndTheRestAChanceOfOneMore()
	{
		CGameState state = State(out CCountry germany, out _);
		CSubUnit ship = Fleet(state, germany, Bight, Destroyer).SubUnits[0];
		ship.Stats.Values.Set(CNavalFire.SeaDefence, CFixedPoint.Parse("2.5"));
		ship.CombatDefence = CFixedPoint.One;

		// Two and a half: two shots met, and a third where the shot's spare roll falls under fifty.
		var met = new Dictionary<CSubUnit, long>();
		Assert.True(CNavalFire.Meets(ship, met, spare: 99));
		Assert.True(CNavalFire.Meets(ship, met, spare: 99));
		Assert.False(CNavalFire.Meets(ship, met, spare: 99));
		Assert.True(CNavalFire.Meets(ship, met, spare: 49));
		Assert.False(CNavalFire.Meets(ship, met, spare: 49));

		// What the hour made of its defence scales it - the sea's terrain among it: at a half, one shot and a quarter's
		// chance of a second.
		ship.CombatDefence = CFixedPoint.Parse("0.5");
		met.Clear();
		Assert.True(CNavalFire.Meets(ship, met, spare: 99));
		Assert.False(CNavalFire.Meets(ship, met, spare: 25));
		Assert.True(CNavalFire.Meets(ship, met, spare: 24));

		// A ship with no defence meets nothing, and is shot at as before.
		ship.Stats.Values.Set(CNavalFire.SeaDefence, CFixedPoint.Zero);
		met.Clear();
		Assert.False(CNavalFire.Meets(ship, met, spare: 0));
	}

	[Fact]
	public void AnEnhancedGamesShotsAtADefendedShipAreAvoidedAtTheBetterChanceAndDrawNothingMore()
	{
		long Damage(OpenHOI3.Sim.Rules.CRules? rules, string seaDefence, out long draws)
		{
			CGameState state = State(out CCountry germany, out CCountry poland);
			if (rules is not null)
			{
				state.Rules.CopyFrom(rules);
			}
			state.Defines.Set(CManpower.MilitarySection, CNavalFire.AvoidChance, CFixedPoint.Zero);
			state.Defines.Set(CManpower.MilitarySection, CNavalFire.CriticalChance, CFixedPoint.Zero);
			state.Defines.Set(CManpower.MilitarySection, CNavalFire.DefendedAvoidChance, CFixedPoint.FromInt(200));   // held at 99
			CUnit ours = Fleet(state, germany, Bight, Battleship, Battleship, Battleship);
			CUnit theirs = Fleet(state, poland, Bight, Destroyer);
			theirs.SubUnits[0].Stats.Values.Set(CNavalFire.SeaDefence, CFixedPoint.Parse(seaDefence));
			CCombat combat = Battle(state, ours, theirs);
			combat.Hour = 5;
			foreach (CSubUnit ship in ours.SubUnits.Concat(theirs.SubUnits))
			{
				ship.Distance = CFixedPoint.One;
			}
			state.SeedHour();
			CNavalModifiers.Apply(state, combat, combat.Attacker);
			CNavalModifiers.Apply(state, combat, combat.Defender);
			long before = state.Random.Draws;
			CNavalFire.Attack(state, combat, combat.Attacker);
			draws = state.Random.Draws - before;
			return theirs.SubUnits[0].PendingStrengthDamage;
		}

		var all = new OpenHOI3.Sim.Rules.CRules(System.Array.Empty<OpenHOI3.Sim.Rules.EFix>(), new[] { OpenHOI3.Sim.Rules.EChoice.SeaDefenceCounts, OpenHOI3.Sim.Rules.EChoice.SeaTerrainCombat });
		var without = new OpenHOI3.Sim.Rules.CRules(System.Array.Empty<OpenHOI3.Sim.Rules.EFix>(), new[] { OpenHOI3.Sim.Rules.EChoice.SeaTerrainCombat });

		// The original's: every shot lands, the ship's defence of a thousand doing nothing - and an enhanced game that
		// goes without the fix is the same game, draw for draw.
		long faithful = Damage(null, "1000", out long faithfulDraws);
		Assert.True(faithful > 0);
		Assert.Equal(faithful, Damage(without, "1000", out long withoutDraws));
		Assert.Equal(faithfulDraws, withoutDraws);
		// The fix: every shot is one it can meet, avoided 99 times in a hundred - fewer land, and no shot draws more
		// than it did (one that is avoided draws less, its dice not thrown).
		long mended = Damage(all, "1000", out long mendedDraws);
		Assert.True(mended < faithful);
		Assert.True(mendedDraws <= faithfulDraws);
		// A ship with no defence is shot at under the fix as it was without.
		Assert.Equal(faithful, Damage(all, "0", out long noDefenceDraws));
		Assert.Equal(faithfulDraws, noDefenceDraws);
	}

	// --- an enhanced game's torpedoes and armour (navalcombat.md, section 5.1) ---

	private static readonly OpenHOI3.Sim.Rules.CRules Enhanced = new(System.Array.Empty<OpenHOI3.Sim.Rules.EFix>());

	/// <summary>A destroyer against a destroyer at distance 1 each, every shot landing and no critical hit.</summary>
	private static CCombat CloseDuel(out CGameState state, out CUnit ours, out CUnit theirs, bool enhanced,
		IReadOnlyList<CCombatTactic>? navalTactics = null)
	{
		state = State(out CCountry germany, out CCountry poland, navalTactics: navalTactics);
		if (enhanced)
		{
			state.Rules.CopyFrom(Enhanced);
		}
		state.Defines.Set(CManpower.MilitarySection, CNavalFire.AvoidChance, CFixedPoint.Zero);
		state.Defines.Set(CManpower.MilitarySection, CNavalFire.CriticalChance, CFixedPoint.Zero);
		ours = Fleet(state, germany, Bight, Destroyer);
		theirs = Fleet(state, poland, Bight, Destroyer);
		CCombat combat = Battle(state, ours, theirs);
		combat.Hour = 5;
		foreach (CSubUnit ship in ours.SubUnits.Concat(theirs.SubUnits))
		{
			ship.Distance = CFixedPoint.One;
			ship.Stats.Values.Set(CNavalBattle.Hull, CFixedPoint.FromInt(100));   // so that nothing sinks
			ship.Stats.Values.Set(CNavalBattle.Positioning, CFixedPoint.One);    // so that no ship loses the enemy
		}
		CNavalModifiers.Apply(state, combat, combat.Attacker);
		CNavalModifiers.Apply(state, combat, combat.Defender);
		return combat;
	}

	[Fact]
	public void ATorpedoRangeIsWorkedOutAsTheGunsReachIsWhateverTheGunsOwnFigure()
	{
		CloseDuel(out CGameState state, out CUnit ours, out _, enhanced: true);
		CSubUnit ship = ours.SubUnits[0];
		ship.Stats.Values.Set(CNavalWeapons.TorpedoDistance, CFixedPoint.Parse("0.35"));

		// The same figure gives the same reach as the guns', in the same weather.
		ship.Stats.Values.Set(CNavalBattle.FiringDistance, CFixedPoint.Parse("0.35"));
		Assert.Equal(CNavalTargets.ReachNow(state, ship), CNavalWeapons.TorpedoReachNow(state, ship));
		Assert.Equal(35_000, CNavalWeapons.TorpedoReachNow(state, ship));

		// A ship with no gun range of its own still has its torpedoes'.
		ship.Stats.Values.Set(CNavalBattle.FiringDistance, CFixedPoint.Zero);
		Assert.Equal(35_000, CNavalWeapons.TorpedoReachNow(state, ship));
	}

	[Fact]
	public void SubmarinesStartABattleAgainstAsManyScreensAsTheDefineAllowsAndThreeEachWithoutIt()
	{
		CGameState faithful = State(out _, out _);
		CGameState enhanced = State(out _, out _);
		enhanced.Rules.CopyFrom(Enhanced);

		// The original's: nine submarines may take on three screens, not four; eight only two.
		Assert.False(CNavalSpotting.SubmarinesHeldOff(faithful, 9, 3));
		Assert.True(CNavalSpotting.SubmarinesHeldOff(faithful, 9, 4));
		Assert.True(CNavalSpotting.SubmarinesHeldOff(faithful, 8, 3));
		// An enhanced game with no define is the same.
		Assert.True(CNavalSpotting.SubmarinesHeldOff(enhanced, 9, 4));

		// A define of 1.5: nine submarines take on six screens.
		enhanced.Defines.Set(CManpower.MilitarySection, CNavalSpotting.SubmarinesPerScreen, CFixedPoint.Parse("1.5"));
		Assert.False(CNavalSpotting.SubmarinesHeldOff(enhanced, 9, 6));
		Assert.True(CNavalSpotting.SubmarinesHeldOff(enhanced, 9, 7));
		// Nought: no such rule.
		enhanced.Defines.Set(CManpower.MilitarySection, CNavalSpotting.SubmarinesPerScreen, CFixedPoint.Zero);
		Assert.False(CNavalSpotting.SubmarinesHeldOff(enhanced, 1, 50));
		// The choice subs_ignore_screens: no such rule, whatever the ratio.
		enhanced.Defines.Set(CManpower.MilitarySection, CNavalSpotting.SubmarinesPerScreen, CFixedPoint.FromInt(3));
		Assert.True(CNavalSpotting.SubmarinesHeldOff(enhanced, 9, 4));
		enhanced.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(System.Array.Empty<OpenHOI3.Sim.Rules.EFix>(),
			new[] { OpenHOI3.Sim.Rules.EChoice.SubsIgnoreScreens }));
		Assert.False(CNavalSpotting.SubmarinesHeldOff(enhanced, 1, 50));
		// A faithful game reads nothing of the define.
		faithful.Defines.Set(CManpower.MilitarySection, CNavalSpotting.SubmarinesPerScreen, CFixedPoint.Zero);
		Assert.True(CNavalSpotting.SubmarinesHeldOff(faithful, 9, 4));
	}

	[Fact]
	public void AShipWithTorpedoesLeftPicksATargetInTheirRangeBeyondItsGunsAndItsGunsHoldTheirFire()
	{
		long Hours(string guns, string torpedoes, int hours, out CCombatSide side, out CSubUnit ship)
		{
			CCombat combat = CloseDuel(out CGameState state, out CUnit ours, out CUnit theirs, enhanced: true);
			state.Defines.Set(CManpower.MilitarySection, CNavalWeapons.Rounds, CFixedPoint.FromInt(1));
			ship = ours.SubUnits[0];
			// Twenty apart: beyond guns that reach 5, within torpedoes that reach 35.
			ship.Distance = CFixedPoint.FromInt(10);
			theirs.SubUnits[0].Distance = CFixedPoint.FromInt(10);
			ship.Stats.Values.Set(CNavalBattle.FiringDistance, CFixedPoint.Parse("0.05"));
			ship.Stats.Values.Set(CNavalFire.SeaAttack, CFixedPoint.Parse(guns));
			ship.Stats.Values.Set(CNavalWeapons.TorpedoAttack, CFixedPoint.Parse(torpedoes));
			ship.Stats.Values.Set(CNavalWeapons.TorpedoDistance, CFixedPoint.Parse("0.35"));
			state.Random.Seed(11);
			for (int hour = 0; hour < hours; hour++)
			{
				ship.Distance = CFixedPoint.FromInt(10);   // held where it is, whatever it closed by
				CNavalFire.Attack(state, combat, combat.Attacker);
			}
			side = combat.Attacker;
			return theirs.SubUnits[0].PendingStrengthDamage;
		}

		// Guns alone see nothing that far off, and nothing is hit.
		Assert.Equal(0, Hours("20", "0", 1, out _, out CSubUnit gunsOnly));
		Assert.Equal(0, gunsOnly.TargetId);
		// With torpedoes the target is picked and hit by them alone: the guns' figure changes nothing.
		long torpedoes = Hours("0", "20", 1, out CCombatSide side, out CSubUnit ship);
		Assert.True(torpedoes > 0);
		Assert.Equal(1, side.TorpedoRounds[ship]);
		Assert.Equal(torpedoes, Hours("20", "20", 1, out _, out _));
		// Its rounds spent, the second hour adds nothing: the target it may keep is still beyond its guns.
		Assert.Equal(torpedoes, Hours("20", "20", 2, out _, out _));
	}

	[Fact]
	public void AnEnhancedGamesTorpedoesFireInTheirRangeForTheDefinesRoundsAndAFaithfulGameHasNone()
	{
		long Hour(bool enhanced, string torpedoes, string range, out CCombatSide side, out CSubUnit ship, int hours = 1)
		{
			CCombat combat = CloseDuel(out CGameState state, out CUnit ours, out CUnit theirs, enhanced);
			state.Defines.Set(CManpower.MilitarySection, CNavalWeapons.Rounds, CFixedPoint.FromInt(2));
			ship = ours.SubUnits[0];
			ship.Stats.Values.Set(CNavalWeapons.TorpedoAttack, CFixedPoint.Parse(torpedoes));
			ship.Stats.Values.Set(CNavalWeapons.TorpedoDistance, CFixedPoint.Parse(range));
			state.Random.Seed(11);
			for (int hour = 0; hour < hours; hour++)
			{
				CNavalFire.Attack(state, combat, combat.Attacker);
			}
			side = combat.Attacker;
			return theirs.SubUnits[0].PendingStrengthDamage;
		}

		long guns = Hour(true, "0", "0", out _, out _);
		Assert.True(guns > 0);
		// A faithful game reads nothing of the figures.
		Assert.Equal(guns, Hour(false, "20", "0.1", out CCombatSide faithful, out _));
		Assert.Empty(faithful.TorpedoRounds);
		// In range - 1 and 1 within 10 - the torpedoes land on top of the guns, the round counted.
		Assert.True(Hour(true, "20", "0.1", out CCombatSide side, out CSubUnit ship) > guns);
		Assert.Equal(1, side.TorpedoRounds[ship]);
		// Out of range - 1 and 1 beyond 1 - they do not, and nothing is counted.
		Assert.Equal(guns, Hour(true, "20", "0.01", out CCombatSide outOfRange, out _));
		Assert.Empty(outOfRange.TorpedoRounds);
		// Three hours with the define's two rounds: fired in two of them and no more.
		Hour(true, "20", "0.1", out CCombatSide spent, out CSubUnit spentShip, hours: 3);
		Assert.Equal(2, spent.TorpedoRounds[spentShip]);
	}

	[Fact]
	public void TheFiringCountrysTorpedoHitChanceTakesPointsOffBothChancesOfAvoidingItsTorpedoesNeverBelowNought()
	{
		long Hour(string avoid, string sharper, bool enhanced = true)
		{
			CCombat combat = CloseDuel(out CGameState state, out CUnit ours, out CUnit theirs, enhanced);
			state.Defines.Set(CManpower.MilitarySection, CNavalWeapons.AvoidChance, CFixedPoint.Parse(avoid));
			state.Defines.Set(CManpower.MilitarySection, CNavalWeapons.AvoidChanceAtNoDefence, CFixedPoint.Parse(avoid));
			state.Country(ours.Owner)!.Technology.Set(CNavalWeapons.HitChanceKind, CFixedPoint.Parse(sharper));
			CSubUnit ship = ours.SubUnits[0];
			ship.Stats.Values.Set(CNavalWeapons.TorpedoAttack, CFixedPoint.FromInt(20));
			ship.Stats.Values.Set(CNavalWeapons.TorpedoDistance, CFixedPoint.Parse("0.1"));
			theirs.SubUnits[0].Stats.Values.Set(CNavalWeapons.TorpedoDefence, CFixedPoint.FromInt(5));
			state.Random.Seed(11);
			CNavalFire.Attack(state, combat, combat.Attacker);
			return theirs.SubUnits[0].PendingStrengthDamage;
		}

		long sure = Hour("0", "0");
		long dodged = Hour("90", "0");
		Assert.True(dodged < sure);
		// Ninety points off a ninety: every torpedo lands, met by the torpedo defence or not, as at no chance at all.
		Assert.Equal(sure, Hour("90", "90"));
		// More points than the chance leave it at nought, not below.
		Assert.Equal(sure, Hour("90", "150"));
		// Some points: some more torpedoes land.
		Assert.InRange(Hour("90", "40"), dodged + 1, sure - 1);
		// The torpedoes have no figure in a faithful game, nor does the modifier.
		Assert.Equal(Hour("90", "0", enhanced: false), Hour("90", "90", enhanced: false));
		CGameState faithful = State(out CCountry germany, out _);
		germany.Technology.Set(CNavalWeapons.HitChanceKind, CFixedPoint.FromInt(5));
		Assert.Equal(0, CNavalWeapons.CountryFigure(faithful, germany.Tag, CNavalWeapons.HitChanceKind));
	}

	[Fact]
	public void AShipsOwnHitChancesTakePointsOffItsTargetsChancesOfAvoidingItsGunsAndTorpedoes()
	{
		long Guns(string avoid, string sharper, bool enhanced = true)
		{
			CCombat combat = CloseDuel(out CGameState state, out CUnit ours, out CUnit theirs, enhanced);
			state.Defines.Set(CManpower.MilitarySection, CNavalFire.AvoidChance, CFixedPoint.Parse(avoid));
			ours.SubUnits[0].Stats.Values.Set(CNavalWeapons.GunHitChance, CFixedPoint.Parse(sharper));
			state.Random.Seed(11);
			CNavalFire.Attack(state, combat, combat.Attacker);
			return theirs.SubUnits[0].PendingStrengthDamage;
		}

		long Torpedoes(string avoid, string sharper)
		{
			CCombat combat = CloseDuel(out CGameState state, out CUnit ours, out CUnit theirs, enhanced: true);
			state.Defines.Set(CManpower.MilitarySection, CNavalWeapons.AvoidChance, CFixedPoint.Parse(avoid));
			state.Defines.Set(CManpower.MilitarySection, CNavalWeapons.AvoidChanceAtNoDefence, CFixedPoint.Parse(avoid));
			CSubUnit ship = ours.SubUnits[0];
			ship.Stats.Values.Set(CNavalWeapons.TorpedoAttack, CFixedPoint.FromInt(20));
			ship.Stats.Values.Set(CNavalWeapons.TorpedoDistance, CFixedPoint.Parse("0.1"));
			ship.Stats.Values.Set(CNavalWeapons.TorpedoHitChance, CFixedPoint.Parse(sharper));
			state.Random.Seed(11);
			CNavalFire.Attack(state, combat, combat.Attacker);
			return theirs.SubUnits[0].PendingStrengthDamage;
		}

		// Ninety points off a ninety: every gun hit lands, as at no chance at all; some points, some more.
		Assert.True(Guns("90", "0") < Guns("0", "0"));
		Assert.Equal(Guns("0", "0"), Guns("90", "90"));
		Assert.InRange(Guns("90", "40"), Guns("90", "0") + 1, Guns("0", "0") - 1);
		// A faithful game asks nothing of the figure.
		Assert.Equal(Guns("90", "0", enhanced: false), Guns("90", "90", enhanced: false));
		// The same for the torpedoes.
		Assert.True(Torpedoes("90", "0") < Torpedoes("0", "0"));
		Assert.Equal(Torpedoes("0", "0"), Torpedoes("90", "90"));
	}

	[Fact]
	public void TheFiringCountrysTorpedoCriticalModifiersAddToTheTwoDefines()
	{
		long Hour(string chance, string damage, string moreChance, string moreDamage)
		{
			CCombat combat = CloseDuel(out CGameState state, out CUnit ours, out CUnit theirs, enhanced: true);
			state.Defines.Set(CManpower.MilitarySection, CNavalWeapons.AvoidChance, CFixedPoint.Zero);
			state.Defines.Set(CManpower.MilitarySection, CNavalWeapons.AvoidChanceAtNoDefence, CFixedPoint.Zero);
			state.Defines.Set(CManpower.MilitarySection, CNavalWeapons.CriticalChance, CFixedPoint.Parse(chance));
			state.Defines.Set(CManpower.MilitarySection, CNavalWeapons.CriticalDamage, CFixedPoint.Parse(damage));
			CCountry country = state.Country(ours.Owner)!;
			country.Technology.Set(CNavalWeapons.CriticalChanceKind, CFixedPoint.Parse(moreChance));
			country.Technology.Set(CNavalWeapons.CriticalDamageKind, CFixedPoint.Parse(moreDamage));
			CSubUnit ship = ours.SubUnits[0];
			ship.Stats.Values.Set(CNavalWeapons.TorpedoAttack, CFixedPoint.FromInt(20));
			ship.Stats.Values.Set(CNavalWeapons.TorpedoDistance, CFixedPoint.Parse("0.1"));
			state.Random.Seed(11);
			CNavalFire.Attack(state, combat, combat.Attacker);
			return theirs.SubUnits[0].PendingStrengthDamage;
		}

		// Every torpedo a critical hit at twice the damage, by the defines alone or by the modifiers alone.
		long byDefines = Hour("100", "2", "0", "0");
		Assert.Equal(byDefines, Hour("0", "2", "100", "0"));
		Assert.Equal(byDefines, Hour("100", "0", "0", "2"));
		Assert.Equal(byDefines, Hour("60", "1.5", "40", "0.5"));
		// More damage on a critical hit than without the modifier.
		Assert.True(Hour("100", "2", "0", "1") > byDefines);
	}

	[Fact]
	public void TheTargetsCountrysGunCriticalRiskAddsToTheGunsCriticalChanceOnItsTorpedoShips()
	{
		long Hour(string chance, string risk, bool torpedoes)
		{
			CCombat combat = CloseDuel(out CGameState state, out CUnit ours, out CUnit theirs, enhanced: true);
			state.Defines.Set(CManpower.MilitarySection, CNavalFire.CriticalChance, CFixedPoint.Parse(chance));
			state.Defines.Set(CManpower.MilitarySection, CNavalFire.CriticalDamage, CFixedPoint.FromInt(3));
			state.Country(theirs.Owner)!.Technology.Set(CNavalWeapons.GunCriticalRiskKind, CFixedPoint.Parse(risk));
			if (torpedoes)
			{
				theirs.SubUnits[0].Stats.Values.Set(CNavalWeapons.TorpedoAttack, CFixedPoint.FromInt(5));
			}
			state.Random.Seed(11);
			CNavalFire.Attack(state, combat, combat.Attacker);
			return theirs.SubUnits[0].PendingStrengthDamage;
		}

		// Every gun hit a critical one, by the define or by the target's risk - on a ship that carries torpedoes alone.
		long allCritical = Hour("100", "0", true);
		Assert.Equal(allCritical, Hour("0", "100", true));
		Assert.Equal(allCritical, Hour("60", "40", true));
		Assert.Equal(Hour("0", "0", false), Hour("0", "100", false));
		Assert.True(allCritical > Hour("0", "0", true));
	}

	[Fact]
	public void InAGameWithTacticsAtSeaASurfaceShipFiresTorpedoesOnlyUnderATacticThatFreesThemAndASubmarineUnderAny()
	{
		CCombatTactic plain = NavalTactic(1, "line_of_battle", null);
		var torpedoAttack = new CCombatTactic("torpedo_attack", 2) { Base = CFixedPoint.FromInt(10), Torpedoes = true };
		long Hour(CCombatTactic? tactic, string torpedoes, out CCombatSide side)
		{
			CCombat combat = CloseDuel(out CGameState state, out CUnit ours, out CUnit theirs, enhanced: true,
				navalTactics: new[] { plain, torpedoAttack });
			CSubUnit ship = ours.SubUnits[0];
			ship.Stats.Values.Set(CNavalWeapons.TorpedoAttack, CFixedPoint.Parse(torpedoes));
			ship.Stats.Values.Set(CNavalWeapons.TorpedoDistance, CFixedPoint.Parse("0.1"));
			combat.Attacker.Tactic = tactic;
			state.Random.Seed(11);
			CNavalFire.Attack(state, combat, combat.Attacker);
			side = combat.Attacker;
			return theirs.SubUnits[0].PendingStrengthDamage;
		}

		long guns = Hour(plain, "0", out _);
		// Under a tactic that does not free them the torpedoes are held: the guns' damage, no round counted.
		Assert.Equal(guns, Hour(plain, "20", out CCombatSide held));
		Assert.Empty(held.TorpedoRounds);
		Assert.Equal(guns, Hour(null, "20", out _));
		// Under one that does, they fire.
		Assert.True(Hour(torpedoAttack, "20", out CCombatSide freed) > guns);
		Assert.Single(freed.TorpedoRounds);

		// A submarine fires its torpedoes under any tactic; a game with no tactics at sea frees every ship's.
		CCombat duel = CloseDuel(out CGameState withTactics, out CUnit fleet, out _, enhanced: true,
			navalTactics: new[] { plain, torpedoAttack });
		duel.Attacker.Tactic = plain;
		CSubUnit submarine = Fleet(withTactics, withTactics.Country(Ger)!, Bight, Submarine).SubUnits[0];
		submarine.Stats.Values.Set(CNavalWeapons.TorpedoAttack, CFixedPoint.FromInt(20));
		fleet.SubUnits[0].Stats.Values.Set(CNavalWeapons.TorpedoAttack, CFixedPoint.FromInt(20));
		Assert.True(CNavalWeapons.HasTorpedoes(withTactics, duel.Attacker, submarine));
		Assert.False(CNavalWeapons.HasTorpedoes(withTactics, duel.Attacker, fleet.SubUnits[0]));
		CCombat untacticked = CloseDuel(out CGameState without, out CUnit other, out _, enhanced: true);
		other.SubUnits[0].Stats.Values.Set(CNavalWeapons.TorpedoAttack, CFixedPoint.FromInt(20));
		Assert.True(CNavalWeapons.HasTorpedoes(without, untacticked.Attacker, other.SubUnits[0]));
	}

	[Fact]
	public void ATacticAtSeaAddsNothingWhileWhatCancelsItHoldsForItsSide()
	{
		var cancelled = new CCombatCondition(ECombatCondition.All);
		cancelled.Children.Add(new CCombatCondition(ECombatCondition.EnemyTechnology, amount: 3, name: "mediumwarship_surface_radar"));
		var smoke = new CCombatTactic("smoke_screen", 1) { Defender = CFixedPoint.Parse("-0.3"), CancelledBy = cancelled };
		CCombat combat = CloseDuel(out CGameState state, out _, out _, enhanced: true, navalTactics: new[] { smoke });
		combat.Attacker.Tactic = smoke;

		CCombatTactics.SumEffects(combat, state);
		Assert.Equal(CFixedPoint.Parse("-0.3"), combat.TacticDefender);
		// Poland's ships fight on the other side: its radar at 3 cancels the smoke, and an hour of the battle sums again.
		state.Country(Pol)!.TechnologyLevels["mediumwarship_surface_radar"] = 3;
		CCombatTactics.SumEffects(combat, state);
		Assert.Equal(CFixedPoint.Zero, combat.TacticDefender);
		// Without the game nothing is asked, as a land battle's sum asks nothing.
		CCombatTactics.SumEffects(combat);
		Assert.Equal(CFixedPoint.Parse("-0.3"), combat.TacticDefender);
	}

	[Fact]
	public void ATacticAtSeaAsksWhetherTheSideCarriesTorpedoesAndWhatTechnologyEitherSidesCountriesHold()
	{
		CCombat combat = CloseDuel(out CGameState state, out CUnit ours, out _, enhanced: true);
		var torpedoes = new CCombatCondition(ECombatCondition.HasTorpedoes);
		var radar = new CCombatCondition(ECombatCondition.Technology, amount: 2, name: "mediumwarship_surface_radar");
		var enemyRadar = new CCombatCondition(ECombatCondition.EnemyTechnology, amount: 2, name: "mediumwarship_surface_radar");

		Assert.False(torpedoes.Holds(state, combat, combat.Attacker));
		ours.SubUnits[0].Stats.Values.Set(CNavalWeapons.TorpedoAttack, CFixedPoint.FromInt(20));
		Assert.True(torpedoes.Holds(state, combat, combat.Attacker));
		Assert.False(torpedoes.Holds(state, combat, combat.Defender));

		// Germany's ships fight as the attacker: level 1 is short of 2, level 2 is enough, and the other side asks Germany's.
		state.Country(Ger)!.TechnologyLevels["mediumwarship_surface_radar"] = 1;
		Assert.False(radar.Holds(state, combat, combat.Attacker));
		state.Country(Ger)!.TechnologyLevels["mediumwarship_surface_radar"] = 2;
		Assert.True(radar.Holds(state, combat, combat.Attacker));
		Assert.False(radar.Holds(state, combat, combat.Defender));
		Assert.True(enemyRadar.Holds(state, combat, combat.Defender));
		Assert.False(enemyRadar.Holds(state, combat, combat.Attacker));
	}

	// --- an enhanced game's manoeuvre at sea ---

	private static void Choose(CGameState state, params OpenHOI3.Sim.Rules.EChoice[] choices)
	{
		state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(System.Array.Empty<OpenHOI3.Sim.Rules.EFix>(), choices));
	}

	private static void SetSpeed(CUnit fleet, string speed)
	{
		foreach (CSubUnit ship in fleet.SubUnits)
		{
			ship.Stats.Values.Set(CMovementSpeed.MaximumSpeed, CFixedPoint.Parse(speed));
		}
	}

	[Fact]
	public void UnderDamageSlowsShipsAShipAtHalfItsStrengthSailsAtThreeQuartersOfItsSpeed()
	{
		CCombat combat = CloseDuel(out CGameState state, out CUnit ours, out _, enhanced: true);
		CSubUnit ship = ours.SubUnits[0];
		ship.Strength = CFixedPoint.FromInt(50);
		Assert.Equal(20000, CNavalManoeuvre.Speed(state, ship));
		Choose(state, OpenHOI3.Sim.Rules.EChoice.DamageSlowsShips);
		Assert.Equal(15000, CNavalManoeuvre.Speed(state, ship));
		state.Defines.Set(CManpower.MilitarySection, CNavalManoeuvre.DamageSlowdown, CFixedPoint.One);
		Assert.Equal(10000, CNavalManoeuvre.Speed(state, ship));
	}

	[Fact]
	public void UnderSpeedPositioningTheFasterSurfaceSideGainsAHundredthAKnotToATenth()
	{
		CCombat combat = CloseDuel(out CGameState state, out CUnit ours, out CUnit theirs, enhanced: true);
		SetSpeed(ours, "27");
		SetSpeed(theirs, "22");
		Assert.Equal(0, CNavalManoeuvre.SpeedPositioning(state, combat.Attacker, combat.Defender));
		Choose(state, OpenHOI3.Sim.Rules.EChoice.SpeedPositioning);
		Assert.Equal(50, CNavalManoeuvre.SpeedPositioning(state, combat.Attacker, combat.Defender));
		Assert.Equal(0, CNavalManoeuvre.SpeedPositioning(state, combat.Defender, combat.Attacker));
		SetSpeed(ours, "40");
		Assert.Equal(100, CNavalManoeuvre.SpeedPositioning(state, combat.Attacker, combat.Defender));
		// A submarine counts for neither side: a side of submarines alone has no bonus and gives none.
		CUnit pack = Fleet(state, state.Country(Pol)!, Bight, Submarine);
		combat.Defender.Units.Clear();
		combat.Defender.Units.Add(pack);
		Assert.Equal(0, CNavalManoeuvre.SpeedPositioning(state, combat.Attacker, combat.Defender));
	}

	[Fact]
	public void UnderCarriersKeepDistanceACarriersFleetOpensOnASlowerEnemyAndIsCaughtByAFasterOne()
	{
		CCombat combat = CloseDuel(out CGameState state, out _, out CUnit theirs, enhanced: true);
		CUnit flattops = Fleet(state, state.Country(Ger)!, Bight, Carrier, Destroyer);
		SetSpeed(flattops, "26");
		flattops.SubUnits[1].Stats.Values.Set(CMovementSpeed.MaximumSpeed, CFixedPoint.Parse("30"));
		CSubUnit carrier = flattops.SubUnits[0];
		carrier.Distance = CFixedPoint.FromInt(30);
		Assert.Null(CNavalManoeuvre.CarrierFleetStep(state, flattops, carrier, 10000));
		Choose(state, OpenHOI3.Sim.Rules.EChoice.CarriersKeepDistance);
		// Each ship by its own speed: the carrier at 26 against submarines at 10 opens by a quarter of 16, to its reach of 100.
		Assert.Equal(4000, CNavalManoeuvre.CarrierFleetStep(state, flattops, carrier, 10000));
		carrier.Distance = CFixedPoint.FromInt(99);
		Assert.Equal(1000, CNavalManoeuvre.CarrierFleetStep(state, flattops, carrier, 10000));
		// Against destroyers at 35 it is caught by a quarter of 9; its own destroyer at 30, by a quarter of 5.
		Assert.Equal(-2250, CNavalManoeuvre.CarrierFleetStep(state, flattops, carrier, 35000));
		Assert.Equal(-1250, CNavalManoeuvre.CarrierFleetStep(state, flattops, flattops.SubUnits[1], 35000));
	}

	[Fact]
	public void UnderCarriersKeepDistanceAScreenOpensNoFurtherThanItsCarrier()
	{
		CloseDuel(out CGameState state, out _, out _, enhanced: true);
		Choose(state, OpenHOI3.Sim.Rules.EChoice.CarriersKeepDistance);
		CUnit flattops = Fleet(state, state.Country(Ger)!, Bight, Carrier, Destroyer);
		CSubUnit carrier = flattops.SubUnits[0];
		CSubUnit screen = flattops.SubUnits[1];
		carrier.Stats.Values.Set(CMovementSpeed.MaximumSpeed, CFixedPoint.FromInt(26));
		screen.Stats.Values.Set(CMovementSpeed.MaximumSpeed, CFixedPoint.FromInt(35));
		carrier.Distance = new CFixedPoint(3000);
		screen.Distance = new CFixedPoint(2500);
		// Against 10 knots the destroyer would open by a quarter of 25, but stops level with its carrier.
		Assert.Equal(500, CNavalManoeuvre.CarrierFleetStep(state, flattops, screen, 10000));
		screen.Distance = new CFixedPoint(3200);
		Assert.Equal(0, CNavalManoeuvre.CarrierFleetStep(state, flattops, screen, 10000));
	}

	[Fact]
	public void UnderNavalRolesACapitalShipHoldsAtItsShareAndASpentTorpedoScreenPullsBack()
	{
		CCombat combat = CloseDuel(out CGameState state, out CUnit ours, out _, enhanced: true);
		CSubUnit battleship = Fleet(state, state.Country(Ger)!, Bight, Battleship).SubUnits[0];
		CSubUnit destroyer = ours.SubUnits[0];
		destroyer.Stats.Values.Set(CNavalWeapons.TorpedoAttack, CFixedPoint.FromInt(20));
		state.Defines.Set(CManpower.MilitarySection, CNavalWeapons.Rounds, CFixedPoint.FromInt(3));
		combat.Attacker.TorpedoRounds[destroyer] = 3;
		// The original's half of the reach of 32, and no screen that pulls back.
		Assert.Equal(16000, CNavalManoeuvre.HoldAt(state, battleship));
		Assert.False(CNavalManoeuvre.IsSpentScreen(state, combat.Attacker, destroyer));
		Choose(state, OpenHOI3.Sim.Rules.EChoice.NavalRoles);
		state.Defines.Set(CManpower.MilitarySection, CNavalManoeuvre.CapitalHoldShare, CFixedPoint.Parse("0.75"));
		Assert.Equal(24000, CNavalManoeuvre.HoldAt(state, battleship));
		Assert.True(CNavalManoeuvre.IsSpentScreen(state, combat.Attacker, destroyer));
		Assert.Equal(15000, CNavalManoeuvre.WithdrawTo(state, destroyer));      // three quarters of its reach of 20
		combat.Attacker.TorpedoRounds[destroyer] = 2;
		Assert.False(CNavalManoeuvre.IsSpentScreen(state, combat.Attacker, destroyer));
	}

	[Fact]
	public void UnderSightingSetsDistanceRainDrawsTheShipsUpNearerToAQuarterAtLeast()
	{
		CCombat combat = CloseDuel(out CGameState state, out CUnit ours, out _, enhanced: true);
		state.Province(combat.Province).Weather.Precipitation = CFixedPoint.FromInt(50);
		state.Defines.Set(CManpower.MilitarySection, CNavalManoeuvre.RainStartDistance, CFixedPoint.Parse("-0.01"));
		Assert.Equal(1000, CNavalManoeuvre.StartShare(state, combat, ours));
		Choose(state, OpenHOI3.Sim.Rules.EChoice.SightingSetsDistance);
		bool night = OpenHOI3.Sim.Weather.CDaylight.IsNight(state, state.Province(combat.Province));
		Assert.Equal(night ? 250 : 500, CNavalManoeuvre.StartShare(state, combat, ours));
		state.Province(combat.Province).Weather.Precipitation = CFixedPoint.FromInt(100);
		Assert.Equal(250, CNavalManoeuvre.StartShare(state, combat, ours));
	}

	[Fact]
	public void UnderSubAmbushASurprisedSubmarinesTorpedoesCountItsOwnDistanceAlone()
	{
		CCombat combat = CloseDuel(out CGameState state, out _, out CUnit theirs, enhanced: true);
		CSubUnit submarine = Fleet(state, state.Country(Ger)!, Bight, Submarine).SubUnits[0];
		submarine.Distance = CFixedPoint.FromInt(2);
		CSubUnit target = theirs.SubUnits[0];
		target.Distance = CFixedPoint.FromInt(30);
		combat.Attacker.SurprisedShips.Add(submarine);
		Choose(state, OpenHOI3.Sim.Rules.EChoice.SubSurprisePerShip);
		Assert.Equal(32000, CNavalManoeuvre.TorpedoApart(state, combat.Attacker, submarine, target));
		Choose(state, OpenHOI3.Sim.Rules.EChoice.SubSurprisePerShip, OpenHOI3.Sim.Rules.EChoice.SubAmbush);
		Assert.Equal(2000, CNavalManoeuvre.TorpedoApart(state, combat.Attacker, submarine, target));
		// The surprise over, the ambush is.
		combat.Attacker.SurprisedShips.Clear();
		Assert.Equal(32000, CNavalManoeuvre.TorpedoApart(state, combat.Attacker, submarine, target));
		// Under the side's surprise, the side's.
		Choose(state, OpenHOI3.Sim.Rules.EChoice.SubAmbush);
		combat.Attacker.HadSurprise = true;
		Assert.Equal(2000, CNavalManoeuvre.TorpedoApart(state, combat.Attacker, submarine, target));
	}

	[Fact]
	public void AnEnhancedAdmiralsDamageControlTakesItsShareOffEachHitsStrength()
	{
		long Damage(string reduction, bool enhanced)
		{
			CCombat combat = CloseDuel(out CGameState state, out _, out CUnit theirs, enhanced);
			theirs.Leader = Admiral(1, 1, (ETraitEffect.OpenhoiDamageReduction, reduction));
			state.Random.Seed(11);
			CNavalFire.Attack(state, combat, combat.Attacker);
			return theirs.SubUnits[0].PendingStrengthDamage;
		}

		long plain = Damage("0", enhanced: true);
		Assert.True(plain > 0);
		Assert.InRange(Damage("0.5", enhanced: true), plain / 2 - 2, plain / 2);
		Assert.Equal(0, Damage("1.5", enhanced: true));        // never more than all of it
		Assert.Equal(Damage("0", enhanced: false), Damage("0.5", enhanced: false));
	}

	[Fact]
	public void AnEnhancedGamesCarrierConditionAsksTheLeadersOwnFleetWhereOneIsAsked()
	{
		CCombat combat = CloseDuel(out CGameState state, out CUnit ours, out _, enhanced: true);
		var carrier = new CCombatCondition(ECombatCondition.HasCarrier);
		var noCarrier = new CCombatCondition(ECombatCondition.HasCarrier, wanted: false);
		Assert.False(carrier.Holds(state, combat, combat.Attacker));
		Assert.True(noCarrier.Holds(state, combat, combat.Attacker));

		CUnit flattops = Fleet(state, state.Country(Ger)!, Bight, Carrier);
		combat.Attacker.Units.Add(flattops);
		CLeader admiral = Admiral(3);
		ours.Leader = admiral;
		Assert.True(carrier.Holds(state, combat, combat.Attacker));
		// A gainable trait asks the leader's own fleet: the destroyers' admiral has none.
		Assert.False(carrier.Holds(state, combat, combat.Attacker, admiral));
		flattops.Leader = admiral;
		Assert.True(carrier.Holds(state, combat, combat.Attacker, admiral));
		Assert.False(carrier.Holds(state, combat, combat.Defender));

		// Its capital ships are carriers, which the capital condition does not count; a battleship it does.
		var capital = new CCombatCondition(ECombatCondition.HasCapital);
		Assert.False(capital.Holds(state, combat, combat.Attacker, admiral));
		flattops.SubUnits.Add(Fleet(state, state.Country(Ger)!, Bight, Battleship).SubUnits[0]);
		flattops.SubUnits[^1].Unit = flattops;
		Assert.True(capital.Holds(state, combat, combat.Attacker, admiral));

		// A faithful game never answers it.
		state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules());
		Assert.False(capital.Holds(state, combat, combat.Attacker, admiral));
		Assert.False(carrier.Holds(state, combat, combat.Attacker));
		Assert.False(noCarrier.Holds(state, combat, combat.Attacker));
	}

	[Fact]
	public void UnderCarriersKeepDistanceACarriersFleetSailsOnIntoSubmarinesAlone()
	{
		CCombat combat = CloseDuel(out CGameState state, out _, out CUnit theirs, enhanced: true);
		CUnit flattops = Fleet(state, state.Country(Ger)!, Bight, Carrier, Destroyer);
		CUnit wolfpack = Fleet(state, state.Country(Pol)!, Bight, Submarine, Submarine);
		combat.Defender.Units.Clear();
		combat.Defender.Units.Add(wolfpack);
		// The original's carrier fleet stands, whatever it meets.
		Assert.True(CNavalManoeuvre.HoldsAsCarrierFleet(state, flattops, combat.Defender));
		Choose(state, OpenHOI3.Sim.Rules.EChoice.CarriersKeepDistance);
		Assert.False(CNavalManoeuvre.HoldsAsCarrierFleet(state, flattops, combat.Defender));
		// One surface ship among them, and it keeps its distance again.
		combat.Defender.Units.Add(theirs);
		Assert.True(CNavalManoeuvre.HoldsAsCarrierFleet(state, flattops, combat.Defender));
	}

	[Fact]
	public void OnlySubmarinesHoldsForASideOfSubmarinesAlone()
	{
		CCombat combat = CloseDuel(out CGameState state, out CUnit ours, out _, enhanced: true);
		var only = new CCombatCondition(ECombatCondition.OnlySubmarines);
		var notOnly = new CCombatCondition(ECombatCondition.OnlySubmarines, wanted: false);
		Assert.False(only.Holds(state, combat, combat.Attacker));
		Assert.True(notOnly.Holds(state, combat, combat.Attacker));
		combat.Attacker.Units.Clear();
		Assert.False(only.Holds(state, combat, combat.Attacker));     // no ships, no submarines
		combat.Attacker.Units.Add(Fleet(state, state.Country(Ger)!, Bight, Submarine, Submarine));
		Assert.True(only.Holds(state, combat, combat.Attacker));
		Assert.False(notOnly.Holds(state, combat, combat.Attacker));
		combat.Attacker.Units.Add(ours);
		Assert.False(only.Holds(state, combat, combat.Attacker));
	}

	[Fact]
	public void EnemyOnlySubmarinesAndHasShipTypeAskTheOtherSideAndTheSidesOwnShips()
	{
		CCombat combat = CloseDuel(out CGameState state, out _, out _, enhanced: true);
		var enemySubs = new CCombatCondition(ECombatCondition.EnemyOnlySubmarines);
		var destroyers = new CCombatCondition(ECombatCondition.HasShipType, name: "Destroyer");
		var carriers = new CCombatCondition(ECombatCondition.HasShipType, name: "carrier");
		Assert.False(enemySubs.Holds(state, combat, combat.Attacker));
		Assert.True(destroyers.Holds(state, combat, combat.Attacker));     // matched without case
		Assert.False(carriers.Holds(state, combat, combat.Attacker));
		combat.Defender.Units.Clear();
		combat.Defender.Units.Add(Fleet(state, state.Country(Pol)!, Bight, Submarine));
		Assert.True(enemySubs.Holds(state, combat, combat.Attacker));
		Assert.False(enemySubs.Holds(state, combat, combat.Defender));
	}

	[Fact]
	public void AnEnhancedGamesTorpedoDefenceAvoidsTorpedoesAtItsOwnChance()
	{
		long Torpedoes(string defence)
		{
			CCombat combat = CloseDuel(out CGameState state, out CUnit ours, out CUnit theirs, enhanced: true);
			state.Defines.Set(CManpower.MilitarySection, CNavalWeapons.AvoidChance, CFixedPoint.FromInt(99));
			ours.SubUnits[0].Stats.Values.Set(CNavalFire.SeaAttack, CFixedPoint.Zero);
			ours.SubUnits[0].Stats.Values.Set(CNavalWeapons.TorpedoAttack, CFixedPoint.FromInt(20));
			ours.SubUnits[0].Stats.Values.Set(CNavalWeapons.TorpedoDistance, CFixedPoint.Parse("0.1"));
			theirs.SubUnits[0].Stats.Values.Set(CNavalWeapons.TorpedoDefence, CFixedPoint.Parse(defence));
			state.Random.Seed(5);
			CNavalFire.Attack(state, combat, combat.Attacker);
			return theirs.SubUnits[0].PendingStrengthDamage;
		}

		// A ship with torpedoes and no guns still picks its target and fires them.
		long open = Torpedoes("0");
		Assert.True(open > 0);
		// Meeting all twenty at 99 in a hundred, next to nothing lands.
		Assert.True(Torpedoes("1000") < open);
	}

	[Fact]
	public void ATorpedoNotMetByDefenceMissesAtItsOwnDefineAndAtTheGunsWhereNoneIsGiven()
	{
		long Torpedoes(string? atNoDefence, string flat)
		{
			CCombat combat = CloseDuel(out CGameState state, out CUnit ours, out CUnit theirs, enhanced: true);
			state.Defines.Set(CManpower.MilitarySection, CNavalFire.AvoidChance, CFixedPoint.Parse(flat));
			if (atNoDefence is not null)
			{
				state.Defines.Set(CManpower.MilitarySection, CNavalWeapons.AvoidChanceAtNoDefence, CFixedPoint.Parse(atNoDefence));
			}
			ours.SubUnits[0].Stats.Values.Set(CNavalFire.SeaAttack, CFixedPoint.Zero);
			ours.SubUnits[0].Stats.Values.Set(CNavalWeapons.TorpedoAttack, CFixedPoint.FromInt(20));
			ours.SubUnits[0].Stats.Values.Set(CNavalWeapons.TorpedoDistance, CFixedPoint.Parse("0.1"));
			state.Random.Seed(5);
			CNavalFire.Attack(state, combat, combat.Attacker);
			return theirs.SubUnits[0].PendingStrengthDamage;
		}

		// No define of the torpedoes' own: the guns' miss chance, nought here, lets every torpedo land.
		long landing = Torpedoes(null, "0");
		Assert.True(landing > 0);
		// Their own define at 99 takes the place of the guns' nought.
		Assert.True(Torpedoes("99", "0") < landing);
		// And their own at nought takes the place of the guns' 99: the same as all landing.
		Assert.Equal(landing, Torpedoes("0", "99"));
	}

	[Fact]
	public void AnEnhancedGamesShipWithTorpedoesLeftClosesInsideHalfItsReach()
	{
		CSubUnit Moved(bool enhanced)
		{
			CCombat combat = CloseDuel(out CGameState state, out CUnit ours, out CUnit theirs, enhanced);
			CSubUnit ship = ours.SubUnits[0];
			ship.Stats.Values.Set(CNavalWeapons.TorpedoAttack, CFixedPoint.FromInt(5));
			ship.Stats.Values.Set(CNavalWeapons.TorpedoDistance, CFixedPoint.Parse("0.05"));
			// Inside half its reach of 20 with a target in reach, out of its torpedo range of 5.
			ship.Distance = CFixedPoint.FromInt(5);
			theirs.SubUnits[0].Distance = CFixedPoint.FromInt(10);
			CNavalFire.Attack(state, combat, combat.Attacker);
			return ship;
		}

		// The original's ship holds where it is; one with torpedoes comes in by a quarter of its speed.
		Assert.Equal(CFixedPoint.FromInt(5), Moved(false).Distance);
		Assert.True(Moved(true).Distance < CFixedPoint.FromInt(5));
	}

	[Fact]
	public void AnEnhancedGamesArmourTakesTheDefinesShareOffAGunsHitThatDoesNotPierceIt()
	{
		long Damage(bool enhanced, string armour, out long draws)
		{
			CCombat combat = CloseDuel(out CGameState state, out CUnit ours, out CUnit theirs, enhanced);
			state.Defines.Set(CManpower.MilitarySection, CNavalWeapons.DeflectionStrength, CFixedPoint.Parse("0.5"));
			ours.SubUnits[0].Stats.Values.Set(CNavalWeapons.Piercing, CFixedPoint.FromInt(5));
			theirs.SubUnits[0].Stats.Values.Set(CNavalWeapons.Armour, CFixedPoint.Parse(armour));
			state.Random.Seed(3);
			long before = state.Random.Draws;
			CNavalFire.Attack(state, combat, combat.Attacker);
			draws = state.Random.Draws - before;
			return theirs.SubUnits[0].PendingStrengthDamage;
		}

		long pierced = Damage(true, "5", out long piercedDraws);
		// Armour above the piercing: half of each hit kept, the rolls the same.
		long deflected = Damage(true, "6", out long deflectedDraws);
		Assert.Equal(piercedDraws, deflectedDraws);
		Assert.True(deflected < pierced && deflected >= pierced / 2 - 10);
		// A faithful game reads no armour at sea.
		Assert.Equal(pierced, Damage(false, "6", out _));
	}

	[Fact]
	public void AShipWithNoTargetRunsInAndOneBreakingAwayDrawsOff()
	{
		CGameState state = State(out CCountry germany, out CCountry poland);
		CUnit ours = Fleet(state, germany, Bight, Transport);
		CUnit theirs = Fleet(state, poland, Bight, Transport);
		CCombat combat = Battle(state, ours, theirs);
		ours.SubUnits[0].Distance = CFixedPoint.FromInt(50);
		theirs.SubUnits[0].Distance = CFixedPoint.FromInt(50);
		theirs.Disengage = 1;

		// No sea attack, so no target: in by its whole speed of 20.
		CNavalFire.Attack(state, combat, combat.Attacker);
		Assert.Equal(CFixedPoint.FromInt(30), ours.SubUnits[0].Distance);
		// A fleet that is breaking away opens by half its speed over its hull, and counts an hour more.
		CNavalFire.Attack(state, combat, combat.Defender);
		Assert.Equal(CFixedPoint.FromInt(60), theirs.SubUnits[0].Distance);
		Assert.Equal(2, theirs.Disengage);

		// Never nearer than 1.
		CNavalFire.Attack(state, combat, combat.Attacker);
		CNavalFire.Attack(state, combat, combat.Attacker);
		Assert.Equal(CFixedPoint.One, ours.SubUnits[0].Distance);
	}

	[Fact]
	public void AShipInAFleetWithACarrierHoldsOff()
	{
		CGameState state = State(out CCountry germany, out CCountry poland);
		CUnit ours = Fleet(state, germany, Bight, Carrier, Transport);
		CUnit theirs = Fleet(state, poland, Bight, Transport);
		CCombat combat = Battle(state, ours, theirs);
		ours.SubUnits[1].Distance = CFixedPoint.FromInt(50);

		CNavalFire.Attack(state, combat, combat.Attacker);
		Assert.Equal(CFixedPoint.FromInt(50), ours.SubUnits[1].Distance);
	}

	[Fact]
	public void AShipsNotesComeOffWholeAndOneLeftUnderATenthIsSunk()
	{
		CGameState state = State(out CCountry germany, out CCountry poland);
		CUnit ours = Fleet(state, germany, Bight, Destroyer, Destroyer);
		CUnit theirs = Fleet(state, poland, Bight, Destroyer);
		CCombat combat = Battle(state, ours, theirs);
		ours.SubUnits[0].PendingStrengthDamage = 2500;
		ours.SubUnits[0].PendingOrganisationDamage = 99000;
		CSubUnit doomed = ours.SubUnits[1];
		doomed.PendingStrengthDamage = 99950;

		CNavalLosses.Settle(state, combat.Attacker);
		Assert.Equal(CFixedPoint.Parse("97.5"), ours.SubUnits[0].Strength);
		Assert.Equal(CFixedPoint.Zero, ours.SubUnits[0].Organisation);
		Assert.Equal(0, ours.SubUnits[0].PendingStrengthDamage);
		Assert.Equal(CFixedPoint.Parse("0.05"), doomed.Strength);

		CNavalLosses.RemoveSunk(state, combat.Attacker);
		Assert.Equal(new[] { doomed }, combat.Attacker.Sunk);
		Assert.Single(ours.SubUnits);
		Assert.False(ours.IsRemoved);

		// The last ship takes the fleet with it.
		ours.SubUnits[0].Strength = CFixedPoint.Zero;
		CNavalLosses.RemoveSunk(state, combat.Attacker);
		Assert.True(ours.IsRemoved);
		Assert.Empty(combat.Attacker.Units);
	}

	[Fact]
	public void AShipCountsOnItsSidesLossesOnlyWhereItsNotesPassItsStrength()
	{
		CGameState state = State(out CCountry germany, out CCountry poland);
		CUnit ours = Fleet(state, germany, Bight, Destroyer, Destroyer, Destroyer);
		CUnit theirs = Fleet(state, poland, Bight, Destroyer);
		CCombat combat = Battle(state, ours, theirs);
		ours.SubUnits[0].PendingStrengthDamage = 99950;       // sunk with a little left, and not counted
		ours.SubUnits[1].PendingStrengthDamage = 100000;      // to nothing exactly, not counted
		ours.SubUnits[2].PendingStrengthDamage = 100001;      // past it: one

		CNavalLosses.Settle(state, combat.Attacker);
		CNavalLosses.Settle(state, combat.Defender);

		Assert.Equal(CFixedPoint.One, combat.Attacker.Losses);
		Assert.Equal(CFixedPoint.Zero, combat.Defender.Losses);
	}

	// --- the end ---

	[Fact]
	public void ASideWhoseShipsAverageUnderOneOrganisationHasLost()
	{
		CGameState state = State(out CCountry germany, out CCountry poland);
		CUnit ours = Fleet(state, germany, Bight, Destroyer, Destroyer);
		CUnit theirs = Fleet(state, poland, Bight, Destroyer);
		CCombat combat = Battle(state, ours, theirs);

		Assert.False(CNavalBattle.HasLost(combat.Attacker));
		ours.SubUnits[0].Organisation = CFixedPoint.Parse("1.999");
		ours.SubUnits[1].Organisation = CFixedPoint.Zero;
		Assert.True(CNavalBattle.HasLost(combat.Attacker));
		ours.SubUnits[0].Organisation = CFixedPoint.FromInt(2);
		Assert.False(CNavalBattle.HasLost(combat.Attacker));
	}

	[Fact]
	public void ABeatenFleetRunsForThePortItLiesOff()
	{
		CGameState state = State(out CCountry germany, out CCountry poland);
		CUnit inBight = Fleet(state, germany, Bight, Destroyer);
		CUnit inDeep = Fleet(state, germany, Deep, Destroyer);
		CUnit inFar = Fleet(state, germany, Far, Destroyer);

		Assert.Equal(Kiel, CNavalRetreat.FindRetreatProvince(state, inBight));
		// Off an enemy's port: the water with a harbour of its own beside it.
		Assert.Equal(Bight, CNavalRetreat.FindRetreatProvince(state, inDeep));
		Assert.Equal(Deep, CNavalRetreat.FindRetreatProvince(state, inFar));

		CUnit theirs = Fleet(state, poland, Bight, Destroyer);
		CCombat combat = Battle(state, inBight, theirs);
		CNavalRetreat.Retreat(state, inBight, combat.Attacker);
		Assert.True(inBight.IsRetreating);
		Assert.Equal(new[] { Kiel }, inBight.Path);
		Assert.Empty(inBight.Combats);
	}

	[Fact]
	public void AFleetOrderedOutOfABattleCountsFourHoursBeforeItGoes()
	{
		CGameState state = State(out CCountry germany, out CCountry poland);
		CUnit ours = Fleet(state, germany, Bight, Transport);
		CUnit theirs = Fleet(state, poland, Bight, Transport);
		CCombat combat = Battle(state, ours, theirs);
		combat.Duration = 10;

		var order = new CMoveUnitCommand(Ger, ours.Id, Deep);
		Assert.True(order.MayExecute(state));
		order.Execute(state);
		Assert.False(ours.IsMoving);
		Assert.Equal(Deep, ours.DisengageTo);
		Assert.Equal(1, ours.Disengage);

		for (int hour = 0; hour < 3; hour++)
		{
			CNavalFire.Attack(state, combat, combat.Attacker);
			Assert.False(ours.IsMoving);
			Assert.Contains(combat, ours.Combats);
		}
		CNavalFire.Attack(state, combat, combat.Attacker);
		Assert.Equal(new[] { Deep }, ours.Path);
		Assert.Empty(ours.Combats);
		// The other side still has somebody: it is falling back until it gets there.
		Assert.True(ours.IsRetreating);
		Assert.InRange(ours.EngageWait, 8, 15);
		// Its going decided the battle against its side.
		Assert.True(combat.IsConcluded);
		Assert.True(combat.AttackerLost);
	}

	[Fact]
	public void TheRetreatButtonSendsAFleetWhereABeatenOneWouldGo()
	{
		CGameState state = State(out CCountry germany, out CCountry poland);
		CUnit ours = Fleet(state, germany, Bight, Transport);
		CUnit theirs = Fleet(state, poland, Bight, Transport);
		CCombat combat = Battle(state, ours, theirs);
		combat.Duration = 10;

		// The province is kept and the count started, as a move order there would.
		var retreat = new CBreakAwayCommand(Ger, ours.Id);
		Assert.True(retreat.MayExecute(state));
		retreat.Execute(state);
		Assert.Equal(Kiel, ours.DisengageTo);
		Assert.Equal(1, ours.Disengage);
		Assert.False(ours.IsMoving);

		// Once the count has run it sets off there.
		for (int hour = 0; hour < 4; hour++)
		{
			CNavalFire.Attack(state, combat, combat.Attacker);
		}
		Assert.Equal(new[] { Kiel }, ours.Path);
		Assert.Empty(ours.Combats);
	}

	[Fact]
	public void AFleetThatHasCountedLongEnoughIsGivenItsWayAtOnce()
	{
		CGameState state = State(out CCountry germany, out CCountry poland);
		CUnit ours = Fleet(state, germany, Bight, Transport);
		CUnit theirs = Fleet(state, poland, Bight, Transport);
		CCombat combat = Battle(state, ours, theirs);
		combat.Duration = 10;
		// The battle's own roll has had it counting, with nowhere named.
		ours.Disengage = CNavalDisengage.CountToLeave;

		new CBreakAwayCommand(Ger, ours.Id).Execute(state);
		Assert.Equal(new[] { Kiel }, ours.Path);
		Assert.Empty(ours.Combats);
	}

	[Fact]
	public void NoFleetLeavesABattleAtSeaInItsFirstFourRounds()
	{
		CGameState state = State(out CCountry germany, out CCountry poland);
		CUnit ours = Fleet(state, germany, Bight, Transport);
		CUnit theirs = Fleet(state, poland, Bight, Transport);
		CCombat combat = Battle(state, ours, theirs);
		ours.Disengage = 5;
		ours.DisengageTo = Deep;

		combat.Duration = 3;
		Assert.False(CNavalDisengage.MayLeave(ours));
		CNavalDisengage.CountHour(state, combat, combat.Attacker);
		Assert.Contains(combat, ours.Combats);

		combat.Duration = 4;
		Assert.True(CNavalDisengage.MayLeave(ours));
		CNavalDisengage.CountHour(state, combat, combat.Attacker);
		Assert.Empty(ours.Combats);
	}

	[Fact]
	public void TheRollToBreakOffSetsEveryFleetCountingAndEndsTheBattleAtFive()
	{
		CGameState state = State(out CCountry germany, out CCountry poland);
		CUnit ours = Fleet(state, germany, Bight, Transport);
		CUnit theirs = Fleet(state, poland, Bight, Transport);
		CCombat combat = Battle(state, ours, theirs);

		// Not before the third round, whatever the roll.
		combat.Duration = 2;
		Assert.False(CNavalDisengage.BreakOff(state, combat));
		Assert.Equal(0, ours.Disengage);

		// A battle old enough passes every roll: 990 rounds and 11 make a thousand and one.
		combat.Duration = 990;
		Assert.False(CNavalDisengage.BreakOff(state, combat));
		Assert.Equal(1, ours.Disengage);
		Assert.Equal(1, theirs.Disengage);
		ours.Disengage = 4;
		Assert.True(CNavalDisengage.BreakOff(state, combat));
		Assert.Equal(5, ours.Disengage);
		// The first fleet to have had enough ends it: the defender's is not counted on.
		Assert.Equal(1, theirs.Disengage);
	}

	[Fact]
	public void ABattleIsFoughtToAnEndAndTheFleetsLetOutOfItWait()
	{
		CGameState state = State(out CCountry germany, out CCountry poland);
		state.Played.Add(Ger);
		CUnit ours = Fleet(state, germany, Bight, Battleship, Destroyer, Destroyer);
		CUnit theirs = Fleet(state, poland, Bight, Destroyer, Destroyer);

		int hours = 0;
		bool fought = false;
		for (; hours < 24 * 20; hours++)
		{
			CTick.RunHour(state);
			fought |= state.Combats.Count > 0;
			if (fought && state.Combats.Count == 0)
			{
				break;
			}
		}
		Assert.True(fought);
		Assert.Empty(state.Combats);
		Assert.True(hours >= 4, "a battle is not decided before its fourth round");
		// Somebody was hit.
		Assert.True(ours.SubUnits.Concat(theirs.SubUnits).Any(ship => ship.Strength < CFixedPoint.FromInt(100))
			|| ours.IsRemoved || theirs.IsRemoved);
		// Whoever was let out waits; whoever fell back, or is gone, does not.
		foreach (CUnit fleet in new[] { ours, theirs })
		{
			Assert.Empty(fleet.Combats);
			Assert.True(fleet.IsRemoved || fleet.IsRetreating || fleet.IsMoving || fleet.EngageWait > 0 || fleet.Location != Bight,
				$"{fleet.Name} was let out of the battle with no wait");
		}
	}

	// --- leaders ---

	private static CLeader Admiral(int skill, int rank = 1, params (ETraitEffect Kind, string Value)[] effects)
	{
		var leader = new CLeader(100 + skill * 10 + rank) { Skill = skill, Rank = rank, Name = "admiral" };
		var trait = new CTrait("a_trait");
		foreach ((ETraitEffect kind, string value) in effects)
		{
			trait.Effects.Add(new CTraitEffect(kind, CFixedPoint.Parse(value), ""));
		}
		leader.Traits.Add(trait);
		return leader;
	}

	[Fact]
	public void AnAdmiralOfSkillFiveDrawsHisShipsUpAtHalfTheirReachOrOneFurther()
	{
		CGameState state = State(out CCountry germany, out CCountry poland);
		CUnit ours = Fleet(state, germany, Bight, Battleship, Battleship);
		ours.Leader = Admiral(5);
		Battle(state, ours, Fleet(state, poland, Bight, Destroyer));

		// Nothing is left of the spread but its floor of two: a roll of nought or one.
		foreach (CSubUnit battleship in ours.SubUnits)
		{
			Assert.Contains(battleship.Distance.Raw, new long[] { 16000, 17000 });
		}
	}

	[Fact]
	public void ASidesLeaderAddsATenthAPointToItsPositioningAndToWhatItCreepsUpTo()
	{
		CGameState state = State(out CCountry germany, out CCountry poland);
		CUnit ours = Fleet(state, germany, Bight, Battleship, Destroyer);
		ours.Leader = Admiral(3, 2);
		CUnit theirs = Fleet(state, poland, Bight, Destroyer);
		theirs.Leader = Admiral(6, 0);
		CCombat combat = Battle(state, ours, theirs);
		CNavalBattle.Begin(state, combat);

		Assert.Equal(combat.Attacker.PositioningRoll.Raw + 700, combat.Attacker.Positioning.Raw);
		Assert.Equal(700, CNavalBattle.Base(combat.Attacker));
		// A leader of no rank is never a side's leader.
		Assert.Equal(400, CNavalBattle.Base(combat.Defender));
	}

	[Fact]
	public void AnAdmiralWithTheRankForHisFleetAddsHisSkillAndHisTraitsComeIntoTheHour()
	{
		CGameState state = State(out CCountry germany, out CCountry poland);
		state.Defines.Set(CManpower.MilitarySection, "NAVAL_RANK_1", CFixedPoint.FromInt(2));
		state.Defines.Set(CManpower.MilitarySection, CCombatModifiers.LeaderImpact, CFixedPoint.Parse("0.05"));
		CUnit small = Fleet(state, germany, Bight, Destroyer, Destroyer);
		small.Leader = Admiral(2, 1, (ETraitEffect.ExperienceBonus, "1"));
		CUnit large = Fleet(state, germany, Bight, Destroyer, Destroyer, Destroyer);
		large.Leader = Admiral(4, 1);
		CCombat combat = Battle(state, small, Fleet(state, poland, Bight, Destroyer));
		CNavalBattle.Join(state, combat, combat.Attacker, large);
		small.SubUnits[0].Experience = CFixedPoint.FromInt(20);
		combat.Hour = 5;
		CNavalModifiers.Apply(state, combat, combat.Attacker);

		// Two ships are within his rank's command: 2 x 0.05 on both halves of every ship.
		Assert.All(small.SubUnits, ship => Assert.Contains(ship.CombatModifiers,
			m => m.Kind == ECombatModifier.Leader && m.Attack.Raw == 100 && m.Defence.Raw == 100));
		// Three are not, and the admiral of the larger fleet adds nothing.
		Assert.All(large.SubUnits, ship => Assert.DoesNotContain(ship.CombatModifiers, m => m.Kind == ECombatModifier.Leader));
		// Twenty experience is a fifth, and the trait doubles it.
		Assert.Contains(small.SubUnits[0].CombatModifiers, m => m.Kind == ECombatModifier.Experience && m.Attack.Raw == 400);
	}

	[Fact]
	public void ADisengageTimerTraitShortensTheCountAFleetLeavesAt()
	{
		CGameState state = State(out CCountry germany, out _);
		CUnit quick = Fleet(state, germany, Bight, Destroyer);
		quick.Leader = Admiral(1, 1, (ETraitEffect.DisengageTimer, "-0.2"));
		CUnit plain = Fleet(state, germany, Bight, Destroyer);
		quick.Disengage = 4;
		plain.Disengage = 4;

		// Five times 0.8 is four.
		Assert.True(CNavalDisengage.Wants(state, quick));
		Assert.False(CNavalDisengage.Wants(state, plain));
	}

	[Fact]
	public void AShipsTargetingIsTenAPointOfItsAdmiralsSkillAndItsCountrysTargetingChoice()
	{
		CGameState state = State(out CCountry germany, out CCountry poland);
		germany.Technology.Set(CNavalTargets.TargetingChoice, CFixedPoint.Parse("0.05"));
		CUnit ours = Fleet(state, germany, Bight, Destroyer);
		ours.Leader = Admiral(3, 0);
		CUnit theirs = Fleet(state, poland, Bight, Destroyer);

		// His rank does not matter here: 30 and 50, a chance of eight in a hundred.
		Assert.Equal(80, CNavalTargets.TargetingSkill(state, ours.SubUnits[0]));
		Assert.Equal(0, CNavalTargets.TargetingSkill(state, theirs.SubUnits[0]));
	}
}
