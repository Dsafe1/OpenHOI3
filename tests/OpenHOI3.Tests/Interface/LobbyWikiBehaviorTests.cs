using System.Collections.Generic;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim.Settings;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The lobby's Wiki behaviour button, its words and how it travels between machines, as <c>docs/mechanics/wiki.md</c>,
/// section 10, and <c>docs/multiplayer.md</c>, section 14, have them.
/// </summary>
public class LobbyWikiBehaviorTests
{
	[Fact]
	public void The_three_values_are_the_mods_words_or_the_engines_where_its_tables_lack_them()
	{
		var table = new Dictionary<string, string>
		{
			[CLobbyRulesText.WikiBehaviorNormalKey] = "Normal",
			[CLobbyRulesText.WikiBehaviorNoFogKey] = "Kein Nebel des Krieges",
		};
		string Localise(string key) => table.TryGetValue(key, out string? text) ? text : key;

		Assert.Equal("Normal", CLobbyRulesText.WikiBehaviorValue(Localise, EWikiBehavior.Normal));
		Assert.Equal("Kein Nebel des Krieges", CLobbyRulesText.WikiBehaviorValue(Localise, EWikiBehavior.NoFogOfWar));
		Assert.Equal("Disabled", CLobbyRulesText.WikiBehaviorValue(Localise, EWikiBehavior.Disabled));
		Assert.Equal("Wiki behavior", CLobbyRulesText.Text(Localise, CLobbyRulesText.WikiBehaviorKey, CLobbyRulesText.WikiBehavior));
	}

	[Fact]
	public void The_lobbys_chat_says_the_value_pressed_to()
	{
		var table = new Dictionary<string, string> { ["OPTION_CHANGED"] = "$FROM$ has changed to: $TO$" };
		string Localise(string key) => table.TryGetValue(key, out string? text) ? text : key;

		Assert.Equal("Wiki behavior has changed to: No fog of war", CLobbyOptionsText.Changed(
			key => key == CLobbyRulesText.WikiBehaviorKey ? CLobbyRulesText.Text(Localise, key, CLobbyRulesText.WikiBehavior) : Localise(key),
			CLobbyRulesText.WikiBehaviorKey, CLobbyRulesText.WikiBehaviorValue(Localise, EWikiBehavior.NoFogOfWar)));
	}

	[Fact]
	public void Each_value_travels_to_another_machine_as_the_two_rules()
	{
		foreach (EWikiBehavior behaviour in new[] { EWikiBehavior.Normal, EWikiBehavior.NoFogOfWar, EWikiBehavior.Disabled })
		{
			var host = new CGamePlaySettings();
			CWikiBehavior.Set(host, behaviour);
			List<int> sent = CLobbyOptionValues.Values(host, new CPlayerAutomation());

			// A client whose own choice was another's.
			var client = new CGamePlaySettings();
			CWikiBehavior.Set(client, CWikiBehavior.Next(behaviour));
			CLobbyOptionValues.Apply(sent, client, new CPlayerAutomation());

			Assert.Equal(behaviour, CWikiBehavior.Of(client));
			Assert.Equal(host.CollectStatistics, client.CollectStatistics);
			Assert.Equal(host.WikiIntel, client.WikiIntel);
		}
	}

	[Fact]
	public void An_older_machines_list_without_the_fog_leaves_it_as_it_was()
	{
		var host = new CGamePlaySettings();
		List<int> sent = CLobbyOptionValues.Values(host, new CPlayerAutomation());
		sent.RemoveAt(sent.Count - 1);

		var client = new CGamePlaySettings { WikiIntel = EWikiIntelRule.Open };
		CLobbyOptionValues.Apply(sent, client, new CPlayerAutomation());

		Assert.Equal(EWikiIntelRule.Open, client.WikiIntel);
		Assert.True(client.CollectStatistics);
	}
}
