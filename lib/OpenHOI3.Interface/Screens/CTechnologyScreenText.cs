using System;
using System.Globalization;
using OpenHOI3.Interface.Text;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Research;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// What the technology screen writes into its elements, as the original builds them.
/// See <c>docs/mechanics/technologyscreen.md</c>.
/// </summary>
public static class CTechnologyScreenText
{
	public const string LeadershipKey = "DISPOSAL_OF_LEADERSHIP";
	public const string ProjectsKey = "CURR_RES_LABEL";
	public const string AtMaxKey = "TECH_AT_MAX";
	public const string StartKey = "ITEM_RESEARCH_START";
	public const string CancelKey = "cancel";

	/// <summary>What the queue shows when a level has no day it will be finished on.</summary>
	public const string NoDate = "?";

	/// <summary>What a skill shows when there is next to none of it.</summary>
	public const string NoSkill = "-";

	/// <summary>A skill at or under this, in thousandths, is not counted out.</summary>
	private const long LeastSkillShown = 99;

	/// <summary>The most frames the skill indicator has.</summary>
	private const long MostSkillFrames = 20;

	/// <summary>A project given at least this much of a point, in thousandths, is fully manned.</summary>
	private const long FullyManned = 990;

	/// <summary>
	/// Whether a leadership share's slider starts locked. The original's screen keeps no locks of its own: as it is built
	/// - once, as a game is entered, and again when the played country changes - it reads the first four entries of the
	/// production screen's locks by its own list places, the shares' order turned round, so research goes by the
	/// first and officers by the fourth. <paramref name="locksAsEntered"/> is that list as it stood then: a lock set on
	/// the production screen afterwards never reaches this screen (<c>docs/mechanics/sliders.md</c>, section 3).
	/// </summary>
	public static bool StartsLocked(System.Collections.Generic.IReadOnlyList<int> locksAsEntered, int share)
	{
		int entry = OpenHOI3.Sim.Economy.CLeadership.CategoryCount - 1 - share;
		return entry >= 0 && entry < locksAsEntered.Count && locksAsEntered[entry] > 0;
	}

	/// <summary>The heading over the four sliders: the words and the country's leadership to two decimals.</summary>
	public static string LeadershipLabel(Func<string, string> localise, CCountry country)
	{
		return localise(LeadershipKey) + ":" + CColouredText.In(CColouredText.Yellow) + " " + Leadership(country);
	}

	/// <summary>The figure of that heading alone, for a declared window that sets the two apart.</summary>
	public static string Leadership(CCountry country) => CNumberText.Format(country.TotalLeadership, 2);

	/// <summary>
	/// The line over the queue: how many projects there are, of how many the research
	/// leadership mans. The count is green until it is a whole project or more over,
	/// and yellow after.
	/// </summary>
	public static string ProjectsLabel(Func<string, string> localise, int projects, CFixedPoint researchLeadership)
	{
		char colour = projects * CFixedPoint.Scale - researchLeadership.Raw >= CFixedPoint.Scale
			? CColouredText.Yellow
			: CColouredText.Green;
		return CTextTemplate.Fill(localise(ProjectsKey),
			("CURR", CColouredText.In(colour) + projects.ToString(CultureInfo.InvariantCulture) + CColouredText.In('W')),
			("MAX", CNumberText.Format(researchLeadership, 2)));
	}

	/// <summary>Which background a technology in the tree gets.</summary>
	public static ETechBackground Background(CTechnology technology, int level, bool mayResearch)
	{
		if (technology.IsSingleLevel)
		{
			return level >= 1 ? ETechBackground.Finished : mayResearch ? ETechBackground.OneShot : ETechBackground.Cannot;
		}
		return mayResearch ? ETechBackground.Endless : ETechBackground.Cannot;
	}

	/// <summary>
	/// How a technology stands, in one word for a window that says it in its own: <c>done</c>, had to its last level;
	/// <c>queued</c>; <c>open</c>, its next level may be researched; <c>locked</c>.
	/// </summary>
	public static string Standing(CTechnology technology, int level, bool queued, bool mayResearch)
	{
		return queued ? "queued" : level >= technology.HighestLevel ? "done" : mayResearch ? "open" : "locked";
	}

	/// <summary>
	/// The part of <see cref="EntryName"/> after the name, for a declared window that sets the two apart: the level worked
	/// towards of how many, the word for one had to its last, and nothing for a technology of one level.
	/// </summary>
	public static string EntryLevel(Func<string, string> localise, CTechnology technology, int level)
	{
		if (technology.IsSingleLevel)
		{
			return "";
		}
		int most = technology.HighestLevel;
		return level < most ? (level + 1).ToString(CultureInfo.InvariantCulture) + "/" + most.ToString(CultureInfo.InvariantCulture)
			: localise(AtMaxKey);
	}

	/// <summary>
	/// A technology's line in the tree: its name alone when it has one level; otherwise
	/// the name, the level being worked towards and the last there is - or, with every
	/// level had, the words for that.
	/// </summary>
	public static string EntryName(Func<string, string> localise, string name, CTechnology technology, int level)
	{
		if (technology.IsSingleLevel)
		{
			return name;
		}
		int most = technology.HighestLevel;
		if (level < most)
		{
			return name + ": " + (level + 1).ToString(CultureInfo.InvariantCulture)
				+ " / " + most.ToString(CultureInfo.InvariantCulture);
		}
		return name + ": " + localise(AtMaxKey);
	}

	/// <summary>How much of a technology's bar is filled, in hundredths: the levels had of those there are.</summary>
	public static int Progress(CTechnology technology, int level)
	{
		return technology.IsSingleLevel ? 0 : level * 100 / technology.HighestLevel;
	}

