using System;
using System.Collections.Generic;
using OpenHOI3.Interface.Map;
using OpenHOI3.Interface.Text;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// What the original shows of a land battle: its name, the share of the two sides'
/// strength that is the attacker's - which is the bar, the number on the map's marker
/// and the marker's colour - the width, whose tactic counters whose, the modifiers in
/// play, and each side's labels. See <c>docs/mechanics/combatview.md</c>.
/// </summary>
public static class CCombatViewText
{
	public const string BattleOfKey = "BATTLE_OF";
	public const string BombingOfKey = "BOMBING_OF";
	public const string CommittedKey = "COMMITED_LABEL";
	public const string ReservesKey = "RESERVES_LABEL";
	public const string NoCommanderKey = "NO_COMMANDER";

	/// <summary>What a modifier's icon is called: this and the modifier's key.</summary>
	public const string ModifierSprite = "CMOD_";

	/// <summary>What a terrain's picture is called: this and the terrain's name.</summary>
	public const string TerrainSprite = "GFX_terrainimg_";

	/// <summary>The sprite whose shape a province's own picture is drawn in.</summary>
	public const string ProvincePictureShape = "GFX_terrainimg_plains";

	/// <summary>The sprite whose shape a tactic's picture is drawn in.</summary>
	public const string TacticPictureShape = "GFX_empty_tactics";

	/// <summary>The frames of the arrow between the two tactics.</summary>
	public const int NobodyCountered = 1;
	public const int DefenderCountered = 2;
	public const int AttackerCountered = 3;

	/// <summary>The frames of the marker on the map: how the battle goes for whoever looks.</summary>
	public const int MarkerGood = 0;
	public const int MarkerEven = 1;
	public const int MarkerBad = 2;

	/// <summary>The shares, in thousandths, above which the marker changes colour.</summary>
	public const long HighShare = 660;
	public const long LowShare = 330;

	private const long Scale = CFixedPoint.Scale;

	/// <summary>
	/// The modifiers in the order their icons stand in, each with the key the original
	/// knows it by. The ones nothing here works out yet are left out.
	/// </summary>
	private static readonly (ECombatModifier Kind, string Key)[] ModifierKeys = CCombatModifierKeys.All;

	// ---- the battle

	/// <summary>
	/// A battle's name: "Battle of", a space, and the name of its province - "Bombing
	/// of" for a bombing.
	/// </summary>
	public static string Name(Func<string, string> localise, CGameState state, CCombat combat)
	{
		return localise(CBombing.IsBombing(combat.Kind) ? BombingOfKey : BattleOfKey) + " "
			+ state.Province(combat.Province).Name;
	}

	/// <summary>
	/// Whether a battle has a marker on the map: one on land, from its fourth hour. A
	/// battle at sea, one in the air and a bombing have none.
	/// </summary>
	public static bool HasMarker(CCombat combat)
	{
		return combat.Kind == ECombatKind.Land && !combat.IsConvoyBattle && combat.Duration >= CCombats.LeastHours;
	}

	/// <summary>
	/// What a side is worth to the eye, sub unit by sub unit of every unit on it, front
	/// or reserve. A brigade counts by its organisation by its strength, by both of what
	/// the hour's circumstances make of its unit, and by a tenth of its two attacks and
	/// its toughness - its defensiveness for a defender - where that is more than one. A
	/// ship and a wing count by their organisation by their strength and by their own
	/// circumstances, and by nothing of their type.
	/// </summary>
	public static long Worth(CCombatSide side)
	{
		return CCombatShares.Worth(side);
	}

	/// <summary>The attacker's share of the two sides' worth, in thousandths. Neither side counts for less than one.</summary>
	public static long Share(CCombat combat) => CCombatShares.AttackerShare(combat);

	/// <summary>How full the bar is, in whole hundredths: the attacker's share.</summary>
	public static int Progress(long share)
	{
		return (int)(share * 100 / Scale);
	}

