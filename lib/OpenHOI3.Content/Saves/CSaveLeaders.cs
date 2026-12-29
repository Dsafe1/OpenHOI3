using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Leaders;

namespace OpenHOI3.Content.Saves;

/// <summary>
/// A country's <c>active_leaders</c>: the leaders in service, in their order, and only their state - rank, skill where
/// it is not the file's, experience, the progress towards a trait and the traits gained. Everything else of a leader is
/// his file's, and a save keeps no history of him. See <c>docs/mechanics/savegame.md</c>, section 5.
/// </summary>
public static class CSaveLeaders
{
	/// <summary>An enhanced game's: the traits an effect took from a leader (<c>savegame.md</c>, section 34).</summary>
	public const string TraitsTakenKey = "openhoi_traits_taken";

	/// <summary>
	/// An enhanced game's: the leaders not in service whom an effect changed, each written as one in service is
	/// (<c>savegame.md</c>, section 34).
	/// </summary>
	public const string InactiveKey = "openhoi_inactive_leaders";

	public static void Read(CGameState state, CCountry country, ClausewitzNode block, CSaveReport report)
	{
		country.ActiveLeaders.Clear();
		country.ActiveLeaders.AddRange(ReadEach(state, block, report));
	}

	/// <summary>The leaders not in service whom an effect changed: their state alone, none of them put in service.</summary>
	public static void ReadInactive(CGameState state, ClausewitzNode block, CSaveReport report)
	{
		foreach (CLeader leader in ReadEach(state, block, report))
		{
			leader.ChangedWhileInactive = true;
		}
	}

	private static List<CLeader> ReadEach(CGameState state, ClausewitzNode block, CSaveReport report)
	{
		var read = new List<CLeader>();
		foreach (ClausewitzNode entry in block.Children)
		{
			if (entry.Key is null || !entry.IsBlock || !int.TryParse(entry.Key, out int id))
			{
				continue;
			}
			// He must be one of the files' leaders; a number that is none is passed over, as the original passes it.
			if (!state.Leaders.TryGetValue(id, out CLeader? leader))
			{
				report.Unread("active_leaders", "a leader of no file's, passed over");
				continue;
			}
			ClausewitzNode? taken = null;
			foreach (ClausewitzNode key in entry.Children)
			{
				switch (key.Key)
				{
					case null:
						break;
					case "rank":
						leader.Rank = (int)CSaveValues.Whole(key.Value);
						break;
					case "skill":
						leader.Skill = (int)CSaveValues.Whole(key.Value);
						break;
					case "current_experience":
						leader.Experience = CSaveValues.Fixed15(key.Value);
						break;
					case "gainable_trait" when key.IsBlock:
						ReadProgress(state, leader.TraitProgress, key, report);
						break;
					case "trait" when key.IsBlock:
						foreach (ClausewitzNode name in key.Children)
						{
							// One already held is not added twice.
							if (state.Traits.FirstOrDefault(trait => trait.Key == name.Value) is { } trait
								&& !leader.Traits.Contains(trait))
							{
								leader.Traits.Add(trait);
							}
						}
						break;
					case TraitsTakenKey when key.IsBlock:
						taken = key;
						break;
					default:
						report.Unread("leader", key.Key);
						break;
				}
			}
			// What an effect took from him, whatever his file gives him.
			foreach (ClausewitzNode name in taken?.Children ?? new List<ClausewitzNode>())
			{
				if (state.Traits.FirstOrDefault(trait => trait.Key == name.Value) is { } trait)
				{
					leader.Traits.Remove(trait);
					leader.TraitsTaken.Add(trait);
				}
			}
			// Then his skill and experience are raised to their floors, as after any reading of him - but in an enhanced game an
			// experience of nothing is what an effect left him, not one still to come from his file.
			CLeaders.SettleSkill(leader, fromFile: !state.Rules.Enhanced);
			read.Add(leader);
		}
		return read;
	}

	/// <summary>
	/// The leaders in service, in their order: each <c>&lt;id&gt;=</c> at column 0, then his rank, his skill where it is
	/// not his file's, his experience with five places, his progress towards each trait and his traits.
	/// </summary>
	public static void Write(CSaveTextWriter writer, CCountry country)
	{
		WriteEach(writer, "active_leaders", country.ActiveLeaders);
		var inService = new HashSet<CLeader>(country.ActiveLeaders);
		List<CLeader> inactive = country.Leaders.FindAll(leader => leader.ChangedWhileInactive && !inService.Contains(leader));
		if (inactive.Count > 0)
		{
			WriteEach(writer, InactiveKey, inactive);
		}
	}

	private static void WriteEach(CSaveTextWriter writer, string key, List<CLeader> leaders)
	{
		writer.Begin(key);
		foreach (CLeader leader in leaders)
		{
			writer.KeyAtColumnZero(leader.Id.ToString(System.Globalization.CultureInfo.InvariantCulture));
			writer.OpenBrace();
			writer.Int("rank", leader.Rank);
			if (leader.Skill != leader.StartingSkill)
			{
				writer.Int("skill", leader.Skill);
			}
			writer.Key("current_experience");
			writer.Line(CSaveValues.FiveText(leader.Experience));
			writer.Begin("gainable_trait");
			// Each definition's progress under its trait's name, in the order it was made: a trait two definitions give is
			// written twice.
			foreach ((CGainableTrait gainable, int progress) in leader.TraitProgress.Progress)
			{
				writer.Fixed(gainable.Trait.Key, new CFixedPoint(progress));
			}
			writer.Int("duration", leader.TraitProgress.Duration);
			writer.Int("current", leader.TraitProgress.CurrentHour);
			writer.End();
			if (leader.Traits.Count > 0)
			{
				writer.Words("trait", leader.Traits.Select(trait => trait.Key));
			}
			if (leader.TraitsTaken.Count > 0)
			{
				writer.Words(TraitsTakenKey, leader.TraitsTaken.Select(trait => trait.Key).OrderBy(key => key, System.StringComparer.Ordinal));
			}
			writer.End();
		}
		writer.End();
	}

	private static void ReadProgress(CGameState state, CTraitProgress progress, ClausewitzNode block, CSaveReport report)
	{
		progress.Progress.Clear();
		progress.Duration = 0;
		progress.CurrentHour = -1;
		foreach (ClausewitzNode entry in block.Children)
		{
			switch (entry.Key)
			{
				case null:
					break;
				case "duration":
					progress.Duration = (int)CSaveValues.Whole(entry.Value);
					break;
				case "current":
					progress.CurrentHour = (int)CSaveValues.Whole(entry.Value);
					break;
				default:
					// The first definition of the trait, in the file's order, that this leader has no progress in yet: a
					// trait written twice is two definitions' (savegame.md, section 5).
					if (state.GainableTraits.All.FirstOrDefault(gainable => gainable.Trait.Key == entry.Key
						&& !progress.Progress.ContainsKey(gainable)) is { } definition)
					{
						progress.Progress[definition] = (int)CSaveValues.Fixed(entry.Value).Raw;
					}
					else
					{
						report.Unread("gainable_trait", entry.Key);
					}
					break;
			}
		}
	}
}
