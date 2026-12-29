using System.Linq;
using OpenHOI3.Content.Cursors;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Transport;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// The cursor the map shows this frame, the original's choice made afresh every frame of a game, the first test that
/// answers winning; null where it sets none and the last one stays. See <c>docs/mechanics/cursors.md</c>, section 3, and
/// <c>reversing/findings/FINDINGS-cursors.md</c>, section 3.
/// </summary>
public static class CMapCursor
{
	/// <param name="state">The game.</param>
	/// <param name="player">
	/// The country played, or null in a game looked on at with nobody played: nothing can be ordered there, so a selected
	/// unit shows the selected cursor wherever the pointer is, and no order's.
	/// </param>
	/// <param name="scene">What the map shows this frame.</param>
	public static ECursor? Choose(CGameState state, CCountry? player, CMapCursorScene scene)
	{
		// 1. A drag under way.
		if (scene.Dragging)
		{
			return ECursor.DragSelect;
		}
		// 2. Nothing selected, or the button down and not yet a drag: a deployment's cursors, only here.
		if ((scene.Units.Count == 0 && !scene.ProvincesSelected) || scene.DragArmed)
		{
			if (scene.MayPlace is not { } mayPlace)
			{
				return ECursor.Normal;
			}
			if (scene.UnderPointer <= 0 || scene.UnderPointer >= state.Provinces.Count)
			{
				return null;
			}
			return mayPlace(state.Province(scene.UnderPointer)) ? ECursor.DeployValid : ECursor.DeployNotValid;
		}
		// 3. A province selected and no unit.
		if (scene.Units.Count == 0)
		{
			return ECursor.Normal;
		}
		// 4. Over the interface - and anywhere with nobody played, who can order nothing.
		if (scene.OverInterface || player is null)
		{
			return ECursor.Selected;
		}
		CUnit first = scene.Units[0];
		// 5. The first row's unit, or one above it, under the AI's command - whatever is under the pointer.
		for (CUnit? unit = first; unit is not null; unit = unit.Parent)
		{
			if (unit.Agent is not null)
			{
				return ECursor.Objective;
			}
		}
		// 6. What is under the pointer: one's own unit or a picture is the selected cursor; another's unit its province.
		CProvince? target;
		if (scene.HoveredUnit is { } hovered)
		{
			if (hovered.Owner == player.Tag)
			{
				return ECursor.Selected;
			}
			target = hovered.Location > 0 && hovered.Location < state.Provinces.Count ? state.Province(hovered.Location) : null;
		}
		else if (scene.HoveredPicture)
		{
			return ECursor.Selected;
		}
		else
		{
			target = scene.UnderPointer > 0 && scene.UnderPointer < state.Provinces.Count ? state.Province(scene.UnderPointer) : null;
		}
		if (target is null)
		{
			return ECursor.Selected;
		}
		CProvince from = state.Province(first.Location);
		// 7. A fleet.
		if (first.Kind == EUnitKind.Navy)
		{
			if (target.IsSea)
			{
				return CMovementRules.SeaConnected(state, player, target, from) ? ECursor.FriendlyMove : ECursor.NoMove;
			}
			if (!HasUsablePort(state, target) || !CMovementRules.SeaConnected(state, player, target, from))
			{
				return ECursor.NoMove;
			}
			return target.Controller == player.Tag || CMovementRules.MayMoveTo(state, player, first, target)
				? ECursor.FriendlyMove : ECursor.NoMove;
		}
		// 8. An army aboard ships: only a port it may enter.
		bool land = CMovementRules.IsLandUnit(first);
		if (land && from.IsSea)
		{
			return HasUsablePort(state, target) && CMovementRules.MayEnter(state, player, target) ? ECursor.Embark : ECursor.NoMove;
		}
		// 9. Everything else, by whom the ground is held by and belongs to.
		if (target.Controller == player.Tag)
		{
			return ECursor.FriendlyMove;
		}
		if (CMovementRules.IsEnemy(state, player.Tag, target.Controller))
		{
			return ECursor.AttackMove;
		}
		CCountry? controller = target.Controller is { } held ? state.Country(held) : null;
		if (controller is not null && CGameState.Status(player, controller).HasMilitaryAccess)
		{
			return ECursor.FriendlyMove;
		}
		if (land && target.IsSea)
		{
			bool carried = state.UnitsIn(target.Id).Any(fleet => fleet.Owner == player.Tag && !fleet.IsRemoved && CTransport.CanCarry(fleet, first));
			return carried ? ECursor.Embark : ECursor.NoMove;
		}
		if (target.Owner is { } ownerTag && state.Country(ownerTag) is { } owner)
		{
			bool friendly = CCountryLists.HasAlliance(state, player.Tag, ownerTag)
				|| CGameState.Status(player, owner).HasMilitaryAccess
				|| CTruces.Has(state, player, owner)
				|| owner.Overlord == player.Tag || player.Overlord == ownerTag;
			return friendly ? ECursor.FriendlyMove : ECursor.NoMove;
		}
		return target.Owner is null ? ECursor.FriendlyMove : ECursor.NoMove;
	}

	/// <summary>A province with an owner, a port and a naval base built above nought: where a fleet may put in.</summary>
	private static bool HasUsablePort(CGameState state, CProvince province)
	{
		return province.Owner is not null && province.PortSea != 0
			&& CMovementRules.BuildingLevel(state, province, CMovementRules.NavalBase).Raw > 0;
	}
}
