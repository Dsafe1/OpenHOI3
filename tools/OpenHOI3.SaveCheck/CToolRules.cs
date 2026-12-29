using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Rules;

/// <summary>
/// The rules a trial plays its game by, where they are to be other than the folders': <c>enhanced</c> among a
/// command's arguments plays a game of folders with no rules file - Their Finest Hour's own - as an enhanced one, every
/// fix a game asks of its rules on, so that a fix can be tried at the base game's later starts; and
/// <c>without=NAME</c>, as often as wanted, plays an enhanced game without that fix, whatever its folders or its save
/// say - to set a game with a fix beside the same game without it (<c>docs/enhanced.md</c>). A fix that acts as the
/// files are read is the folders' either way. <c>with=NAME</c> does the same the other way round for a mod's choice,
/// which is off unless named; <c>without=NAME</c> takes one of those off too.
/// </summary>
internal static class CToolRules
{
	public const string EnhancedSwitch = "enhanced";

	public const string WithoutSwitch = "without=";

	/// <summary><c>with=NAME</c>, as often as wanted: an enhanced game played with that choice of a mod's, whatever its folders or its save say.</summary>
	public const string WithSwitch = "with=";

	/// <summary>An enhanced game made to record no playthrough, to check that recording changes nothing (playthrough.md).</summary>
	public const string NoPlaythroughSwitch = "noplaythrough";

	/// <summary>
	/// The lobby's rule to collect statistics turned off, as a host turns it off before Play: no statistics and no
	/// playthrough record, a save's dropped (statisticsrecord.md, section 6; playthrough.md, section 1).
	/// </summary>
	public const string NoStatisticsSwitch = "nostatistics";

	/// <summary>Sets the game's rules by the arguments, and says in a line what they then are where it changed them.</summary>
	public static void Apply(CGameState state, IReadOnlyList<string> args)
	{
		bool changed = false;
		if (args.Contains(NoPlaythroughSwitch))
		{
			state.Playthrough.TurnedOff = true;
			Console.WriteLine("the playthrough record: off");
		}
		if (args.Contains(NoStatisticsSwitch))
		{
			state.GamePlay.CollectStatistics = false;
			state.Playthrough.FollowRule(state);
			Console.WriteLine("the rule to collect statistics: off");
		}
		if (args.Contains(EnhancedSwitch) && !state.Rules.Enhanced)
		{
			state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
			// Enhanced from here, its playthrough record starts here, as a game enhanced by its folders starts it when made.
			state.Playthrough.Start(state);
			changed = true;
		}
		List<EFix> off = args.Where(a => a.StartsWith(WithoutSwitch, StringComparison.Ordinal))
			.Select(a => CFixes.Named(a[WithoutSwitch.Length..])).Where(fix => fix is not null).Select(fix => fix!.Value).ToList();
		List<EChoice> dropped = args.Where(a => a.StartsWith(WithoutSwitch, StringComparison.Ordinal))
			.Select(a => CChoices.Named(a[WithoutSwitch.Length..])).Where(choice => choice is not null).Select(choice => choice!.Value).ToList();
		foreach (string unknown in args.Where(a => a.StartsWith(WithoutSwitch, StringComparison.Ordinal)
			&& CFixes.Named(a[WithoutSwitch.Length..]) is null && CChoices.Named(a[WithoutSwitch.Length..]) is null))
		{
			Console.WriteLine($"'{unknown}' names no fix and no choice and is left aside");
		}
		List<EChoice> chosen = args.Where(a => a.StartsWith(WithSwitch, StringComparison.Ordinal))
			.Select(a => CChoices.Named(a[WithSwitch.Length..])).Where(choice => choice is not null).Select(choice => choice!.Value).ToList();
		foreach (string unknown in args.Where(a => a.StartsWith(WithSwitch, StringComparison.Ordinal)
			&& CChoices.Named(a[WithSwitch.Length..]) is null))
		{
			Console.WriteLine($"'{unknown}' names no choice and is left aside");
		}
		if (state.Rules.Enhanced && (off.Count > 0 || chosen.Count > 0 || dropped.Count > 0))
		{
			state.Rules.CopyFrom(new CRules(state.Rules.Without.Concat(off), state.Rules.With.Concat(chosen).Except(dropped)));
			changed = true;
		}
		if (changed)
		{
			Console.WriteLine($"the rules: {state.Rules.Text}");
		}
	}
}
