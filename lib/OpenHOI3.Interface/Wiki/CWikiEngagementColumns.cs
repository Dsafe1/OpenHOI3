using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Interface.Wiki;

/// <summary>The columns of <c>battle_started</c> and <c>battle_ended</c> an engagement is read from (<see cref="CWikiRecord"/>), found once.</summary>
internal sealed class CWikiEngagementColumns
{
	public CWikiEngagementColumns(CPlaythroughTable started, CPlaythroughTable ended)
	{
		Battle = CWikiRecord.C(started, "battle");
		Kind = CWikiRecord.C(started, "kind");
		Province = CWikiRecord.C(started, "province");
		AttackerStrength = CWikiRecord.C(started, "attacker_strength");
		DefenderStrength = CWikiRecord.C(started, "defender_strength");
		Weather = CWikiRecord.C(started, "weather");
		Temperature = CWikiRecord.C(started, "temperature");
		Frozen = CWikiRecord.C(started, "frozen");
		Mud = CWikiRecord.C(started, "mud");
		Night = CWikiRecord.C(started, "night");
		Season = CWikiRecord.C(started, "season");
		AttackerTheatre = CWikiRecord.C(started, "attacker_theatre");
		DefenderTheatre = CWikiRecord.C(started, "defender_theatre");
		EndedBattle = CWikiRecord.C(ended, "battle");
		Winner = CWikiRecord.C(ended, "winner");
		War = CWikiRecord.C(ended, "war");
		AttackerLeader = CWikiRecord.C(ended, "attacker_leader");
		DefenderLeader = CWikiRecord.C(ended, "defender_leader");
		EndWeather = CWikiRecord.C(ended, "weather");
	}

	public readonly int Battle, Kind, Province, AttackerStrength, DefenderStrength, Weather, Temperature, Frozen, Mud, Night, Season,
		AttackerTheatre, DefenderTheatre, EndedBattle, Winner, War, AttackerLeader, DefenderLeader, EndWeather;
}
