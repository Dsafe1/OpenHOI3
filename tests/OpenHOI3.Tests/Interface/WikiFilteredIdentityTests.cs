using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Windows;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Notes;
using OpenHOI3.Sim;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A page's filtered views are the page itself to what is kept of it (<c>docs/mechanics/wiki.md</c>, section 4,
/// <i>Filters</i>): an order of battle's notes, its talk, what a mod adds to it and its name among others are those of
/// <c>wiki://oob/GER</c> on <c>wiki://oob/GER?kind=land</c>, whose own address the bar, the tab and a link keep. Over
/// <see cref="WikiOobTests.Germany"/>.
/// </summary>
public class WikiFilteredIdentityTests
{
	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	[Fact]
	public void A_pages_identity_is_its_address_without_its_filters_or_its_day()
	{
		Assert.Equal("wiki://oob/GER", CWikiAddress.Parse("wiki://oob/GER?kind=land&name=panzer@1939-09-01")!.Value.Identity.ToString());
		Assert.Equal("wiki://oob/GER", new CWikiAddress(EWikiKind.Oob, "GER").Identity.ToString());
		// A kind that reads no filters keeps its id whole, a question mark in it too.
		Assert.Equal("wiki://search/who?", new CWikiAddress(EWikiKind.Search, "who?").Identity.ToString());
		Assert.Equal("wiki://note/Why?", CWikiNotes.Key(CWikiNotes.Article("Why?")));
	}

	[Fact]
	public void A_note_on_an_order_of_battle_is_on_every_view_its_filters_make()
	{
		(CGameState state, CWiki wiki) = WikiOobTests.Germany();
		CWikiPage land = wiki.Page(state, CWikiAddress.Parse("wiki://oob/GER?kind=land")!.Value)!;
		// The view keeps its own address, for the bar, the tab and a link.
		Assert.Equal("wiki://oob/GER?kind=land", land.Address.ToString());

		// Its talk is the page's, and what is kept is kept under the page's address.
		CWikiAddress talk = CWikiNotes.TalkOf(land.Address);
		Assert.Equal("wiki://talk/oob/GER", talk.ToString());
		Assert.Equal("wiki://oob/GER", CWikiNotes.Key(land.Address));
		Assert.Equal("wiki://oob/GER", CWikiNoteHistory.KeyOf(talk));
		// A talk address a link held with the filters leads to the same.
		var filteredTalk = new CWikiAddress(EWikiKind.Talk, "oob/GER?kind=land");
		Assert.Equal(new CWikiAddress(EWikiKind.Oob, "GER"), CWikiNotes.Subject(filteredTalk));
		Assert.Equal("wiki://oob/GER", CWikiNoteHistory.KeyOf(filteredTalk));

		// A note written on the page unfiltered shows on the view, its talk and a saved copy of it.
		Assert.Null(CWikiNotes.TalkSection(wiki.Words, state.Notes, land.Address.Identity));
		state.Notes.Write(CWikiNotes.Key(new CWikiAddress(EWikiKind.Oob, "GER")), land.Title, "Hold the corps back.", false, state.Date.DayNumber);
		Assert.NotNull(CWikiNotes.Of(state.Notes, filteredTalk));
		Assert.NotNull(CWikiNotes.TalkSection(wiki.Words, state.Notes, land.Address.Identity));
		Assert.Equal("Hold the corps back.", Says(wiki.Page(state, talk)!.Lead));

		// One written on the view, by the talk its tab leads to, is kept under the page unfiltered: one note, not two.
		state.Notes.Write(CWikiNoteHistory.KeyOf(CWikiNotes.TalkOf(land.Address))!, land.Title, "Hold the corps back. Then strike.", false, state.Date.DayNumber);
		Assert.Single(state.Notes.All());
		Assert.Equal("Hold the corps back. Then strike.", state.Notes.Get("wiki://oob/GER")!.Text);
	}

	/// <summary>A mod's article adding to every order of battle, which notes the ids it is handed.</summary>
	private sealed class CModWikiStandIn : IModWiki
	{
		public List<string> Ids { get; } = new();

		public IReadOnlyList<CModWikiEntry> Entries { get; } = new[] { new CModWikiEntry("oob_reserves", "", "", 0, "oob") };

		public CModWikiContent? Build(CGameState state, CModWikiEntry entry, string player, string id)
		{
			Ids.Add(id);
			var content = new CModWikiContent();
			content.Sections.Add(new CModWikiSection { Heading = "Reserves of " + id });
			return content;
		}
	}

	[Fact]
	public void A_mods_article_on_an_order_of_battle_is_handed_its_country_not_its_filters()
	{
		(CGameState state, CWiki wiki) = WikiOobTests.Germany();
		var mod = new CModWikiStandIn();
		wiki.ModWiki = () => mod;
		CWikiPage land = wiki.Page(state, CWikiAddress.Parse("wiki://oob/GER?kind=land")!.Value)!;
		Assert.Equal(new[] { "GER" }, mod.Ids);
		Assert.Contains(land.Sections, s => s.Heading == "Reserves of GER");
	}
}