	/// <summary>The number on the map's marker: the attacker's share as a percentage with nothing after the point.</summary>
	public static string MarkerText(long share)
	{
		return CNumberText.Format(new CFixedPoint(share * 100), 0);
	}

	/// <summary>
	/// The marker's frame: good, even or bad for the one looking. A big share for the
	/// attacker is good for him and bad for a defender.
	/// </summary>
	public static int MarkerFrame(long share, bool viewerDefends)
	{
		if (share > HighShare)
		{
			return viewerDefends ? MarkerBad : MarkerGood;
		}
		if (share > LowShare)
		{
			return MarkerEven;
		}
		return viewerDefends ? MarkerGood : MarkerBad;
	}

	/// <summary>Whether a country fights on the defender's side of a battle.</summary>
	public static bool Defends(CCombat combat, CCountryTag country)
	{
		return combat.Defender.Countries.Contains(country);
	}

	/// <summary>Whether a country has a part in a battle at all. The marker is only there for one that has.</summary>
	public static bool TakesPart(CCombat combat, CCountryTag country)
	{
		return combat.Attacker.Countries.Contains(country) || combat.Defender.Countries.Contains(country);
	}

	/// <summary>
	/// Whether a battle's marker is shown to a player, or to nobody playing: the original's, of a battle the player has
	/// a part in, or with <paramref name="everyBattle"/> - the debug menu's switch, ours - of anybody's.
	/// </summary>
	public static bool ShowsMarker(CCombat combat, CCountryTag? player, bool everyBattle)
	{
		return HasMarker(combat) && (everyBattle || player is { } own && TakesPart(combat, own));
	}

	/// <summary>The battle's width as a whole number.</summary>
	public static string Width(CGameState state, CCombat combat)
	{
		return (CFrontLine.Width(state, combat).Raw / Scale).ToString(System.Globalization.CultureInfo.InvariantCulture);
	}

	/// <summary>The frame of the arrow between the two tactics. Where each counters the other the attacker's is the one shown.</summary>
	public static int IndicatorFrame(CCombat combat)
	{
		if (CCombatTactics.Counters(combat.Attacker.Tactic, combat.Defender.Tactic))
		{
			return DefenderCountered;
		}
		return CCombatTactics.Counters(combat.Defender.Tactic, combat.Attacker.Tactic) ? AttackerCountered : NobodyCountered;
	}

	/// <summary>
	/// The sprites of the modifiers in play on either side this hour, each once, in the
	/// order their icons stand in.
	/// </summary>
	public static List<string> Modifiers(CCombat combat)
	{
		var inPlay = new HashSet<ECombatModifier>();
		foreach (CCombatSide side in new[] { combat.Attacker, combat.Defender })
		{
			foreach (CUnit unit in side.Units)
			{
				foreach (CCombatModifier modifier in unit.CombatModifiers)
				{
					inPlay.Add(modifier.Kind);
				}
				// At sea, in the air and under bombs the hour's circumstances are noted on
				// each ship, wing and regiment.
				if (combat.Kind != ECombatKind.Land)
				{
					foreach (CSubUnit ship in unit.SubUnits)
					{
						foreach (CCombatModifier modifier in ship.CombatModifiers)
						{
							inPlay.Add(modifier.Kind);
						}
					}
				}
			}
		}
		var sprites = new List<string>();
		foreach ((ECombatModifier kind, string key) in ModifierKeys)
		{
			if (inPlay.Contains(kind))
			{
				sprites.Add(ModifierSprite + key);
			}
		}
		return sprites;
	}

