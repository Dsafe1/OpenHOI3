namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// Why the reader knows a country's records to the day it does under the Wiki's fog of war (<see cref="CWikiAccess.KnownSource"/>;
/// <c>wiki.md</c>, section 10): the term of <see cref="CWikiAccess.KnownDay"/> that won, or what opened its records. A
/// foreign page shown as an earlier revision names its source under its title; the intelligence briefing lists what
/// espionage, time, a war's end, an annexation and a surrender released, and nothing that diplomacy did.
/// </summary>
public enum EWikiIntelSource
{
	/// <summary>The reader's own country, or every page live: no source to name.</summary>
	Own,

	/// <summary>An alliance, the same faction, a puppet or an overlord - now, live, or on a past day, its day held since.</summary>
	Diplomacy,

	/// <summary>A war's pages: the war ended, its records open.</summary>
	WarEnded,

	/// <summary>A country annexed and given no land since: its records open.</summary>
	Annexation,

	/// <summary>A country that surrendered to the reader or an ally: its records open.</summary>
	Surrender,

	/// <summary>The reader's spies there, now or on a past day.</summary>
	Espionage,

	/// <summary>A year back - what every reader knows - or the record's first day, the game's own history.</summary>
	Time,
}
