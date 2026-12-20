using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using OpenHOI3.Content.Windows;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A page made beside the frame (<c>docs/mechanics/wiki.md</c>, section 5): one at a time, the page wanted most lately
/// next, one no longer wanted not shown; and made in three steps - the mods gathered and their articles' Lua run on the
/// frame's thread, the rest on a worker - it is the page made in one.
/// </summary>
public class WikiMakingTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");
	private static readonly CWikiAddress Battle = new(EWikiKind.Battle, "1");
	private static readonly CWikiAddress Germany = new(EWikiKind.Country, "GER");
	private static readonly CWikiAddress Poland = new(EWikiKind.Country, "POL");

	[Fact]
	public void One_page_is_made_at_a_time_and_the_one_wanted_most_lately_waits_for_it()
	{
		var queue = new CWikiMakingQueue();
		Assert.Null(queue.Start());

		queue.Want(Battle);
		Assert.Equal(Battle, queue.Start());
		Assert.Equal(Battle, queue.Making);
		// Wanted again as it is made, it does not wait to be made a second time.
		queue.Want(Battle);
		Assert.Null(queue.Waiting);
		Assert.Null(queue.Start());

		// Two asked for meanwhile: only the later waits, and nothing begins beside the one being made.
		queue.Want(Germany);
		queue.Want(Poland);
		Assert.Equal(Poland, queue.Waiting);
		Assert.Null(queue.Start());

		// The battle's page, no longer wanted, is not to be shown; then Poland's is begun, and is.
		Assert.False(queue.Done(Battle));
		Assert.Equal(Poland, queue.Start());
		Assert.Null(queue.Waiting);
		Assert.True(queue.Done(Poland));
		Assert.Null(queue.Start());
	}

	[Fact]
	public void A_page_wanted_again_before_it_is_done_is_shown_and_none_is_once_nothing_is_wanted()
	{
		var queue = new CWikiMakingQueue();
		queue.Want(Battle);
		queue.Start();
		queue.Want(Germany);
		queue.Want(Battle);
		Assert.Null(queue.Waiting);
		Assert.True(queue.Done(Battle));

		queue.Want(Germany);
		queue.Start();
		// The window shut: nothing wanted, nothing shown, nothing begun.
		queue.Want(null);
		Assert.False(queue.Done(Germany));
		Assert.Null(queue.Start());
	}

	[Fact]
	public void A_page_quicker_than_a_moment_shows_no_spinner()
	{
		Assert.False(CWikiMakingQueue.Spins(0));
		Assert.False(CWikiMakingQueue.Spins(CWikiMakingQueue.SpinnerAfterMs - 1));
		Assert.True(CWikiMakingQueue.Spins(CWikiMakingQueue.SpinnerAfterMs));
	}

	[Fact]
	public void The_mods_own_pages_are_made_on_the_frames_thread_and_the_wikis_own_beside_it()
	{
		Assert.True(CWiki.MadeBeside(Battle));
		Assert.True(CWiki.MadeBeside(CWiki.Home));
		Assert.True(CWiki.MadeBeside(new CWikiAddress(EWikiKind.Search, "mlawa")));
		Assert.False(CWiki.MadeBeside(new CWikiAddress(EWikiKind.Pages, "")));
		Assert.False(CWiki.MadeBeside(new CWikiAddress(EWikiKind.Page, "country_info/conversion")));
		Assert.False(CWiki.MadeBeside(new CWikiAddress(EWikiKind.Article, "help/fuel")));
		// A talk page of a mod's article too; one of the Wiki's own pages beside it.
		Assert.False(CWiki.MadeBeside(CWikiNotes.TalkOf(new CWikiAddress(EWikiKind.Article, "help/fuel"))));
		Assert.True(CWiki.MadeBeside(CWikiNotes.TalkOf(Battle)));
	}

	[Fact]
	public void The_talk_page_of_a_mods_article_is_titled_without_running_its_lua()
	{
		(CGameState state, CWiki wiki) = Mlawa();
		var mods = new CModWikiStandIn();
		wiki.ModWiki = () => mods;
		CWikiMaking making = wiki.Prepare(state, CWikiNotes.TalkOf(new CWikiAddress(EWikiKind.Article, "help/fuel")), "GER");
		Task.Run(() => wiki.Make(making)).Wait();
		Assert.Null(making.Failure);
		Assert.NotNull(making.Page);
		Assert.Contains("BICE_WIKI_FUEL", making.Page!.Title, StringComparison.Ordinal);
		Assert.Empty(mods.BuiltOn);
	}

	[Fact]
	public void A_page_made_in_three_steps_on_two_threads_is_the_page_made_in_one_and_runs_the_mods_lua_on_the_frames_thread()
	{
		int frame = Environment.CurrentManagedThreadId;
		foreach (CWikiAddress address in new[] { Germany, Battle, CWiki.Home, new CWikiAddress(EWikiKind.Search, "mlawa") })
		{
			(CGameState state, CWiki once) = Mlawa();
			CWikiPage? whole = Once(once, state, address);

			(CGameState again, CWiki wiki) = Mlawa();
			var mods = new CModWikiStandIn();
			int asked = 0;
			wiki.ModPages = () =>
			{
				asked++;
				Assert.Equal(frame, Environment.CurrentManagedThreadId);
				return new CModPagesStandIn();
			};
			wiki.ModWiki = () => mods;
			CWikiMaking making = wiki.Prepare(again, address, "GER");
			Assert.Equal(1, asked);
			Task.Run(() => wiki.Make(making)).Wait();
			Assert.Equal(1, asked);
			CWikiPage? page = wiki.Finish(making);

			Assert.Null(making.Failure);
			Assert.Equal(Shape(whole), Shape(page));
			Assert.All(mods.BuiltOn, thread => Assert.Equal(frame, thread));
			// The country's and the battle's pages had an article's section added; the main page the mods' box.
			Assert.Equal(address == Germany || address == Battle, mods.BuiltOn.Count > 0);
			Assert.Equal(address == CWiki.Home, page!.Sections.Any(s => s.Heading == "From the mods"));
		}
	}

	[Fact]
	public void A_redirect_is_made_as_the_page_it_leads_to()
	{
		(CGameState state, CWiki wiki) = Mlawa();
		var redirect = CWikiAddress.RedirectTo(Battle, "Battle of Nowhere");
		CWikiMaking making = wiki.Prepare(state, redirect);
		wiki.Make(making);
		Assert.Equal(Battle, making.Built);
		Assert.Equal(redirect, making.Address);
		Assert.Equal("Battle of Mlawa", wiki.Finish(making)!.Title);
	}

	private static CWikiPage? Once(CWiki wiki, CGameState state, CWikiAddress address)
	{
		wiki.ModPages = () => new CModPagesStandIn();
		wiki.ModWiki = () => new CModWikiStandIn();
		return wiki.Page(state, address, "GER");
	}

	/// <summary>What a page holds, as text: its title, infobox, lead, sections and statistics by heading and blocks, hatnotes and categories.</summary>
	private static string Shape(CWikiPage? page)
	{
		if (page is null)
		{
			return "none";
		}
		static string Runs(IEnumerable<CWikiRun>? runs) => runs is null ? "" : string.Concat(runs.Select(r => r.Text + (r.Link is { } link ? "<" + link + ">" : "")));
		static string Sections(IEnumerable<CWikiSection> sections) =>
			string.Join("|", sections.Select(s => s.Heading + ":" + s.Blocks.Count + ":" + string.Join(",", s.Blocks.Select(b =>
				b.Table is { } t ? "table" + t.Rows.Count : b.List is { } l ? "list" + l.Items.Count : (b.Subheading ?? "") + Runs(b.Paragraph) + (b.Note ?? "")))));
		return string.Join("\n", page.Title, page.Kind, Runs(page.From), Runs(page.Lead),
			string.Join("|", page.Infobox.Select(row => row.Label + "=" + Runs(row.Value ?? row.Left) + Runs(row.Right))),
			Sections(page.Sections), Sections(page.Statistics), Runs(page.Categories));
	}

	private static string Localise(string key) => key;

	private static (CGameState State, CWiki Wiki) Mlawa()
	{
		var state = new CGameState(new CDate(1939, 9, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Mlawa", isSea: false) { Owner = Pol, Controller = Pol },
				new CProvince(2, "Berlin", isSea: false) { Owner = Ger, Controller = Ger } },
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" },
				new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "" },
			});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var war = new CWar("Fall Weiss");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		state.Wars.Add(war);
		var infantry = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		CUnit Division(CCountryTag owner, int id, string name)
		{
			var unit = new CUnit(EUnitKind.Division, owner) { Id = id, Location = 1, Name = name };
			unit.SubUnits.Add(new CSubUnit(infantry) { Id = id * 10, Unit = unit, Strength = CFixedPoint.FromInt(30) });
			state.Country(owner)!.Units.Add(unit);
			return unit;
		}
		CUnit german = Division(Ger, 1, "1. Infanterie-Division"), polish = Division(Pol, 2, "8 Dywizja Piechoty");
		state.Playthrough.Start(state);
		var battle = new CCombat(1, ECombatKind.Land);
		battle.Attacker.Add(german);
		battle.Defender.Add(polish);
		state.Combats.Add(battle);
		CStrengthTrace.Lost(state, german.SubUnits[0], 4_000, ELossCause.Combat, battle);
		CStrengthTrace.Lost(state, polish.SubUnits[0], 9_000, ELossCause.Combat, battle);
		battle.IsConcluded = true;
		state.Playthrough.BattleEnded(state, battle);
		return (state, new CWiki(Localise));
	}

	/// <summary>A mod window's pages, listed only.</summary>
	private sealed class CModPagesStandIn : IModPages
	{
		public IReadOnlyList<CModPage> Pages { get; } = new[] { new CModPage("country_info/conversion", "BICE_WIN_CONVERSION", 10, "BICE_GROUP_COUNTRY", 20) };

		public void Collect(CGameState state, CModPage page, CCountryTag player) { }

		public void Draw(CModPage page, CCountryTag player, IModWindowCanvas canvas) { }

		public void Fill(CModPage page, CCountryTag player, INativeWindowCanvas canvas) { }

		public IReadOnlyList<OpenHOI3.Sim.Commands.CCommand> TakePosted() => Array.Empty<OpenHOI3.Sim.Commands.CCommand>();

		public bool TakeRefresh() => false;

		public string? TakeWikiOpen() => null;

		public int TakeMapCentre() => 0;
		public string? SceneData(CModPage page, CCountryTag player) => null;

		public void Act(CGameState state, CModPage page, CCountryTag player, string action, string value)
		{
		}
	}

	/// <summary>A mod's articles - one of its own, one adding to every country's page and one to the battles' - noting the thread each was built on, as its Lua's would be.</summary>
	private sealed class CModWikiStandIn : IModWiki
	{
		public List<int> BuiltOn { get; } = new();

		public IReadOnlyList<CModWikiEntry> Entries { get; } = new[]
		{
			new CModWikiEntry("help/fuel", "BICE_WIKI_FUEL", "BICE_GROUP_COUNTRY", 10, ""),
			new CModWikiEntry("country_fuel", "", "", 0, "country"),
			new CModWikiEntry("battle_weather", "", "", 0, "battle"),
		};

		public CModWikiContent? Build(CGameState state, CModWikiEntry entry, string player, string id)
		{
			BuiltOn.Add(Environment.CurrentManagedThreadId);
			var content = new CModWikiContent();
			content.Sections.Add(new CModWikiSection { Heading = entry.Name + " of " + id, Statistics = entry.Extends == "battle" });
			return content;
		}
	}
}
