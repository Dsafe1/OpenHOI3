using System;
using System.Collections.Generic;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Research;

namespace OpenHOI3.Screens;

/// <summary>
/// One technology in the tree: a <c>tech_entry</c> window. Which of its four
/// backgrounds shows, what its line reads and how far its bar is filled are
/// <see cref="CTechnologyScreenText"/>'s. See
/// <c>docs/mechanics/technologyscreen.md</c>, section 4.
/// </summary>
public sealed class CTechTreeEntry
{
	private static readonly (string Element, ETechBackground Kind)[] Backgrounds =
	{
		("bg_finnished", ETechBackground.Finished), ("bg_cant", ETechBackground.Cannot),
		("bg_oneshot", ETechBackground.OneShot), ("bg_endless", ETechBackground.Endless),
	};

	private readonly CGuiButton?[] _backgrounds = new CGuiButton?[Backgrounds.Length];
	private readonly CGuiIcon? _progress;
	private readonly CGuiIcon? _researching;
	private readonly CGuiTextBox? _name;
	private readonly CGuiTextBox? _difficulty;
	private readonly CGuiTextBox? _year;
	private readonly string _localisedName;

	/// <summary>What a declared window may set apart of the entry's one text (technologyscreen.md, section 8): the name, and the level.</summary>
	private const string NameFact = "technology", LevelFact = "level";

	/// <summary>Whether the country has all there is of it: a technology of many levels is never shown finished by its background.</summary>
	private const string CompleteFact = "complete";

	/// <summary>
	/// How its research stands (<see cref="CTechnologyScreenText.Research"/>), and where it is on the queue the figures of its line there: how
	/// far the level has got in hundredths and as a share, the day it will be done, whether that is within a year, and why it is passed over.
	/// </summary>
	private const string ResearchFact = "research", StandingFact = "standing", PercentFact = "research_percent", ShareFact = "research_share", DateFact = "research_date",
		SoonFact = "research_soon", HeldFact = "held_why";

	/// <summary>How many years before its time the level worked towards would be researched.</summary>
	private const string AheadFact = "years_ahead";

	private int _levelSaid = -1;
	private long _heldHour = -1;

	/// <summary>Raised when the entry is clicked, and when it is clicked twice.</summary>
	public event Action? Pressed;
	public event Action? DoublePressed;

	private CTechTreeEntry(CGuiContext context, CGuiWindow window, CTechnology technology)
	{
		Window = window;
		Technology = technology;
		_localisedName = context.Localisation.Localise(technology.Name);

		// Whichever background is showing is what takes the click.
		for (int index = 0; index < Backgrounds.Length; index++)
		{
			CGuiButton? background = window.FindButton(Backgrounds[index].Element);
			_backgrounds[index] = background;
			if (background is not null)
			{
				background.Pressed += () => Pressed?.Invoke();
				background.DoublePressed += () => DoublePressed?.Invoke();
			}
		}

		_progress = window.FindIcon("progress");
		_researching = window.FindIcon("tech_status_researching");
		_name = window.FindTextBox("name");
		_difficulty = window.FindTextBox("difficulty");
		_year = window.FindTextBox("year");

		window.Publish(NameFact, _localisedName);
		CTechCategoryIcons.ShowFinishType(window, technology, small: true);
		CTechCategoryIcons.Fill(context, window.FindBox("input_box"), technology, small: true);
	}

	public CGuiWindow Window { get; }

	public CTechnology Technology { get; }

	/// <summary>Whether it stands at a place of a mod's window for its folder, and is shown and hidden with that.</summary>
	public bool Placed { get; set; }

	public static CTechTreeEntry? Create(CGuiContext context, CTechnology technology)
	{
		CGuiWindow? window = CGuiWindow.CreateEntry(context, "tech_entry");
		return window is null ? null : new CTechTreeEntry(context, window, technology);
	}

	/// <param name="given">What each project on the queue is given of a day's research leadership (<c>CResearch.ShareOut</c>).</param>
	public void Update(CGameState state, CCountry country, Func<string, string> localise, IReadOnlyDictionary<string, CFixedPoint> given)
	{
		int level = country.TechnologyLevels.GetValueOrDefault(Technology.Name);
		bool mayResearch = CResearch.MayResearchNext(state, country, Technology);
		ETechBackground shown = CTechnologyScreenText.Background(Technology, level, mayResearch);
		for (int index = 0; index < Backgrounds.Length; index++)
		{
			if (_backgrounds[index] is { } background)
			{
				background.Visible = Backgrounds[index].Kind == shown;
			}
		}

		bool queued = country.ResearchQueue.Contains(Technology.Name);
		if (_researching is not null)
		{
			_researching.Visible = queued;
		}
		SayResearch(state, country, localise, level, queued, mayResearch, given.GetValueOrDefault(Technology.Name));
		_progress?.SetProgress(CTechnologyScreenText.Progress(Technology, level));
		if (level != _levelSaid)
		{
			_levelSaid = level;
			Window.Publish(LevelFact, CTechnologyScreenText.EntryLevel(localise, Technology, level));
			Window.Publish(CompleteFact, level >= Technology.HighestLevel ? "yes" : "no");
		}
		if (_name is not null)
		{
			_name.Text = CTechnologyScreenText.EntryName(localise, _localisedName, Technology, level);
		}

		bool showsCost = CTechnologyScreenText.ShowsCost(Technology, level);
		if (_difficulty is not null)
		{
			_difficulty.Text = showsCost ? CTechnologyScreenText.Difficulty(Technology.Difficulty) : "";
		}
		if (_year is not null)
		{
			_year.Text = showsCost
				? CTechnologyScreenText.YearDue(Technology, level).ToString(System.Globalization.CultureInfo.InvariantCulture)
				: "";
		}
	}

	/// <summary>What its line on the queue says of it, told a declared window, and what its year says: the figures are the line's own (<see cref="CCurrentResearchEntry"/>).</summary>
	private void SayResearch(CGameState state, CCountry country, Func<string, string> localise, int level, bool queued, bool mayResearch, CFixedPoint leadership)
	{
		System.Globalization.CultureInfo plain = System.Globalization.CultureInfo.InvariantCulture;
		string research = CTechnologyScreenText.Research(queued, mayResearch, leadership);
		Window.Publish(AheadFact, CTechnologyScreenText.YearsAhead(Technology, level, state.Date.Year).ToString(plain));
		if (queued)
		{
			CFixed15 progress = country.ResearchProgress.GetValueOrDefault(Technology.Name);
			int days = CResearch.DaysToFinish(state, country, Technology, leadership);
			Window.Publish(PercentFact, CTechnologyScreenText.QueueProgress(progress).ToString(plain));
			Window.Publish(ShareFact, CTechnologyScreenText.QueueShare(progress));
			Window.Publish(DateFact, days < 0 ? "" : CTechnologyScreenText.QueueDate(localise, state.Date, days));
			Window.Publish(SoonFact, days < CDate.DaysPerYear ? "yes" : "no");
		}
		if (research == "held" && state.TotalHours != _heldHour)
		{
			_heldHour = state.TotalHours;                   // its needs written out: once an hour of the game, not a frame
			Window.Publish(HeldFact, Interface.Tooltips.CTechnologyTooltips.Held(localise, state, country, Technology));
		}
		Window.Publish(ResearchFact, research);
		Window.Publish(StandingFact, CTechnologyScreenText.Standing(Technology, level, queued, mayResearch));
	}
}
