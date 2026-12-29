using System.Globalization;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Settings;

namespace OpenHOI3.Content.Saves;

/// <summary>
/// What each other player of a game between machines has handed to the AI, both ways (<c>docs/multiplayer.md</c>, section
/// 16; <c>docs/mechanics/savegame.md</c>, section 17): the original's save keeps one player's record, at its top, and
/// that is the host's. One line of ours in the country's block, a text of ten numbers: the seven flags as <c>ai</c> has
/// them, the sliders' level, the Technology setting and Automate Trade. Written in any game, the game sent to every
/// machine being a save, and only for a player who has handed something over - so a game of one never holds it.
/// </summary>
public static class CSaveAutomation
{
	public const string Key = "openhoi_automation";

	private const int Count = CPlayerAutomation.FlagCount + 3;

	public static void Write(CSaveTextWriter writer, CGameState state, CCountryTag country)
	{
		bool trade = state.AutomateTrade.Contains(country);
		if (!state.OtherAutomation.TryGetValue(country, out CPlayerAutomation? automation) || (automation.IsFresh && !trade))
		{
			return;
		}
		int[] flags = automation.Flags.ToArray();
		flags[(int)EAutomation.Armies] = automation.ArmiesLevel;
		writer.Quoted(Key, string.Join(" ", flags.Append(automation.Sliders).Append(automation.Technology).Append(trade ? 1 : 0)
			.Select(value => value.ToString(CultureInfo.InvariantCulture))));
	}

	/// <summary>The line of a country's block read back; one that is not ten numbers in their ranges hands nothing over.</summary>
	public static void Read(CGameState state, CCountryTag country, ClausewitzNode block)
	{
		if (block.Get(Key)?.Value is not { } text)
		{
			return;
		}
		int[] values = text.Trim('"').Split(' ').Select(part => int.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture,
			out int value) ? value : -1).ToArray();
		if (values.Length != Count || values.Where((_, i) => i != (int)EAutomation.Armies && i < CPlayerAutomation.FlagCount).Any(flag => flag is not (0 or 1))
			|| values[^3] is < 0 or >= CPlayerAutomation.SliderLevels || values[^2] is < 0 or >= CPlayerAutomation.TechnologySettings)
		{
			CDiagnostics.Warn($"save: {country}'s '{Key}' is not a player's automation; left out");
			return;
		}
		var automation = new CPlayerAutomation { Sliders = values[^3], Technology = values[^2] };
		for (int i = 0; i < CPlayerAutomation.FlagCount; i++)
		{
			automation.Flags[i] = i == (int)EAutomation.Armies ? 0 : values[i];
		}
		automation.ArmiesLevel = values[(int)EAutomation.Armies];
		state.OtherAutomation[country] = automation;
		if (values[^1] == 1)
		{
			state.AutomateTrade.Add(country);
		}
	}
}
