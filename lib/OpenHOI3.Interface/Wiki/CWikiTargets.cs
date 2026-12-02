using System.Globalization;
using OpenHOI3.Interface.Messages;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The page an Alt and a click on something in the game opens (<c>docs/mechanics/wiki.md</c>, section 1): made from what
/// the element clicked already holds - a unit's id, a province's, a leader's, a country's tag - and for a battle the
/// number the record gave it. Asked only while the game runs no hours, as a click is held until then; the page itself is
/// made by the Wiki window. Null where there is nothing to open.
/// </summary>
public static class CWikiTargets
{
	public static CWikiAddress? Unit(int unit) =>
		unit > 0 ? new CWikiAddress(EWikiKind.Unit, unit.ToString(CultureInfo.InvariantCulture)) : null;

	/// <summary>A ship's page, by its id as a brigade of its fleet; a brigade of the land or the air has none.</summary>
	public static CWikiAddress? Ship(CSubUnit brigade) =>
		brigade.Type.Branch == EUnitBranch.Naval && brigade.Id > 0
			? new CWikiAddress(EWikiKind.Ship, brigade.Id.ToString(CultureInfo.InvariantCulture)) : null;

	public static CWikiAddress? Province(int province) =>
		province > 0 ? new CWikiAddress(EWikiKind.Province, province.ToString(CultureInfo.InvariantCulture)) : null;

	public static CWikiAddress? Leader(int leader) =>
		leader > 0 ? new CWikiAddress(EWikiKind.Leader, leader.ToString(CultureInfo.InvariantCulture)) : null;

	public static CWikiAddress? Country(CCountryTag? country) =>
		country is { Value.Length: > 0 } tag ? new CWikiAddress(EWikiKind.Country, tag.Value) : null;

	/// <summary>A battle's page by the record's number for it; 0 is none.</summary>
	public static CWikiAddress? Battle(int battle) =>
		battle > 0 ? new CWikiAddress(EWikiKind.Battle, battle.ToString(CultureInfo.InvariantCulture)) : null;

	/// <summary>
	/// A battle being fought: its page where the record has numbered it, and otherwise - in the hour it began, or in a
	/// game whose record is off - the page of the province it is fought in.
	/// </summary>
	public static CWikiAddress? Battle(CGameState state, CCombat combat) =>
		Battle(state.Playthrough.EngagementOf(combat)) ?? Province(combat.Province);

	/// <summary>
	/// A message's page: the battle it tells - by the number it was made with, or else, while that battle is still
	/// fought, the number the record has given it since - else the unit it is about, else its province, else its first
	/// country.
	/// </summary>
	public static CWikiAddress? Message(CGameState state, CMessage message)
	{
		if (Battle(message.Battle) is { } numbered)
		{
			return numbered;
		}
		if (message.Combat is { } combat && Battle(state.Playthrough.EngagementOf(combat)) is { } since)
		{
			return since;
		}
		return Unit(message.Unit) ?? Province(message.Province) ?? Country(message.FirstCountry);
	}
}
