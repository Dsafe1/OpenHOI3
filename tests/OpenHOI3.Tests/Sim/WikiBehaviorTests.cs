using OpenHOI3.Sim.Settings;

namespace OpenHOI3.Tests.Sim;

/// <summary>The lobby's Wiki behaviour and the two rules it sets, as <c>docs/mechanics/wiki.md</c>, section 10, has them.</summary>
public class WikiBehaviorTests
{
	[Fact]
	public void A_new_game_is_Normal_the_record_kept_and_the_fog_on()
	{
		var play = new CGamePlaySettings();

		Assert.True(play.CollectStatistics);
		Assert.Equal(EWikiIntelRule.FogOfWar, play.WikiIntel);
		Assert.Equal(EWikiBehavior.Normal, CWikiBehavior.Of(play));
	}

	[Fact]
	public void Each_of_the_three_sets_the_two_rules_and_is_read_back_from_them()
	{
		var play = new CGamePlaySettings();

		CWikiBehavior.Set(play, EWikiBehavior.NoFogOfWar);
		Assert.True(play.CollectStatistics);
		Assert.Equal(EWikiIntelRule.Open, play.WikiIntel);
		Assert.Equal(EWikiBehavior.NoFogOfWar, CWikiBehavior.Of(play));

		CWikiBehavior.Set(play, EWikiBehavior.Disabled);
		Assert.False(play.CollectStatistics);
		Assert.Equal(EWikiBehavior.Disabled, CWikiBehavior.Of(play));

		CWikiBehavior.Set(play, EWikiBehavior.Normal);
		Assert.True(play.CollectStatistics);
		Assert.Equal(EWikiIntelRule.FogOfWar, play.WikiIntel);
		Assert.Equal(EWikiBehavior.Normal, CWikiBehavior.Of(play));
	}

	[Fact]
	public void No_record_is_Disabled_whatever_the_fog_and_the_two_ticks_give_the_same_three()
	{
		// What a mod's two ticks, statistics and wiki_intel, set is read as the three-way button reads it.
		foreach ((bool collect, EWikiIntelRule fog, EWikiBehavior behaviour) in new[]
		{
			(true, EWikiIntelRule.FogOfWar, EWikiBehavior.Normal),
			(true, EWikiIntelRule.Open, EWikiBehavior.NoFogOfWar),
			(false, EWikiIntelRule.FogOfWar, EWikiBehavior.Disabled),
			(false, EWikiIntelRule.Open, EWikiBehavior.Disabled),
		})
		{
			var play = new CGamePlaySettings { CollectStatistics = collect, WikiIntel = fog };
			Assert.Equal(behaviour, CWikiBehavior.Of(play));
		}
	}

	[Fact]
	public void A_press_cycles_Normal_No_fog_of_war_Disabled_and_back()
	{
		var play = new CGamePlaySettings();
		var seen = new System.Collections.Generic.List<EWikiBehavior>();
		for (int press = 0; press < 4; press++)
		{
			EWikiBehavior next = CWikiBehavior.Next(CWikiBehavior.Of(play));
			CWikiBehavior.Set(play, next);
			seen.Add(CWikiBehavior.Of(play));
		}

		Assert.Equal(new[] { EWikiBehavior.NoFogOfWar, EWikiBehavior.Disabled, EWikiBehavior.Normal, EWikiBehavior.NoFogOfWar }, seen);
	}

	[Theory]
	[InlineData(EWikiBehavior.Normal, EWikiBehavior.Disabled)]
	[InlineData(EWikiBehavior.NoFogOfWar, EWikiBehavior.Normal)]
	[InlineData(EWikiBehavior.Disabled, EWikiBehavior.NoFogOfWar)]
	public void The_arrow_back_undoes_a_press(EWikiBehavior from, EWikiBehavior before)
	{
		Assert.Equal(before, CWikiBehavior.Previous(from));
		Assert.Equal(from, CWikiBehavior.Next(before));
	}
}