	/// <summary>The difficulty: green under 3, yellow from 3 to 5, red above.</summary>
	public static string Difficulty(int difficulty)
	{
		char colour = difficulty < 3 ? CColouredText.Green : difficulty > 5 ? CColouredText.Red : CColouredText.Yellow;
		return CColouredText.In(colour) + difficulty.ToString(CultureInfo.InvariantCulture);
	}

	/// <summary>The year the level after the one the country has is due.</summary>
	public static int YearDue(CTechnology technology, int level)
	{
		int next = level + 1;
		if (technology.IsSingleLevel || next <= 1)
		{
			return technology.StartYear;
		}
		return technology.FirstOffset + Math.Max(next - 2, 0) * technology.AdditionalOffset;
	}

	/// <summary>Whether an entry shows a difficulty and a year at all: not once a technology of one level is had.</summary>
	public static bool ShowsCost(CTechnology technology, int level)
	{
		return !(technology.IsSingleLevel && level >= 1);
	}

	/// <summary>
	/// A theory or practical as a number: to one decimal, green when it is another
	/// country's being shared, and a dash when there is next to none.
	/// </summary>
	public static string Skill(CFixedPoint level, bool shared)
	{
		if (level.Raw <= LeastSkillShown)
		{
			return NoSkill;
		}
		string text = CNumberText.Format(level, 1);
		return shared ? CColouredText.In(CColouredText.Green) + text : text;
	}

	/// <summary>The frame of the skill indicator: the whole part, at least one for any skill at all, at most twenty.</summary>
	public static int SkillFrame(CFixedPoint level)
	{
		long whole = level.Raw / CFixedPoint.Scale;
		if (whole == 0)
		{
			return level.Raw > 0 ? 1 : 0;
		}
		return (int)Math.Min(whole, MostSkillFrames);
	}

	/// <summary>The day a level will be finished, as the queue writes it: year, month, day.</summary>
	public static string QueueDate(Func<string, string> localise, CDate today, int days)
	{
		if (days < 0)
		{
			return NoDate;
		}
		CDate done = today.AddDays(days);
		return done.Year.ToString(CultureInfo.InvariantCulture) + " " + localise(done.MonthKey) + " "
			+ done.Day.ToString(CultureInfo.InvariantCulture);
	}

	/// <summary>The level being worked on, in roman numerals.</summary>
	public static string QueueLevel(int level)
	{
		return CRomanNumerals.Format(level + 1);
	}

	/// <summary>A project's name in the queue, with the level being worked on when it has more than one.</summary>
	public static string QueueName(string name, CTechnology technology, int level)
	{
		return technology.IsSingleLevel ? name : name + ": " + (level + 1).ToString(CultureInfo.InvariantCulture);
	}

	/// <summary>How far a level has got, in hundredths.</summary>
	public static int QueueProgress(CFixed15 progress)
	{
		return (int)((progress.Raw * 100) >> CFixed15.Places);
	}

	/// <summary>
	/// How the research of a technology of the tree stands, in one word for a declared window: <c>no</c>, not on the queue;
	/// <c>held</c>, on it though its level may not be researched, so that it is passed over; <c>waits</c>, on it and given nothing,
	/// the leadership having run out before it; <c>worked</c>, given leadership, a whole point or less.
	/// </summary>
	/// <param name="leadership">What the project is given of a day's research leadership (<c>CResearch.ShareOut</c>).</param>
	public static string Research(bool queued, bool mayResearch, CFixedPoint leadership)
	{
		return !queued ? "no" : !mayResearch ? "held" : leadership.Raw > 0 ? "worked" : "waits";
	}

	/// <summary>How far a level has got as a share of one, to the thousandth, for a declared window's meter: finer than <see cref="QueueProgress"/>, and cut off as that is.</summary>
	public static string QueueShare(CFixed15 progress)
	{
		return (((progress.Raw * 1000) >> CFixed15.Places) / 1000m).ToString("0.###", CultureInfo.InvariantCulture);
	}

	/// <summary>How many years before its time the level after the one the country has would be researched: nought once it is due, or where there is none.</summary>
	public static int YearsAhead(CTechnology technology, int level, int year)
	{
		return level >= technology.HighestLevel ? 0 : Math.Max(0, YearDue(technology, level) - year);
	}

	/// <summary>Which background a project gets, from the leadership it is given a day.</summary>
	public static EQueueBackground QueueBackground(CFixedPoint leadership)
	{
		return leadership.Raw >= FullyManned ? EQueueBackground.Green
			: leadership.Raw > 0 ? EQueueBackground.Orange
			: EQueueBackground.Red;
	}

	/// <summary>
	/// The line under the heading of the panel for one technology, <c>name_expl</c>: its name and, in brackets, the
	/// level it would be. The heading itself, <c>name</c>, is <see cref="LevelName"/>.
	/// </summary>
	public static string DetailName(string name, CTechnology technology, int level)
	{
		int next = technology.IsSingleLevel ? 1 : level + 1;
		return name + " (" + next.ToString(CultureInfo.InvariantCulture) + ")";
	}

	/// <summary>
	/// The name of one level of a technology, which is where a model's name comes from:
	/// the text of <c>TAG_key_level</c> if there is one, else of <c>key_level</c>, else
	/// the technology's own name with the level after it when it has more than one.
	/// </summary>
	/// <param name="find">Answers the text of a key, or null when there is none.</param>
	public static string LevelName(Func<string, string?> find, string tag, CTechnology technology, string name, int level)
	{
		string number = level.ToString(CultureInfo.InvariantCulture);
		return find(tag + "_" + technology.Name + "_" + number)
			?? find(technology.Name + "_" + number)
			?? (technology.IsSingleLevel ? name : name + ": " + number);
	}
}