	/// <summary>
	/// Ours, for a window a mod declares: whom a modifier in play helps and whom it hinders, as the keys of the mod's words for
	/// it - <c>OPENHOI_BT_HELPS_ATTACKER</c> and its like -, the attacker's first. A side none of whose units has it, or for
	/// whom it comes to nothing, is left out.
	/// </summary>
	public static List<string> ModifierSides(CCombat combat, string key)
	{
		var words = new List<string>();
		foreach (CCombatSide side in new[] { combat.Attacker, combat.Defender })
		{
			long sum = 0;
			foreach (CUnit unit in side.Units)
			{
				sum += Of(unit.CombatModifiers, key);
				if (combat.Kind != ECombatKind.Land)
				{
					foreach (CSubUnit ship in unit.SubUnits)
					{
						sum += Of(ship.CombatModifiers, key);
					}
				}
			}
			if (sum != 0)
			{
				words.Add("OPENHOI_BT_" + (sum > 0 ? "HELPS_" : "HINDERS_") + (side.IsAttacker ? "ATTACKER" : "DEFENDER"));
			}
		}
		return words;

		static long Of(IEnumerable<CCombatModifier> modifiers, string key)
		{
			long sum = 0;
			foreach (CCombatModifier modifier in modifiers)
			{
				foreach ((ECombatModifier kind, string named) in ModifierKeys)
				{
					if (kind == modifier.Kind && named == key)
					{
						sum += modifier.Attack.Raw + modifier.Defence.Raw;
					}
				}
			}
			return sum;
		}
	}

	/// <summary>Ours: the word a count is told by in a mod's text, <c>none</c>, <c>one</c> or <c>many</c>.</summary>
	public static string Many(int count) => count == 0 ? "none" : count == 1 ? "one" : "many";

	/// <summary>The width a side's front takes, in whole units.</summary>
	public static long FrontWidth(CGameState state, CCombatSide side)
	{
		long width = 0;
		foreach (CUnit unit in side.Front)
		{
			width += CFrontLine.UnitWidth(state, unit).Raw;
		}
		return width / Scale;
	}

	/// <summary>The file of a province's own picture, which few provinces have.</summary>
	public static string ProvincePicture(CCombat combat)
	{
		return "gfx/interface/prov_pictures/provimg_" + combat.Province.ToString(System.Globalization.CultureInfo.InvariantCulture) + ".dds";
	}

	/// <summary>The sprite of the battle's terrain, or an empty string where the province has none.</summary>
	public static string TerrainPicture(CGameState state, CCombat combat)
	{
		CProvince province = state.Province(combat.Province);
		return province.Terrain is { } terrain ? TerrainSprite + terrain.Name : "";
	}

	// ---- a side

