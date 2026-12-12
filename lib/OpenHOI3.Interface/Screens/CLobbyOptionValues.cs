using System.Collections.Generic;
using OpenHOI3.Sim.Settings;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// The lobby's choices as numbers, as they travel to the other machines and as a recording keeps them: the original's
/// seven - the difficulty, the game mode and the five areas - then an enhanced game's rules, each a 1 or a 0: whether
/// the record is kept, the host's rule on other files, whether the game is recorded, and the Wiki's fog of war. The
/// lobby's Wiki behaviour (<see cref="CWikiBehavior"/>) travels as the first and the last of those, which are what it
/// sets. <c>docs/mechanics/frontend.md</c>, section 4; <c>docs/multiplayer.md</c>, section 14.
/// </summary>
public static class CLobbyOptionValues
{
	/// <summary>The choices as numbers, in their order.</summary>
	public static List<int> Values(CGamePlaySettings play, CPlayerAutomation automation)
	{
		var values = new List<int> { play.Difficulty, play.GameMode };
		foreach ((string _, string _, EAutomation area) in CLobbyOptionsText.Areas)
		{
			values.Add(CLobbyOptionsText.Value(automation, area));
		}
		// An enhanced game's rule, after the original's seven: whether statistics are kept.
		values.Add(play.CollectStatistics ? 1 : 0);
		// And the host's rule on other files, which the others are shown.
		values.Add(play.AllowOtherFiles ? 1 : 0);
		// And whether the game is recorded.
		values.Add(play.RecordReplay ? 1 : 0);
		// And whether the Wiki's fog of war is on.
		values.Add(play.WikiIntel == EWikiIntelRule.FogOfWar ? 1 : 0);
		return values;
	}

	/// <summary>
	/// Such numbers written into the choices; ones out of range, or too few, change nothing - a rule a shorter list, an
	/// older engine's, leaves out stays as it was.
	/// </summary>
	public static void Apply(IReadOnlyList<int> values, CGamePlaySettings play, CPlayerAutomation automation)
	{
		int areas = CLobbyOptionsText.Areas.Count;
		if (values.Count < 2 + areas || values[0] < 0 || values[0] >= CGamePlaySettings.DifficultyCount)
		{
			return;
		}
		play.Difficulty = values[0];
		play.GameMode = values[1];
		for (int i = 0; i < areas; i++)
		{
			EAutomation area = CLobbyOptionsText.Areas[i].Area;
			if (values[2 + i] >= 0 && values[2 + i] < CLobbyOptionsText.Values(area).Length)
			{
				CLobbyOptionsText.Set(automation, area, values[2 + i]);
			}
		}
		if (values.Count > 2 + areas)
		{
			play.CollectStatistics = values[2 + areas] != 0;
		}
		if (values.Count > 3 + areas)
		{
			play.AllowOtherFiles = values[3 + areas] != 0;
		}
		if (values.Count > 4 + areas)
		{
			play.RecordReplay = values[4 + areas] != 0;
		}
		if (values.Count > 5 + areas)
		{
			play.WikiIntel = values[5 + areas] != 0 ? EWikiIntelRule.FogOfWar : EWikiIntelRule.Open;
		}
	}
}
