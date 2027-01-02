namespace OpenHOI3.Sim.Settings;

/// <summary>
/// The lobby's Wiki behaviour (<see cref="EWikiBehavior"/>) read from the two rules it stands for and written into them
/// (<c>docs/mechanics/wiki.md</c>, section 10). No figure of its own is kept: the two rules are what a save holds and
/// what goes between machines, so a mod that declares the two ticks in its place, <c>statistics</c> and
/// <c>wiki_intel</c>, plays by the same rules.
/// </summary>
public static class CWikiBehavior
{
	/// <summary>The three in a press's order.</summary>
	public const int Count = 3;

	/// <summary>What the two rules make: no record is Disabled whatever the fog; else the fog's.</summary>
	public static EWikiBehavior Of(CGamePlaySettings play)
	{
		if (!play.CollectStatistics)
		{
			return EWikiBehavior.Disabled;
		}
		return play.WikiIntel == EWikiIntelRule.FogOfWar ? EWikiBehavior.Normal : EWikiBehavior.NoFogOfWar;
	}

	/// <summary>
	/// The two rules set for a behaviour. Disabled turns the record off and leaves the fog as it was, which then hides
	/// nothing, there being no Wiki; another press brings the record back with the fog a later step sets.
	/// </summary>
	public static void Set(CGamePlaySettings play, EWikiBehavior behaviour)
	{
		switch (behaviour)
		{
			case EWikiBehavior.Normal:
				play.CollectStatistics = true;
				play.WikiIntel = EWikiIntelRule.FogOfWar;
				break;
			case EWikiBehavior.NoFogOfWar:
				play.CollectStatistics = true;
				play.WikiIntel = EWikiIntelRule.Open;
				break;
			default:
				play.CollectStatistics = false;
				break;
		}
	}

	/// <summary>The next of the three a press gives, Disabled followed by Normal.</summary>
	public static EWikiBehavior Next(EWikiBehavior behaviour) => (EWikiBehavior)(((int)behaviour + 1) % Count);

	/// <summary>The one before, for a mod's arrow back: Normal followed by Disabled.</summary>
	public static EWikiBehavior Previous(EWikiBehavior behaviour) => (EWikiBehavior)(((int)behaviour + Count - 1) % Count);
}