	/// <summary>The line over a side's front: how many units stand on it and how much of the width they take.</summary>
	public static string CommittedLabel(Func<string, string> localise, CGameState state, CCombatSide side)
	{
		return CTextTemplate.Fill(localise(CommittedKey),
			("COUNT", side.Front.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)),
			("WIDTH", FrontWidth(state, side).ToString(System.Globalization.CultureInfo.InvariantCulture)));
	}

	/// <summary>The line over a side's reserves.</summary>
	public static string ReservesLabel(Func<string, string> localise, CCombatSide side)
	{
		return CTextTemplate.Fill(localise(ReservesKey),
			("COUNT", side.Reserves.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)));
	}

	/// <summary>
	/// The name under a side's portrait: its leader's - the highest ranked of its units'
	/// (<see cref="CCombatLeaders.HighestRanked"/>) - or with none the original's words for
	/// a side with no commander. With neither a leader nor a country still fighting it is
	/// null, and the window leaves the name as it was.
	/// </summary>
	public static string? LeaderName(Func<string, string> localise, CCombatSide side)
	{
		if (CCombatLeaders.HighestRanked(side) is { } leader)
		{
			return leader.Name;
		}
		return side.Standing.Count > 0 ? localise(NoCommanderKey) : null;
	}

	/// <summary>The game path of the side's leader's portrait, or null with none, when the picture stays as it was.</summary>
	public static string? LeaderPortrait(CCombatSide side)
	{
		return CCombatLeaders.HighestRanked(side) is { } leader ? CUnitPanelText.Portrait(leader) : null;
	}

	/// <summary>
	/// Whether a side's arrow of initiative is up: where its leader has more skill than
	/// the other side's, a side with none counting nothing.
	/// </summary>
	public static bool HasInitiative(CCombatSide side)
	{
		CCombatSide other = side.IsAttacker ? side.Combat.Defender : side.Combat.Attacker;
		return CCombatLeaders.Skill(side) > CCombatLeaders.Skill(other);
	}

	/// <summary>
	/// Whose flag a side flies: its leader's unit's owner's; with no leader the first
	/// country still fighting on it; with none the country that holds the province
	/// fought over.
	/// </summary>
	public static CCountryTag? Flag(CGameState state, CCombatSide side)
	{
		if (CCombatLeaders.HighestRanked(side)?.Unit is { } unit)
		{
			return unit.Owner;
		}
		return side.Standing.Count > 0 ? side.Standing[0] : state.Province(side.Combat.Province).Controller;
	}

	/// <summary>A side's tactic by its name in the player's language, or an empty string for none.</summary>
	public static string TacticName(Func<string, string> localise, CCombatSide side)
	{
		return side.Tactic is { } tactic ? localise(tactic.Name) : "";
	}

	/// <summary>The file of a side's tactic's picture, or an empty string for none.</summary>
	public static string TacticPicture(CCombatSide side)
	{
		return side.Tactic is { Picture.Length: > 0 } tactic ? "gfx/pictures/tactics/" + tactic.Picture + ".dds" : "";
	}

	// ---- a unit in a list

	/// <summary>
	/// The sprite of a unit's picture in a list of the window: <c>GFX_counter_</c> and <see cref="CounterKey"/>. The rest
	/// of the entry is the unit's whatever the player knows of it.
	/// </summary>
	public static string UnitSprite(CGameState state, CUnit unit, CCountryTag? player)
	{
		return CCounterText.ListSprite + CounterKey(state, unit, player);
	}

	/// <summary>
	/// The key a land unit's counter is drawn by in a battle - in a list of the window, and in a battle's list of names:
	/// its first brigade's type's where the player knows it at intel level 3 or more, else, and for a unit with no brigade,
	/// <c>unknown</c>, the box with a "?" (<c>combatview.md</c>, section 5). A friend's units are always known.
	/// </summary>
	public static string CounterKey(CGameState state, CUnit unit, CCountryTag? player)
	{
		string key = CUnitIntel.Level(state, unit, player) >= CUnitIntel.TypeShown ? CCounterText.TypeKey(unit) : "";
		return key.Length > 0 ? key : CUnitIntel.UnknownType;
	}

	/// <summary>The frame of a unit's width strip, by its brigades' widths added up.</summary>
	public static int UnitWidthFrame(CUnit unit)
	{
		return CUnitPanelText.WidthFrame(CUnitPanelText.Width(unit));
	}

	/// <summary>A unit's strength bar, in whole hundredths.</summary>
	public static int StrengthBar(CUnit unit)
	{
		return CUnitPanelText.StrengthBar(unit);
	}

	/// <summary>A unit's organisation bar, in whole hundredths.</summary>
	public static int OrganisationBar(CGameState state, CUnit unit)
	{
		return state.Country(unit.Owner) is { } owner ? CUnitPanelText.OrganisationBar(owner, unit) : 0;
	}

	/// <summary>Where a unit is: the name of its province.</summary>
	public static string Location(CGameState state, CUnit unit)
	{
		return CUnitPanelText.Location(state, unit);
	}

	// ---- a battle at sea

	public const string ShipsKey = "SHIPS_LABEL";

	/// <summary>What a ship's picture in a list is called: this, <c>l_</c> or <c>r_</c> for its side, and its type.</summary>
	public const string ShipSprite = "GFX_navalcombat_";

	/// <summary>The distance at which a ship's picture stands at the far end of its row, and further out no further.</summary>
	private const float FarthestShown = 40f;

	/// <summary>How far past the near end of its row a ship's picture is put, towards the middle of the window.</summary>
	private const int TowardsTheMiddle = 19;

	/// <summary>The line over a side's ships: how many there are, in yellow, and the word for them.</summary>
	public static string ShipsLabel(Func<string, string> localise, CCombatSide side)
	{
		return "§Y" + Ships(side).ToString(System.Globalization.CultureInfo.InvariantCulture) + "§W "
			+ localise(ShipsKey);
	}

	/// <summary>How many ships a side has.</summary>
	public static int Ships(CCombatSide side)
	{
		int ships = 0;
		foreach (CUnit fleet in side.Units)
		{
			ships += fleet.SubUnits.Count;
		}
		return ships;
	}

	/// <summary>A side's positioning as a percentage with one figure after the point.</summary>
	public static string Positioning(CCombatSide side)
	{
		return CNumberText.Format(new CFixedPoint(side.Positioning.Raw * 100), 1) + "%";
	}

	/// <summary>The name of the sprite of a ship's picture in a side's list.</summary>
	public static string ShipPicture(CSubUnit ship, bool isAttacker)
	{
		return ShipSprite + (isAttacker ? "l_" : "r_") + ship.Type.Key;
	}

	/// <summary>A ship's strength bar, in whole hundredths of its full strength.</summary>
	public static int ShipStrengthBar(CGameState state, CSubUnit ship)
	{
		long full = state.Country(ship.Unit?.Owner) is { } owner
			? CUnits.MaxStrength(state, owner, ship, false, false).Raw
			: ship.Stats[CSubUnitType.MaxStrength].Raw;
		long share = full == 0 ? -1 : ship.Strength.Raw * Scale / full;
		return (int)(share * 100000 / Scale / Scale);
	}

	/// <summary>A ship's organisation bar, in whole hundredths of the most its type has.</summary>
	public static int ShipOrganisationBar(CSubUnit ship)
	{
		long most = ship.Stats[CSubUnitType.DefaultOrganisation].Raw;
		long share = most == 0 ? -1 : ship.Organisation.Raw * Scale / most;
		return (int)(share * 100000 / Scale / Scale);
	}

	/// <summary>
	/// Which of its picture's two frames a ship shows, counted from one: an attacker's
	/// the first while it has no target and the second while it has one, a defender's
	/// the other way about - the two sides' pictures being drawn in the other order.
	/// </summary>
	public static int ShipFrame(CCombat combat, CSubUnit ship, bool isAttacker)
	{
		return HasTarget(combat, ship) == isAttacker ? 2 : 1;
	}

	/// <summary>Whether a ship has a target still in the battle: an enemy, or a friend it mistook for one.</summary>
	public static bool HasTarget(CCombat combat, CSubUnit ship)
	{
		if (ship.TargetId == 0)
		{
			return false;
		}
		foreach (CCombatSide side in new[] { combat.Attacker, combat.Defender })
		{
			foreach (CUnit fleet in side.Units)
			{
				foreach (CSubUnit other in fleet.SubUnits)
				{
					if (other.Id == ship.TargetId)
					{
						return true;
					}
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Where a ship's picture stands in its row, from the row's left edge. The row is a
	/// scale of the ship's distance: nothing at the end nearer the middle of the window,
	/// forty and more at the far end - so the attacker's ships, on the left, stand further
	/// left the further out they are, and the defender's further right. Both are put
	/// nineteen further towards the middle than that.
	/// </summary>
	public static int ShipPlace(CSubUnit ship, bool isAttacker, int rowWidth, int pictureWidth)
	{
		float travel = rowWidth - pictureWidth;
		float share = ShipShare(ship);
		int offset = (int)(share * travel);
		return isAttacker
			? rowWidth - offset - pictureWidth + TowardsTheMiddle
			: offset - TowardsTheMiddle;
	}
	/// <summary>How far out a ship is of the farthest that is shown, nought to one: the share of its row its picture is put along.</summary>
	public static float ShipShare(CSubUnit ship) => Math.Min(ship.Distance.Raw / (float)Scale / FarthestShown, 1f);

}
