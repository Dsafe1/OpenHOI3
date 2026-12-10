using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// What the record's battles were worked out from, kept with them so that a record read later takes them over and works
/// out only what its new rows change (<c>docs/mechanics/wiki.md</c>, section 5, <i>The indexes grown with the record</i>):
/// how many rows of each table were read, the hour, the first engagement still being fought then - every engagement
/// begun before it had ended, so what was worked out for it holds for good - and the places' battles as they stood at
/// that engagement, from which the engagements after it are placed again.
/// </summary>
internal sealed class CWikiBattleGrowth
{
	/// <summary>The rows of <c>battle_started</c>, <c>battle_ended</c>, <c>battle_country</c> and <c>province_controller</c> read.</summary>
	public int Started, Ended, Countries, Control;

	/// <summary>The rows of <c>battle_unit</c> there were: a row added after of an engagement that had ended changes what its battle cost.</summary>
	public int Units;

	/// <summary>The rows of <c>unit_created</c> there were: a unit told made after with rows of battle before has another kind.</summary>
	public int Created;

	/// <summary>The rows of <c>war_side</c> and <c>convoy_raid</c> there were: a war told of since has its campaigns made again.</summary>
	public int Sides, Raids;

	/// <summary>The hour they were read at: an engagement still being fought ended then, as far as they told.</summary>
	public long Hour;

	/// <summary>The row of <c>battle_started</c> of the first engagement still being fought then; <see cref="Started"/> where none was.</summary>
	public int OpenFrom;

	/// <summary>Whether <see cref="OpenFrom"/> is reached: the engagements read since are placed again by a record read later.</summary>
	public bool Opened;

	/// <summary>Whether an engagement's number was told twice: what is placed again could not be told from the first, so they grow no more.</summary>
	public bool Twice;

	/// <summary>The latest start of an engagement before <see cref="OpenFrom"/>: a change of hands at or before it could have parted them.</summary>
	public long SettledUntil = long.MinValue;

	/// <summary>Each place's last battle and the end of its engagements as they stood at <see cref="OpenFrom"/>.</summary>
	public Dictionary<long, (int Battle, long End)> PlacesAtOpen = new();

	/// <summary>How many battles each place had begun as they stood at <see cref="OpenFrom"/>.</summary>
	public Dictionary<long, int> PlaceBattlesAtOpen = new();

	/// <summary>Each place's battles, in the order they began: what their titles are worked out from.</summary>
	public Dictionary<long, List<int>> BattlesOfPlace = new();

	/// <summary>The engagements whose countries were the game's, still being fought with no rows of their own.</summary>
	public List<int> CountriesFromGame = new();

	/// <summary>A figure of which provinces were cities - a city's lull is a month - so that a change to it reads all again.</summary>
	public long Cities;
}
