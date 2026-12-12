using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Wiki.Notes;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Notes;
using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// the Wiki (<c>docs/mechanics/wiki.md</c>): the page at an address, the pages to start from, and search by name.
/// Reads the game, so it is asked only while the game runs no hours; what it reads is kept while the record does not grow.
/// </summary>
public sealed class CWiki
{
	private readonly CWikiWords _words;
	private CWikiRecord? _record;

	/// <summary>
	/// The Wiki of a localisation; with <paramref name="read"/>, every text it hands out read as it is drawn - in a Chinese
	/// game, a text held a character a byte read as its characters (<c>docs/mechanics/interface.md</c>, section 6, <i>Text
	/// of another character set</i>): its words, the names a search finds and every page finished (<see cref="Finish"/>).
	/// </summary>
	public CWiki(Func<string, string> localise, Func<string, string>? read = null)
	{
		_words = new CWikiWords(localise, read);
	}

	public CWikiWords Words => _words;

	/// <summary>A mod window's pages, which the Wiki shows as pages of its own (section 6); none where it gives none.</summary>
	public Func<OpenHOI3.Content.Windows.IModPages?>? ModPages { get; set; }

	/// <summary>The articles the mods write for the Wiki, pages of their own and sections added to its pages (section 6).</summary>
	public Func<OpenHOI3.Content.Windows.IModWiki?>? ModWiki { get; set; }

	/// <summary>The map a page's small maps are framed from (an encirclement's, section 5); none drawn where none is given.</summary>
	public OpenHOI3.Content.Map.CMap? Map { get; set; }

	/// <summary>Whether the game has a record to read: an enhanced game's only.</summary>
	public static bool Available(CGameState state) => CPlaythrough.IsRecording(state);

	/// <summary>
	/// Whether the Wiki is read from the end-of-game screen, where every page is live whatever the rule on its intelligence
	/// (<see cref="CWikiAccess.FullAccess"/>).
	/// </summary>
	public bool EndGame { get; set; }

	/// <summary>
	/// Which day the country played sees each page at under the game's rule on the Wiki's intelligence
	/// (<see cref="CWikiAccess"/>), read from the record as it stands. Reads the game: asked only while no hours run.
	/// </summary>
	public CWikiAccess Access(CGameState state, string player = "", bool endGame = false) =>
		Access(state, Record(state), player, endGame || EndGame);

	/// <summary>The view last made, shared by every page, search and random article until <see cref="CWikiAccess.Answers"/> fails.</summary>
	private CWikiAccess? _access;

	/// <summary>
	/// The view of <paramref name="r"/> for the country played: the one made last where it still answers - the same record,
	/// hour, rule, country and flags - so that what it worked out (a country's day, a page's) is worked out once for every
	/// page and keystroke of a search, not again for each.
	/// </summary>
	private CWikiAccess Access(CGameState state, CWikiRecord r, string player, bool endGame)
	{
		if (_access is { } kept && kept.Answers(state, r, player, endGame))
		{
			return kept;
		}
		return _access = new CWikiAccess(state, r, player, endGame);
	}

	/// <summary>
	/// The record as the pages read it: read again when a page is asked for and the record has grown since; a search
	/// takes what was read last, so typing does not read it again.
	/// </summary>
	private CWikiRecord Record(CGameState state, bool fresh = true)
	{
		if (_record is null || !ReferenceEquals(_record.State, state) || (fresh && _record.Rows != state.Playthrough.Rows))
		{
			CWikiRecord? was = _record;
			_record = new CWikiRecord(state, _words) { Map = Map };
			// What the record read before made, grown with the rows added since rather than made again (section 5).
			if (was is not null && GrowsIndexes)
			{
				try
				{
					_record.GrowFrom(was);
				}
				catch (Exception failed)
				{
					// Grown half way, it is let go whole: the record read afresh makes every index again as it is asked for.
					OpenHOI3.Content.CDiagnostics.Warn($"Wiki: the record's indexes could not be grown, made whole again: {failed.Message}");
					_record = new CWikiRecord(state, _words) { Map = Map };
				}
			}
			// The notes on a campaign's id of before campaigns were grouped by place go to the campaign holding its battle now.
			CWikiFormerCampaigns.MoveNotes(_record);
		}
		return _record;
	}

	/// <summary>
	/// Whether a record read again after it grew takes over and grows the indexes of the one before (<see cref="CWikiRecord.GrowFrom"/>):
	/// on, but for a test or a tool setting pages made so beside pages made from the record read whole.
	/// </summary>
	public bool GrowsIndexes { get; set; } = true;

	/// <summary>The record <see cref="Warm"/> last worked on, how many of its steps are done, and whether all are.</summary>
	private CWikiRecord? _warmed;
	private int _warmSteps;
	private bool _warmDone;

	/// <summary>
	/// Whether the record as it stands has indexes that <see cref="Warm"/> would make before a page asks for them: read
	/// afresh since the record grew, or not all of its steps done. Reads the game: asked only while no hours run.
	/// </summary>
	public bool WarmWanted(CGameState state) => Available(state)
		&& (_record is null || !ReferenceEquals(_record.State, state) || _record.Rows != state.Playthrough.Rows
			|| !ReferenceEquals(_warmed, _record) || !_warmDone);

	/// <summary>
	/// One step of making, before any page asks, what every page made after the record grew would make first
	/// (<c>docs/mechanics/wiki.md</c>, section 5): the record read afresh and its battles worked out; the record book's
	/// commanders, units and countries; the divisions' roads; the stories, a pattern a step; then the categories and the
	/// fallen; then the search's index, which every page asks for its title's namesakes. Run as a page is made - on any
	/// thread, the game held for it and nothing else asking this Wiki meanwhile - a step at a time, so that a page asked
	/// for waits for one step at most. What the pages say is the same made warm or not.
	/// </summary>
	public void Warm(CGameState state)
	{
		CWikiRecord r = Record(state);
		if (!ReferenceEquals(_warmed, r))
		{
			_warmed = r;
			_warmSteps = 0;
			_warmDone = false;
		}
		// Counted done before it runs: a step that throws is not tried again for this record.
		switch (_warmSteps++)
		{
			case 0:
				r.AllBattles();
				return;
			case 1:
				r.Book.Leaders();
				return;
			case 2:
				r.Book.Units();
				return;
			case 3:
				r.Book.Countries();
				return;
			case 4:
				r.DivisionKm();
				return;
			case 5:
				// The stories, one pattern a step, this step again until every one is sifted.
				if (r.Stories.SiftNext())
				{
					_warmSteps--;
				}
				else
				{
					WarmLast(r);
				}
				return;
			case 6:
				// The search's index, which a page asks for the names other pages have too (AddOtherUses).
				SearchIndex(state);
				_warmDone = true;
				return;
			default:
				_warmDone = true;
				return;
		}
	}

	/// <summary><see cref="Warm"/>'s last step: the categories and the fallen.</summary>
	private bool WarmLast(CWikiRecord r)
	{
		Categories(r).Line(Home);
		_ = r.Fallen;
		return true;
	}

	/// <summary>
	/// The page at an address, or null where the address names nothing the record holds. <paramref name="player"/> is the
	/// country played, which the main page names.
	/// </summary>
	public CWikiPage? Page(CGameState state, CWikiAddress address, string player = "")
	{
		CWikiMaking making = Prepare(state, address, player);
		Make(making);
		return Finish(making);
	}

	/// <summary>
	/// Whether a page may be made beside the frame (<see cref="Make"/> on a worker; <c>docs/mechanics/wiki.md</c>, section 5):
	/// every page but the mods' own - their index, a mod window's page and an article - which are made on the frame's
	/// thread, an article's being its Lua's, and all of them small; and so is the talk page of one of them, its title the
	/// mods' (that of an article taken from its entry, never by running it: <see cref="Build"/>). A mod's list of stories
	/// is one too: its stories are gathered by running the mods' Lua where they were not yet (<see cref="ModStories"/>).
	/// </summary>
	public static bool MadeBeside(CWikiAddress address) => !ModsOwn(address) && !(address.Kind == EWikiKind.Talk && CWikiNotes.Subject(address) is { } subject && ModsOwn(subject));

	private static bool ModsOwn(CWikiAddress address) => address.Kind is EWikiKind.Pages or EWikiKind.Page or EWikiKind.Article || ModStories(address);

	/// <summary>A mod's list of stories: the mods' stories gathered first where no page made before gathered them.</summary>
	private static CWikiPage? ModStoriesPage(CWikiRecord r, OpenHOI3.Content.Windows.IModWiki? wiki, string id, string player)
	{
		Stories.CWikiStoryMods.Gather(r, wiki, player);
		return Stories.CWikiStoriesPage.Build(r, id);
	}

	/// <summary>Whether an address is a mod's list of stories, <c>wiki://stories/mod-…</c>.</summary>
	public static bool ModStories(CWikiAddress address) => address.Kind == EWikiKind.Stories && address.Id.StartsWith("mod-", StringComparison.Ordinal);

	/// <summary>
	/// A page's making begun, on the frame's thread: the mods' pages and articles gathered - asking for them may make the
	/// screens' Lua state, which is that thread's. Nothing of the game is read.
	/// </summary>
	public CWikiMaking Prepare(CGameState state, CWikiAddress address, string player = "") =>
		new(state, address, player, ModPages?.Invoke(), ModWiki?.Invoke()) { EndGame = EndGame };

	/// <summary>
	/// The page made, but for what the mods' articles add (<see cref="Finish"/>): on any thread, the game held for it - no
	/// hour running, nothing else reading it - and nothing else asking this Wiki meanwhile, whose record and indexes it
	/// keeps. It runs no Lua and asks no delegate: the mods' lists are those <see cref="Prepare"/> gathered.
	/// </summary>
	public void Make(CWikiMaking making)
	{
		// A preview's text of a page of notes, for this making alone: a page it pulls is made with none (section 8.1).
		string? draft = _draft;
		CWikiAccess? reader = _reader;
		_draft = making.Draft;
		try
		{
			MakeWithDraft(making);
		}
		finally
		{
			_draft = draft;
			_reader = reader;
		}
	}

	/// <summary>The text of a page of notes being previewed, for the making under way (<see cref="CWikiMaking.Draft"/>); null for none.</summary>
	private string? _draft;

	/// <summary>The reader of the making under way, whose fog of war the main page is told by (<see cref="CWikiMainSight"/>); null between makings.</summary>
	private CWikiAccess? _reader;

	/// <summary>
	/// What the main page of <paramref name="r"/> tells the reader of the making under way: item by item under the Wiki's
	/// fog of war (section 10), else all of it.
	/// </summary>
	private CWikiMainSight MainSight(CWikiRecord r) => _reader is { FullAccess: false } reader ? CWikiMainSight.For(r, reader) : CWikiMainSight.Open(r);

	/// <summary>
	/// The record a country page's figures beside the world's are read from, for the reader of the making under way: under
	/// the Wiki's fog of war the record cut at the day every country is known to (<see cref="CWikiAccess.WorldDay"/>) where
	/// that is before the page's own day - the box ranks the country among all the others and names the highest and the
	/// lowest with their figures, which on a live page, or one of a country known better than the rest, were figures of
	/// countries the reader does not know so far (section 10). Else the page's own record, as with the fog off.
	/// </summary>
	private CWikiRecord BesideTheWorld(CWikiRecord r)
	{
		if (_reader is not { FullAccess: false } reader)
		{
			return r;
		}
		int day = r.AsOf is { } hour ? (int)(hour / CGameState.HoursPerDay) : reader.Today;
		int world = reader.WorldDay;
		return world < day ? reader.PastAt(world) : r;
	}

	private void MakeWithDraft(CWikiMaking making)
	{
		// Under a rule on the Wiki's intelligence that restricts the country played, each page at the day it sees it at
		// (section 10); else every page as it stands, or as of the day its address asks for.
		CWikiAccess access = Access(making.State, Record(making.State), making.Player, making.EndGame || EndGame);
		_reader = access;
		if (!access.FullAccess)
		{
			MakeRestricted(making, access);
			return;
		}
		if (making.Address.AsOfDay > 0)
		{
			MakePastGathered(making, making.Address.AsOfDay, 0, anyKind: false);
			return;
		}
		MakeAt(making, making.Address);
	}

	/// <summary><see cref="MakePast"/> with the mods' pages and articles of the making gathered.</summary>
	private void MakePastGathered(CWikiMaking making, int day, int latest, bool anyKind)
	{
		_gathered = (making.Pages, making.Wiki);
		try
		{
			MakePast(making, day, latest, anyKind);
		}
		finally
		{
			_gathered = null;
		}
	}

	/// <summary>
	/// A page for a reader the rule on the Wiki's intelligence restricts (section 10): a live page as it stands, or as of the
	/// day its address asks for; any other at the day the reader sees it at (<see cref="CWikiAccess.ShownDay"/>) - the
	/// page's own revision of that day, made from the record cut there, whatever its kind - under two lines saying it is the
	/// latest revision the reader's intelligence holds, its source and the day it was collected (<see cref="IntelHeader"/>). A
	/// page of a country not live that reads only the present (<see cref="CWikiAccess.PresentOnly"/>) says it is not
	/// shown; a subject the record did not hold yet on the day is no page, its title not given. The page's links to pages
	/// the reader may not open are taken off (<see cref="CWikiAccess.Visible"/>), their words kept.
	/// </summary>
	private void MakeRestricted(CWikiMaking making, CWikiAccess access)
	{
		CGameState state = making.State;
		CWikiAddress address = making.Address;
		CWikiAddress present = address.Present;
		int seen = access.SeenDay(present);
		if (seen == 0)
		{
			if (address.AsOfDay > 0)
			{
				MakePastGathered(making, address.AsOfDay, 0, anyKind: false);
			}
			else
			{
				MakeAt(making, address);
			}
		}
		else if (CWikiAccess.PresentOnly(present.Kind))
		{
			// Its title, a politician's name or a country's, as the page stands; nothing else of it.
			MakeAt(making, present);
			if (making.Page is { } now)
			{
				making.Page = NotShown(access, now, present, seen);
			}
		}
		else
		{
			MakePastGathered(making, access.ShownDay(address), seen, anyKind: true);
			if (making.Page is { NotYet: true })
			{
				making.Page = null;
			}
			else if (making.Page is { } past && access.ShownDay(address) == seen && access.SeenSource(present) is { } source)
			{
				// The latest revision the reader may see: two lines, what it is and where it came from, collected when.
				List<List<CWikiRun>> notes = IntelHeader(source.Source, source.Day);
				past.Hatnotes.InsertRange(0, notes);
				if (NotesInBody)
				{
					notes.ForEach(note => FoldNote(past, note));
				}
			}
		}
		if (making.Page is not { } page)
		{
			return;
		}
		if (page.Address.Kind == EWikiKind.Main)
		{
			CWikiRecord r = Record(state);
			if (!making.Preview && CWikiDiscoveriesPage.MainPageBox(r, access) is { } briefing)
			{
				page.Sections.Insert(Math.Min(page.SplitAt, page.Sections.Count), briefing);
			}
		}
		CWikiRelink.Each(page, link => access.Visible(link) ? link : null);
	}

	/// <summary>
	/// The two lines over a foreign page shown as the latest revision the reader's intelligence holds (section 10): "This is
	/// the latest revision available to our intelligence." and "Source: Espionage [collected: 22 April 1960]". The day it
	/// is of is its revision header's, which every page so shown has, a list's too (<see cref="MakePast"/>).
	/// </summary>
	public List<List<CWikiRun>> IntelHeader(EWikiIntelSource source, int collected) => new()
	{
		CWikiLinks.Plain(_words.Text("WIKI_INTEL_LATEST", "This is the latest revision available to our intelligence.")),
		CWikiLinks.Plain(_words.Text("WIKI_INTEL_SOURCE", "Source: $SOURCE$ [collected: $DATE$]",
			("SOURCE", IntelSourceWord(_words, source)), ("DATE", _words.Date(CDate.FromDayNumber(collected))))),
	};

	/// <summary>The word for where a revision came from: "Espionage", "Time", "War ended", "Annexation", "Surrender", "Diplomacy".</summary>
	public static string IntelSourceWord(CWikiWords w, EWikiIntelSource source) => source switch
	{
		EWikiIntelSource.Espionage => w.Text("WIKI_INTEL_SOURCE_ESPIONAGE", "Espionage"),
		EWikiIntelSource.Time => w.Text("WIKI_INTEL_SOURCE_TIME", "Time"),
		EWikiIntelSource.WarEnded => w.Text("WIKI_INTEL_SOURCE_WAR_ENDED", "War ended"),
		EWikiIntelSource.Annexation => w.Text("WIKI_INTEL_SOURCE_ANNEXATION", "Annexation"),
		EWikiIntelSource.Surrender => w.Text("WIKI_INTEL_SOURCE_SURRENDER", "Surrender"),
		EWikiIntelSource.Diplomacy => w.Text("WIKI_INTEL_SOURCE_DIPLOMACY", "Diplomacy"),
		_ => w.Text("WIKI_INTEL_SOURCE_OWN", "Own"),
	};

	/// <summary>
	/// The page of a country not live to the reader that reads only the present (<see cref="CWikiAccess.PresentOnly"/>): its
	/// title, and a line saying it is not shown and leading to the country's page as the reader knows it.
	/// </summary>
	private CWikiPage NotShown(CWikiAccess access, CWikiPage now, CWikiAddress address, int seen)
	{
		var page = new CWikiPage(address, now.Title) { Kind = now.Kind, Flag = now.Flag };
		string tag = address.Kind == EWikiKind.Oob ? CWikiQuery.Split(address.Id).Id
			: address.Id.IndexOf('-') is > 0 and int dash && address.Kind != EWikiKind.Leaders ? address.Id[..dash] : address.Id;
		tag = tag.Trim().ToUpperInvariant();
		page.Lead.AddRange(_words.Runs("WIKI_INTEL_NOT_SHOWN", "This page tells only how things stand now, and your intelligence holds $COUNTRY$ only as of $DATE$: it is not shown.",
			("COUNTRY", CWikiLinks.Prose(access.Record, tag)),
			("DATE", CWikiLinks.Plain(_words.Date(CDate.FromDayNumber(seen))))));
		return page;
	}

	/// <summary><see cref="Make"/> of a page as it stands, at an address that may be other than the one asked for (section 9).</summary>
	private void MakeAt(CWikiMaking making, CWikiAddress address)
	{
		_gathered = (making.Pages, making.Wiki);
		try
		{
			CGameState state = making.State;
			string player = making.Player;
			CWikiRecord r = Record(state);
			making.Record = r;
			r.Rotation = Rotation;
			CWikiPage? page = Build(state, r, address, player);
			int otherUses = 0;
			// A redirect is the page it leads to, the name it was reached by under its title - where that is a name it had.
			if (address.Redirected() is { } redirect)
			{
				page = Build(state, r, redirect.Target, player);
				string? from = page is null ? null
					: FormerNamesOf(r, page.Address).Contains(redirect.From) ? redirect.From
					: CWikiAddress.IsFormerPage(redirect.From, page.Address) ? FormerPageName(r, page.Address)
					: null;
				if (page is not null && from is not null)
				{
					page.Hatnotes.Insert(0, CWikiHatnotes.Redirected(_words, from));
					otherUses = 1;
				}
				making.Built = redirect.Target;
			}
			if (page is not null)
			{
				// Not in a preview, which shows no hatnote, and would make the search's index again under the mouse.
				if (!making.Preview)
				{
					AddOtherUses(state, page, otherUses, Access(state, r, player, making.EndGame || EndGame));
				}
				// An infobox row with nothing to say - a country the record could not name - is left out, never drawn empty.
				page.Infobox.RemoveAll(row => !row.Band && row.Left is null && (row.Value is null || row.Value.All(run =>
					string.IsNullOrWhiteSpace(run.Text) && string.IsNullOrEmpty(run.Flag))));
				page.Categories.AddRange(Categories(r).Line(page.Address));
				if (page.Address.Kind == EWikiKind.Main)
				{
					CWikiNotes.AddMainBox(r, page);
				}
				CWikiTrivia.Tidy(page);
				// A preview shows none of the stories told on the page: none sifted for it.
				if (!making.Preview)
				{
					Stories.CWikiStoryBoxes.AddTo(r, page);
				}
				page.Squares = page.Address.Kind == EWikiKind.War && int.TryParse(page.Address.Id, out int war) ? CWikiWarSquares.Text(r, war, player) : null;
				if (NotesInBody)
				{
					Fold(page);
				}
			}
			making.Page = page;
		}
		finally
		{
			_gathered = null;
		}
	}

	/// <summary>
	/// The page made finished, on the frame's thread, once the reading is collected and the game is no longer held: what
	/// the mods' articles add to the Wiki's own pages, after the page's own sections - their Lua is that thread's - and the
	/// mods' box on the main page. Neither touches what <see cref="Make"/> did after building, so the page is what it
	/// would be made in one step - but of the game as it stands when finished: between machines, orders the host gave may
	/// have run between the two, and the mods' part then reads the game after them.
	/// </summary>
	public CWikiPage? Finish(CWikiMaking making)
	{
		CWikiPage? page = FinishMods(making);
		// What the window is handed, read as it is drawn: in a Chinese game a name held as its bytes read as its characters,
		// once, before anything lays the page out or looks through its text.
		if (page is not null && _words.Reads)
		{
			CWikiReading.Read(page, _words.Read);
		}
		return page;
	}

	/// <summary><see cref="Finish"/>'s part of the mods' articles.</summary>
	private CWikiPage? FinishMods(CWikiMaking making)
	{
		CWikiPage? page = making.Page;
		if (page is null || making.Record is not { } r)
		{
			return page;
		}
		CWikiAddress address = making.Built;
		// A past page has nothing of the mods' articles, which read the game as it stands.
		if (r.Past)
		{
			return page;
		}
		if (address.Kind is not (EWikiKind.Pages or EWikiKind.Page or EWikiKind.Article or EWikiKind.Search))
		{
			CWikiModPages.Extend(r, making.Wiki, page, making.Player);
		}
		if (address.Kind == EWikiKind.Main)
		{
			CWikiMainPage.AddModBox(r, page, making.Pages, making.Wiki);
		}
		if (!making.Preview)
		{
			Stories.CWikiStoryMods.Finish(r, making.Wiki, page, making.Player);
		}
		return page;
	}

	/// <summary>The mods' pages and articles a page being made was given (<see cref="Make"/>); null between makings.</summary>
	private (OpenHOI3.Content.Windows.IModPages? Pages, OpenHOI3.Content.Windows.IModWiki? Wiki)? _gathered;

	/// <summary>The mods' pages and articles: those gathered for the page being made, else asked for now.</summary>
	private (OpenHOI3.Content.Windows.IModPages? Pages, OpenHOI3.Content.Windows.IModWiki? Wiki) Mods() =>
		_gathered ?? (ModPages?.Invoke(), ModWiki?.Invoke());

	/// <summary>
	/// Whether a page's hatnotes are written into its <c>From</c> as well, a line each, for a window that does not draw
	/// <see cref="CWikiPage.Hatnotes"/> itself; false once it does. Its categories are only ever in
	/// <see cref="CWikiPage.Categories"/>, for the window to draw at its foot.
	/// </summary>
	public const bool NotesInBody = true;

	private static void Fold(CWikiPage page)
	{
		foreach (List<CWikiRun> note in page.Hatnotes)
		{
			FoldNote(page, note);
		}
	}

	/// <summary>A hatnote written into a page's <c>From</c> as a line of its own: after a line break only where a line stands before it.</summary>
	private static void FoldNote(CWikiPage page, List<CWikiRun> note)
	{
		if (page.From.Count > 0)
		{
			page.From.Add(CWikiRun.Plain("\n"));
		}
		page.From.AddRange(note);
	}

	private CWikiCategories? _categories;

	/// <summary>The categories and lists of the record as last read: made again with it.</summary>
	private CWikiCategories Categories(CWikiRecord r)
	{
		if (r.Past)
		{
			// Each past record kept has its own: a comparison's two days are read in turn, page after page.
			_pastCategories.RemoveAll(c => !ReferenceEquals(c.Record, r) && !_past.Any(p => ReferenceEquals(p, c.Record)) && !ReferenceEquals(c.Record, _worldPast));
			if (_pastCategories.FirstOrDefault(c => ReferenceEquals(c.Record, r)) is not { } kept)
			{
				_pastCategories.Add(kept = new CWikiCategories(r));
			}
			return kept;
		}
		if (_categories is null || !ReferenceEquals(_categories.Record, r))
		{
			_categories = new CWikiCategories(r);
		}
		return _categories;
	}

	/// <summary>The names a page had that it has no more, which reach it as redirects: a unit's former names, a battle's earlier titles.</summary>
	private static List<string> FormerNamesOf(CWikiRecord r, CWikiAddress page)
	{
		int.TryParse(page.Id, out int id);
		return page.Kind switch
		{
			EWikiKind.Unit => r.FormerNames(id),
			EWikiKind.Battle when r.IsEngagement(id) => r.BattleFormerNames(id).ToList(),
			_ => new List<string>(),
		};
	}

	/// <summary>
	/// The title the page of a kind made no more had, where its story is told by <paramref name="page"/> now: a siege's,
	/// by its pocket's page; null where the record holds none.
	/// </summary>
	private static string? FormerPageName(CWikiRecord r, CWikiAddress page)
	{
		if (page.Kind != EWikiKind.Pocket || !int.TryParse(page.Id, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int pocket))
		{
			return null;
		}
		List<CWikiSieges.CSiege> sieges = CWikiSieges.Sieges(r);
		return sieges.FirstOrDefault(s => s.Pocket == pocket) is { } siege ? CWikiSieges.Title(r, siege, sieges) : null;
	}

	/// <summary>The page at an address as its kind builds it, without what every page has added after.</summary>
	private CWikiPage? Build(CGameState state, CWikiRecord r, CWikiAddress address, string player)
	{
		bool number = int.TryParse(address.Id, out int id);
		(var pages, var wiki) = Mods();
		return address.Kind switch
		{
			EWikiKind.War when number => CWikiWarPage.Build(r, id),
			EWikiKind.Battle when number => CWikiBattlePage.Build(r, id),
			EWikiKind.Leader when number => CWikiLeaderPage.Build(r, id),
			EWikiKind.Unit when number => CWikiUnitPage.Build(r, id),
			EWikiKind.Country => CWikiCountryPage.Build(r, address.Id.ToUpperInvariant(), BesideTheWorld(r)),
			EWikiKind.Main => CWikiMainPage.Build(r, player, MainSight(r)),
			// A campaign's id of before campaigns were grouped by place whose battle no listed campaign holds now: its war's page.
			EWikiKind.Campaign when number => CWikiCampaignPage.Build(r, id) ?? (CWikiFormerCampaigns.WarOf(r, id) is > 0 and int war ? CWikiWarPage.Build(r, war) : null),
			EWikiKind.Battles => CWikiBattlesPage.Build(r, address.Id),
			EWikiKind.Province when number => CWikiProvincePage.Build(r, id),
			EWikiKind.Ship when number => CWikiShipPage.Build(r, id),
			EWikiKind.Pocket when number => CWikiPocketPage.Build(r, id),
			EWikiKind.Minister => CWikiMinisterPage.Build(r, address.Id),
			EWikiKind.Countries => CWikiCountriesPage.Build(r, player),
			EWikiKind.Pages => CWikiModPages.Index(r, pages, wiki, address.Id),
			EWikiKind.Page => CWikiModPages.Page(r, pages, address.Id),
			EWikiKind.Article => CWikiModPages.Article(r, wiki, address.Id, player),
			EWikiKind.Search => SearchPage(state, r, address.Id, player),
			// Its filters are its query's, read as written: a name searched for keeps its case (CWikiOobFilter).
			EWikiKind.Oob => CWikiOobPage.Build(r, address.Id),
			EWikiKind.Leaders => CWikiLeadersPage.Build(r, address.Id.ToUpperInvariant()),
			EWikiKind.Disambiguation => CWikiDisambiguationPage.Build(r, address.Id, Namesakes(state, address.Id, player), _bare?.GetValueOrDefault(Collapsed(Fold(address.Id))).Name,
				entry => SeenFrom(r, entry) ?? r),
			EWikiKind.Category when string.Equals(address.Id, CWikiNotes.CategoryKey, StringComparison.OrdinalIgnoreCase) => CWikiNotes.CategoryPage(r),
			EWikiKind.Category when CWikiNotes.PlayerCategoryName(address) is { } yours => CWikiNotes.PlayerCategoryPage(r, yours),
			EWikiKind.Category => CWikiCategoryPage.Build(Categories(r), address.Id),
			EWikiKind.List => CWikiSeaAirLists.Build(r, address.Id) ?? CWikiListPage.Build(Categories(r), address.Id),
			EWikiKind.Lists => CWikiModPage.AddToIndex(r, CWikiListPage.Index(Categories(r)), LaidMods),
			EWikiKind.Year => CWikiYearPage.Build(Categories(r), address.Id),
			EWikiKind.Trait => CWikiTraitPage.Build(r, address.Id),
			EWikiKind.Traits => CWikiTraitsPage.Build(r),
			EWikiKind.Event => CWikiEventPage.Build(r, address.Id),
			EWikiKind.Decision => CWikiDecisionPage.Build(r, address.Id),
			EWikiKind.Decisions when address.Id.Length == 0 => CWikiDecisionPage.BuildList(r),
			EWikiKind.Discoveries when address.Id.Length == 0 => CWikiDiscoveriesPage.Build(r, Access(state, Record(state), player, EndGame)),
			EWikiKind.Note => CWikiNotes.ArticlePage(r, address.Id, TextSource(state, player, 0), _draft),
			EWikiKind.Talk => CWikiNotes.TalkPage(r, address, subject => TalkTitle(state, r, subject, player), TextSource(state, player, 0), _draft),
			EWikiKind.Memorial => CWikiMemorialPage.Build(r, address.Id.ToUpperInvariant()),
			EWikiKind.Wall when number => CWikiWallPage.Build(r, id),
			EWikiKind.Shipwrecks => CWikiShipwrecksPage.Build(r, address.Id),
			EWikiKind.Records => CWikiRecordsPage.Build(r, address.Id),
			EWikiKind.Versus => CWikiVersusPage.Build(r, address.Id),
			EWikiKind.Office => CWikiOfficePage.Build(r, address.Id),
			EWikiKind.Cabinet => CWikiCabinetPage.Build(r, address.Id),
			EWikiKind.Topic => CWikiTopics.Build(r, address.Id),
			EWikiKind.Mod => CWikiModPage.Build(r, address.Id, LaidMods),
			EWikiKind.Special when address.Id.Length == 0 => CWikiSpecialPage.Build(r, EngineFacts, LaidMods),
			EWikiKind.Paper => Paper.CWikiPaperPage.Build(r, address.Id, MainSight(r)),
			EWikiKind.Day => CWikiDayPage.Build(r, address.Id),
			EWikiKind.Story => Stories.CWikiStoryPage.Build(r, address.Id),
			// A mod's list: its stories gathered first, on the frame's thread (MadeBeside), where no page made before did.
			EWikiKind.Stories when ModStories(address) => ModStoriesPage(r, wiki, address.Id, player),
			EWikiKind.Stories => Stories.CWikiStoriesPage.Build(r, address.Id),
			// A page of notes' revisions, one revision, two compared (section 8.1); every other page's history by months (section 9).
			EWikiKind.History when CWikiNoteHistory.Revision(address.Id) is { } revision => NoteRevision(state, r, revision.Page, revision.Number, player),
			EWikiKind.History when CWikiNoteHistory.Notes(address.Id) is { } notes => CWikiNoteHistory.HistoryPage(_words, state.Notes, notes, state.Date),
			EWikiKind.History => CWikiHistoryPage.Build(r, address.Id, subject => Build(state, r, subject, player)?.Title),
			EWikiKind.Compare when CWikiNoteHistory.Compared(address.Id) is { } compared => NoteCompare(state, r, address, compared, player),
			EWikiKind.Compare => ComparePage(state, address, player),
			_ => null,
		};
	}

	/// <summary>The title of the page a talk page is of: a mod's article's from its entry, its Lua not run for it - Make runs none.</summary>
	/// <remarks>
	/// Under the Wiki's fog of war the subject's title as the reader sees its page - of its day - and none for a page the
	/// reader has not got: a talk page is the reader's own and live, and took its subject's title of today, so that
	/// <c>wiki://talk/war/9</c> named a war the reader had no page of, and told that it was there.
	/// </remarks>
	private string? TalkTitle(CGameState state, CWikiRecord r, CWikiAddress subject, string player) => subject.Kind == EWikiKind.Article
		? CWikiModPages.ArticleTitle(_words, Mods().Wiki, subject.Id)
		: SeenFrom(r, subject) is { } seen ? Build(state, seen, subject, player)?.Title : null;

	/// <summary>
	/// What a page of the player's notes reads its markup with (section 8.1): the pages its templates pull, made here as any
	/// page is, as of their day; the record of a day; the player's articles. <paramref name="day"/> is the day it is read as
	/// of where a template gives none - an old revision's - 0 for as it stands.
	/// </summary>
	private CWikiTextSource TextSource(CGameState state, string player, int day)
	{
		// The reader of the making under way: under the Wiki's fog of war a figure and a link's name are read no later
		// than the day the reader sees their subject's page at, and none of a page it has not got (section 10).
		CWikiAccess? reader = _reader is { FullAccess: false } restricted ? restricted : null;
		return new CWikiTextSource(_words, state.Notes, state.Date.DayNumber)
		{
			Day = day,
			Page = address => Pulled(state, address, player),
			Record = d => d > 0 && d < state.Date.DayNumber ? PastRecord(state, CWikiAsOf.Hour(d)) : Record(state),
			Seen = reader is null ? null : address => reader.Visible(address) ? reader.ShownDay(address.Present) : -1,
		};
	}

	/// <summary>
	/// The record a page is described from beside others - a disambiguation's entry, a talk page's title - for the reader of
	/// the making under way: under the Wiki's fog of war the record cut at the day the reader sees that page at, so that
	/// what is said of it is what its own page says; null where the reader has no page of it. Else <paramref name="r"/>.
	/// </summary>
	private CWikiRecord? SeenFrom(CWikiRecord r, CWikiAddress address)
	{
		if (_reader is not { FullAccess: false } reader)
		{
			return r;
		}
		if (!reader.Visible(address))
		{
			return null;
		}
		int day = reader.ShownDay(address.Present);
		return day > 0 && day < reader.Today ? reader.PastAt(day) : r;
	}

	/// <summary>A page a template pulls, made whole as a preview's is - no stories sifted for it - the mods' lists kept for the page being made.</summary>
	private CWikiPage? Pulled(CGameState state, CWikiAddress address, string player)
	{
		var saved = _gathered;
		try
		{
			var making = new CWikiMaking(state, address, player, saved?.Pages, saved?.Wiki) { Preview = true };
			Make(making);
			return making.Page;
		}
		finally
		{
			_gathered = saved;
		}
	}

	/// <summary>
	/// A revision of a page of notes as it read (section 8.1): its text made into the page, its templates as of the day it
	/// was saved where that is before today. Null where the page or the revision is not kept.
	/// </summary>
	private CWikiPage? NoteRevision(CGameState state, CWikiRecord r, CWikiAddress notes, int number, string player)
	{
		if (CWikiNoteHistory.KeyOf(notes) is not { } key || state.Notes.Get(key) is not { } note
			|| state.Notes.Revisions(key) is not { Count: > 0 } revisions || revisions.FirstOrDefault(x => x.Number == number) is not { } revision)
		{
			return null;
		}
		CWikiTextSource source = TextSource(state, player, revision.Day < state.Date.DayNumber ? revision.Day : 0);
		CWikiPage? made = note.Article ? CWikiNotes.ArticlePage(r, note.Title, source, revision.Text)
			: CWikiNotes.TalkPage(r, notes, subject => TalkTitle(state, r, subject, player), source, revision.Text);
		return made is null ? null : CWikiNoteHistory.Revised(_words, made, notes, revision, revisions[^1]);
	}

	/// <summary>Two revisions of a page of notes set side by side, line by line, as two days of a page are (section 9).</summary>
	private CWikiPage? NoteCompare(CGameState state, CWikiRecord r, CWikiAddress self, (int From, int To, CWikiAddress Page) compared, string player)
	{
		if (CWikiNoteHistory.KeyOf(compared.Page) is not { } key)
		{
			return null;
		}
		var revisions = state.Notes.Revisions(key);
		if (revisions.FirstOrDefault(x => x.Number == compared.From) is not { } from || revisions.FirstOrDefault(x => x.Number == compared.To) is not { } to
			|| NoteRevision(state, r, compared.Page, from.Number, player) is not { } before || NoteRevision(state, r, compared.Page, to.Number, player) is not { } after)
		{
			return null;
		}
		return CWikiComparePage.Build(_words, self, before, after, from.Day, to.Day, state.Date, CWikiNoteHistory.Label(_words, from), CWikiNoteHistory.Label(_words, to));
	}

	/// <summary>
	/// The pages named a text exactly, accents and case aside, best first - one reached by a former name as the page it
	/// leads to, each page once: what a disambiguation page lists.
	/// </summary>
	private List<(CWikiAddress Address, string Name, string Kind, string Heading)> Namesakes(CGameState state, string text, string player)
	{
		CWikiRecord r = Record(state, fresh: false);
		var namesakes = new List<(CWikiAddress Address, string Name, string Kind, string Heading)>();
		foreach (var f in Find(state, text, player).Where(f => f.Score >= Exact && f.Address.Kind != EWikiKind.Disambiguation))
		{
			if (f.Address.Redirected() is { } redirect)
			{
				int.TryParse(redirect.Target.Id, out int id);
				namesakes.Add(redirect.Target.Kind == EWikiKind.Battle
					? (redirect.Target, r.BattleName(id), _words.Text("WIKI_SEARCH_BATTLE", "Battle"), _words.Text("WIKI_SEARCH_BATTLES", "Battles"))
					: (redirect.Target, r.UnitName(id), _words.Text("WIKI_SEARCH_UNIT", "Unit"), _words.Text("WIKI_SEARCH_UNITS", "Units")));
			}
			else
			{
				namesakes.Add((f.Address, f.Name, f.Kind, f.Heading));
			}
		}
		// The battles a bare name tells apart by their years (Find), in the order they began.
		if (_bare?.GetValueOrDefault(Collapsed(Fold(text))).Pages is { } bare)
		{
			CWikiAccess access = Access(state, r, player, EndGame);
			foreach (CWikiAddress page in bare.Where(access.Visible))
			{
				namesakes.Add((page, r.BattleName(int.Parse(page.Id, System.Globalization.CultureInfo.InvariantCulture)), _words.Text("WIKI_SEARCH_BATTLE", "Battle"),
					_words.Text("WIKI_SEARCH_BATTLES", "Battles")));
			}
		}
		return namesakes.DistinctBy(n => n.Address).ToList();
	}

	/// <summary>The score a name typed whole adds: a name scoring this or more is the text exactly.</summary>
	private const int Exact = 100;

	/// <summary>The page the window opens on: the main page.</summary>
	public static CWikiAddress Home => CWikiAddress.Main;

	/// <summary>
	/// Pages whose names hold every word typed, best first - accents and case aside, so "lodz" finds Łódź: wars,
	/// campaigns, countries, battles, leaders, provinces, units and ships the record holds; at most <paramref name="most"/>.
	/// A name that is the text typed comes first, and one that begins with the first word before one that only holds it.
	/// </summary>
	public List<(CWikiAddress Address, string Name, string Kind)> Search(CGameState state, string text, int most = 20, string player = "") =>
		Find(state, text, player).Take(most).Select(f => (f.Address, _words.Read(f.Name), _words.Read(f.Detail.Length > 0 ? f.Kind + ", " + f.Detail : f.Kind))).ToList();

	/// <summary>
	/// A text folded for search (<see cref="Fold"/>), read first as it is drawn: in a Chinese game a name held as its bytes
	/// is found by its characters typed, and what is typed - characters already - is left as it is.
	/// </summary>
	private string Folded(string text) => Fold(_words.Read(text));

	/// <summary>
	/// A text folded for search: lower case, without accents, and Ł, Ø, ß and the like as their plain letters. A name of
	/// the game's is first read as it is drawn (<see cref="CWindows1252.ToDisplay"/>), so the š of "Ustaška", held as
	/// its byte, is found by "ustaska" and by "ustaška".
	/// </summary>
	public static string Fold(string text)
	{
		string shown = CWindows1252.ToDisplay(text);
		// Plain ASCII - most names - has no accent to take off and no letter to spell out: lower case is all its folding.
		// Folded a character at a time, each made a string, the search's index of a long BlackICE game allocated some
		// hundreds of megabytes (wiki.md, section 5).
		if (System.Text.Ascii.IsValid(shown))
		{
			return shown.ToLowerInvariant();
		}
		var plain = new System.Text.StringBuilder(shown.Length);
		foreach (char c in shown.ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD))
		{
			if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.NonSpacingMark)
			{
				continue;
			}
			switch (c)
			{
				case 'ł': plain.Append('l'); break;
				case 'ø': plain.Append('o'); break;
				case 'ß': plain.Append("ss"); break;
				case 'æ': plain.Append("ae"); break;
				case 'œ': plain.Append("oe"); break;
				case 'đ': plain.Append('d'); break;
				case 'ı': plain.Append('i'); break;
				default: plain.Append(c); break;
			}
		}
		return plain.ToString();
	}

	/// <summary>
	/// Every page found for a text, best first (<see cref="Search"/>): its address and name; its kind, singular for a
	/// line of the address box's list and plural for a section of the results page; what tells it from its namesakes
	/// (a battle's year, a commander's country) and that column's heading; its kind's weight, and its score.
	/// </summary>
	private List<(CWikiAddress Address, string Name, string Kind, string Detail, string Heading, string DetailHeading, int Weight, int Score)> Find(CGameState state, string text, string player = "")
	{
		string[] words = Folded(text).Split(' ', StringSplitOptions.RemoveEmptyEntries);
		var found = new List<(CWikiAddress Address, string Name, string Kind, string Detail, string Heading, string DetailHeading, int Weight, int Score)>();
		if (words.Length == 0 || text.Trim().Length < 2)
		{
			return found;
		}
		string whole = string.Join(' ', words);
		CWikiWords w = _words;
		// The record after the index: the one it was made from, where making it read the record again.
		var index = SearchIndex(state);
		CWikiRecord r = Record(state, fresh: false);
		// Under a rule on the Wiki's intelligence, only the pages the reader may open, and a category's members as the
		// category's page shows them, of the day every country is known to (section 10).
		CWikiAccess access = Access(state, r, player, EndGame);
		CWikiCategories categories = access.FullAccess || access.WorldDay >= access.Today ? Categories(r)
			: Categories(PastRecord(state, CWikiAsOf.Hour(access.WorldDay), world: true));
		void Consider(CWikiAddress address, string name, string folded, string kind, string heading, int weight, string detail, string detailHeading)
		{
			if (words.All(folded.Contains) && access.Visible(address))
			{
				// The name typed whole comes before any that only holds it: "Berlin" the province before the battles of Berlin.
				bool exact = string.Join(' ', folded.Split(' ', StringSplitOptions.RemoveEmptyEntries)) == whole;
				found.Add((address, name, kind, detail, heading, detailHeading, weight,
					weight * 10 + (folded.StartsWith(words[0], StringComparison.Ordinal) ? 5 : 0) + (exact ? Exact : 0)));
			}
		}
		foreach (var e in index)
		{
			if (e.Weight == ModPagesHere)
			{
				(var pages, var wiki) = Mods();
				foreach (var group in CWikiModPages.Groups(w, pages, wiki))
				{
					foreach ((string title, CWikiAddress address) in group.Items)
					{
						Consider(address, title, Folded(title), w.Text("WIKI_SEARCH_MOD_PAGE", "Mod page"), w.Text("WIKI_MOD_PAGES", "Mods' pages"), 6, "", "");
					}
				}
			}
			else if (e.Weight == CategoryHere)
			{
				// Its key in the detail until it matches: then its members, counted.
				if (words.All(e.Folded.Contains) && categories.Members(e.Detail) is { Count: > 0 } members)
				{
					Consider(e.Address, e.Name, e.Folded, e.Kind, e.Heading, 2, w.Counted(members.Count, "WIKI_N_PAGES", "page", "pages"), e.DetailHeading);
				}
			}
			// The units and ships, the most numerous, are asked no further once two thousand pages are found.
			else if (!e.Capped || found.Count < 2000)
			{
				Consider(e.Address, e.Name, e.Folded, e.Kind, e.Heading, e.Weight, e.Detail, e.DetailHeading);
			}
		}

		// The player's notes by their text (section 8.1), after the pages whose names hold the words: a talk by its text alone.
		foreach (CPlayerNote note in state.Notes.All())
		{
			CWikiAddress at = CWikiNotes.AddressOf(note);
			if (words.All(Fold(note.Text).Contains) && !found.Any(f => f.Address == at))
			{
				found.Add((at, note.Article ? note.Title : w.Text("WIKI_TALK_TITLE", "Talk:$TITLE$", ("TITLE", note.Title)),
					w.Text("WIKI_SEARCH_IN_NOTES", "Your notes, in the text"), w.ShortDate((long)note.Day * CGameState.HoursPerDay),
					w.Text("WIKI_SEARCH_IN_NOTES", "Your notes, in the text"), w.Text("WIKI_COL_WRITTEN", "Last written"), 1, 10));
			}
		}

		// A name several pages have exactly leads first to the page that tells them apart - and so does a battle's bare name,
		// "Battle of Kharkov", where the battles of that name at its place are told apart by their years.
		var exactly = found.Where(f => f.Score >= Exact).ToList();
		List<CWikiAddress> bare = _bare?.GetValueOrDefault(whole).Pages ?? new List<CWikiAddress>();
		int named = exactly.Count + bare.Count(page => access.Visible(page) && !exactly.Any(f => (f.Address.Redirected()?.Target ?? f.Address) == page));
		if (named > 1)
		{
			string name = exactly.Count > 0 ? exactly.OrderByDescending(f => f.Score).ThenBy(f => f.Name.Length).First().Name : _bare![whole].Name;
			found.Add((new CWikiAddress(EWikiKind.Disambiguation, name), name, w.Text("WIKI_SEARCH_DISAMBIGUATION", "Disambiguation"),
				w.Counted(named, "WIKI_N_PAGES", "page", "pages"), w.Text("WIKI_SEARCH_DISAMBIGUATIONS", "Disambiguation"), "", 9, int.MaxValue));
		}
		return found.OrderByDescending(f => f.Score).ThenBy(f => f.Name.Length).ToList();
	}

	/// <summary>
	/// What a search looks through, each page's name folded once (<see cref="Fold"/>), in the order the search asks them:
	/// made once for the record, the game's wars, governments and commanders and the tables of units, encirclements and
	/// governments as they stand (<see cref="Live"/>, <see cref="Grown"/>), and not again as each letter is typed, which
	/// took a BlackICE game of 1942 a tenth to a third of a second a letter and stuttered the window. The mods' pages
	/// are marked by their place alone (<see cref="ModPagesHere"/>), and a category's members counted only when it matches.
	/// </summary>
	private List<(CWikiAddress Address, string Name, string Folded, string Kind, string Detail, string Heading, string DetailHeading, int Weight, bool Capped)> SearchIndex(CGameState state, bool refresh = false)
	{
		// The record the last page read, and what the game holds now that a page of the search names without a row of the
		// record: its wars, governments, commanders and which countries have units, which a command changes at once while
		// the game is paused.
		CWikiRecord r = Record(state, fresh: false);
		long live = Live(state), grown = Grown(state);
		if (_index is not null && ReferenceEquals(_indexRecord, r) && _indexLive == live && (!refresh || _indexGrown == grown))
		{
			return _index;
		}
		// Made again - as the box is clicked into where those tables have grown, or as a letter is typed where a war, a
		// government or a commander has changed - always from the record as it stands, read again as a page reads it, so
		// that the growth it is kept for is that of the record it was made from: a unit, ship, encirclement, government
		// member or name told since the last page was built is found (the maintainer's). Not on that growth as each letter
		// is typed: in BlackICE the AI raises units of nothing every hour, and the index made again after every hour stalled
		// the frame by most of a second a letter while the clock ran.
		r = Record(state);
		// The index made before, whose names are mostly this one's in the same order: a name's folding taken from it where
		// it is the same name, a few places on at most, rather than folded again.
		var before = _index;
		int at = 0;
		string FoldedAgain(string name)
		{
			if (before is not null)
			{
				for (int j = at; j < before.Count && j < at + 8; j++)
				{
					if (string.Equals(before[j].Name, name, StringComparison.Ordinal))
					{
						at = j + 1;
						return before[j].Folded;
					}
				}
			}
			return Folded(name);
		}
		var index = new List<(CWikiAddress Address, string Name, string Folded, string Kind, string Detail, string Heading, string DetailHeading, int Weight, bool Capped)>(
			before?.Count + 1024 ?? 0);
		CWikiWords w = _words;
		string countryHeading = w.Text("WIKI_COL_COUNTRY", "Country");
		void Add(CWikiAddress address, string name, string kind, string heading, int weight, string detail = "", string detailHeading = "", bool capped = false) =>
			index.Add((address, name, FoldedAgain(name), kind, detail, heading, detailHeading, weight, capped));
		for (int war = 1; war <= state.Wars.Count; war++)
		{
			Add(new CWikiAddress(EWikiKind.War, war.ToString()), r.WarName(war), w.Text("WIKI_SEARCH_WAR", "War"), w.Text("WIKI_SEARCH_WARS", "Wars"), 7);
			foreach (var c in r.AllCampaigns(war))
			{
				Add(new CWikiAddress(EWikiKind.Campaign, c.Id.ToString()), c.Display, w.Text("WIKI_SEARCH_CAMPAIGN", "Campaign"), w.Text("WIKI_SEARCH_CAMPAIGNS", "Campaigns"), 6);
			}
		}
		foreach (var country in state.Countries)
		{
			Add(new CWikiAddress(EWikiKind.Country, country.Tag.Value), r.Country(country.Tag.Value), w.Text("WIKI_SEARCH_COUNTRY", "Country"),
				w.Text("WIKI_SEARCH_COUNTRIES", "Countries"), 5);
		}
		// A country's order of battle, while it has units: "order of battle of germany".
		foreach (var country in state.Countries.Where(c => c.Units.Count > 0))
		{
			Add(CWikiOobPage.Address(country.Tag.Value), CWikiOobPage.Title(r, country.Tag.Value), w.Text("WIKI_SEARCH_OOB", "Order of battle"),
				w.Text("WIKI_SEARCH_OOBS", "Orders of battle"), 5);
		}
		// A country's commanders, while it has any: "commanders of germany".
		foreach (string tag in state.Leaders.Values.Select(l => l.Country?.Value).OfType<string>().Distinct())
		{
			Add(CWikiLeadersPage.Address(tag), CWikiLeadersPage.Title(r, tag), w.Text("WIKI_SEARCH_LEADERS", "List of commanders"),
				w.Text("WIKI_SEARCH_LEADER_LISTS", "Lists of commanders"), 5);
		}
		foreach (int battle in r.AllBattles())
		{
			Add(new CWikiAddress(EWikiKind.Battle, battle.ToString()), r.BattleName(battle), w.Text("WIKI_SEARCH_BATTLE", "Battle"), w.Text("WIKI_SEARCH_BATTLES", "Battles"), 4,
				CWikiRecord.DateOf(r.Eng(battle).Start).Year.ToString(), w.Text("WIKI_COL_YEAR", "Year"));
		}
		foreach (var leader in state.Leaders.Values)
		{
			Add(new CWikiAddress(EWikiKind.Leader, leader.Id.ToString()), leader.Name, w.Text("WIKI_SEARCH_LEADER", "Commander"), w.Text("WIKI_SEARCH_LEADERS", "Commanders"), 3,
				leader.Country is { } t ? r.Country(t.Value) : "", countryHeading);
		}
		// The members of governments the record names or that sit now: not every name a country's file declares.
		CPlaythroughTable taken = r.T("minister");
		var named = new HashSet<(string, int)>();
		for (int row = 0; row < taken.Count; row++)
		{
			named.Add((r.Text(taken[row, CWikiRecord.C(taken, "country")]), taken[row, CWikiRecord.C(taken, "minister")]));
		}
		foreach (var country in state.Countries)
		{
			foreach (var minister in country.Government.Values)
			{
				named.Add((country.Tag.Value, minister.Id));
			}
		}
		foreach ((string tag, int id) in named)
		{
			if (state.Country(new OpenHOI3.Sim.Countries.CCountryTag(tag))?.Ministers.TryGetValue(id, out var minister) == true)
			{
				Add(CWikiMinisterPage.Address(tag, id), minister!.Name, w.Text("WIKI_SEARCH_MINISTER", "Politician"), w.Text("WIKI_SEARCH_MINISTERS", "Politicians"), 3,
					r.Country(tag), countryHeading);
			}
		}
		// The commanders' traits by the game's names, and their index.
		string servicesHeading = w.Text("WIKI_COL_SERVICES", "Services");
		foreach (var trait in state.Traits.DistinctBy(t => t.Key))
		{
			Add(CWikiTraitPage.Address(trait.Key), w.TraitName(trait.Key), w.Text("WIKI_SEARCH_TRAIT", "Trait"), w.Text("WIKI_SEARCH_TRAITS", "Traits"), 4,
				CWikiWords.Capital(string.Join(", ", CWikiTraitPage.Services(w, trait))), servicesHeading);
		}
		Add(CWikiTraitsPage.Address, CWikiTraitsPage.Title(w), w.Text("WIKI_SEARCH_LIST", "List"), w.Text("WIKI_SEARCH_LISTS", "Lists"), 6);
		Add(CWikiCountriesPage.Address, CWikiCountriesPage.Title(w), w.Text("WIKI_SEARCH_LIST", "List"), w.Text("WIKI_SEARCH_LISTS", "Lists"), 6);
		// The record book and its years' pages, as lists.
		Add(CWikiRecordsPage.Address(""), CWikiRecordsPage.IndexTitle(w), w.Text("WIKI_SEARCH_LIST", "List"), w.Text("WIKI_SEARCH_LISTS", "Lists"), 6);
		for (int year = CWikiYearPage.Years(r).First; year <= CWikiYearPage.Years(r).Last; year++)
		{
			Add(CWikiRecordsPage.Address(year.ToString(System.Globalization.CultureInfo.InvariantCulture)), CWikiRecordsPage.YearTitle(w, year),
				w.Text("WIKI_SEARCH_LIST", "List"), w.Text("WIKI_SEARCH_LISTS", "Lists"), 6);
		}
		// The events that have a page, by their titles, with the year each first fired.
		foreach ((int id, var fired) in r.EventFirings())
		{
			if (CWikiEventPage.HasPage(r, id))
			{
				Add(CWikiEventPage.Address(id), CWikiEventPage.Name(r, id), w.Text("WIKI_SEARCH_EVENT", "Event"), w.Text("WIKI_SEARCH_EVENTS", "Events"), 3,
					CWikiRecord.DateOf(fired[0].Hour).Year.ToString(), w.Text("WIKI_COL_YEAR", "Year"));
			}
		}
		// The decisions that have a page, by their titles, with the year each was first taken.
		foreach ((string name, var takings) in CWikiDecisionPage.Paged(r))
		{
			Add(CWikiDecisionPage.Address(name), CWikiDecisionPage.Name(r, name), w.Text("WIKI_SEARCH_DECISION", "Decision"), w.Text("WIKI_SEARCH_DECISIONS", "Decisions"), 3,
				CWikiRecord.DateOf(takings[0].Hour).Year.ToString(), w.Text("WIKI_COL_YEAR", "Year"));
		}
		// The offices, cabinets, topics and mods laid over the install.
		foreach (var e in CWikiPoliticsSearch.Entries(r, LaidMods))
		{
			Add(e.Address, e.Name, e.Kind, e.Heading, e.Weight, e.Detail, e.DetailHeading);
		}
		// The mods' pages, which come and go with the mods' windows: asked as the search is, at this place in the order.
		Add(CWikiAddress.Main, "", "", "", ModPagesHere);
		for (int province = 1; province < state.Provinces.Count; province++)
		{
			if (state.Province(province).Name.Length > 0)
			{
				Add(new CWikiAddress(EWikiKind.Province, province.ToString()), state.Province(province).Name, w.Text("WIKI_SEARCH_PROVINCE", "Province"),
					w.Text("WIKI_SEARCH_PROVINCES", "Provinces"), 2);
			}
		}
		CPlaythroughTable created = r.T("unit_created"), brigades = r.T("brigade_created");
		for (int row = 0; row < created.Count; row++)
		{
			int unit = created[row, CWikiRecord.C(created, "unit")];
			// A unit that never held anything - the AI's fleets made and gone within the hour, by the ten thousand - is
			// neither found nor drawn at random; its page is still there for a link that names it.
			if (!r.HeldAny(unit))
			{
				continue;
			}
			Add(new CWikiAddress(EWikiKind.Unit, unit.ToString()), r.UnitName(unit), w.Text("WIKI_SEARCH_UNIT", "Unit"), w.Text("WIKI_SEARCH_UNITS", "Units"), 1,
				r.Country(r.Text(created[row, CWikiRecord.C(created, "owner")])), countryHeading, capped: true);
		}
		var fleets = new HashSet<int>(Enumerable.Range(0, created.Count)
			.Where(row => created[row, CWikiRecord.C(created, "kind")] == (int)OpenHOI3.Sim.Units.EUnitKind.Navy).Select(row => created[row, CWikiRecord.C(created, "unit")]));
		for (int row = 0; row < brigades.Count; row++)
		{
			if (fleets.Contains(brigades[row, CWikiRecord.C(brigades, "unit")]))
			{
				int ship = brigades[row, CWikiRecord.C(brigades, "brigade")];
				Add(new CWikiAddress(EWikiKind.Ship, ship.ToString()), r.ShipName(ship), w.Text("WIKI_SEARCH_SHIP", "Ship"), w.Text("WIKI_SEARCH_SHIPS", "Ships"), 1,
					r.Country(r.Text(brigades[row, CWikiRecord.C(brigades, "owner")])), countryHeading, capped: true);
			}
		}

		// Encirclements, the years, the lists and the categories - a category only where something is in it.
		string yearHeading = w.Text("WIKI_COL_YEAR", "Year");
		CPlaythroughTable pockets = r.T("pocket_started");
		for (int row = 0; row < pockets.Count; row++)
		{
			Add(new CWikiAddress(EWikiKind.Pocket, pockets[row, CWikiRecord.C(pockets, "pocket")].ToString()), CWikiPocketPage.Name(r, row),
				w.Text("WIKI_SEARCH_POCKET", "Encirclement"), w.Text("WIKI_SEARCH_POCKETS", "Encirclements"), 3,
				CWikiRecord.DateOf(pockets[row, CWikiRecord.C(pockets, "formed")]).Year.ToString(), yearHeading);
		}
		(int firstYear, int lastYear) = CWikiYearPage.Years(r);
		for (int year = firstYear; year <= lastYear; year++)
		{
			Add(CWikiAddress.OfYear(year), year.ToString(), w.Text("WIKI_SEARCH_YEAR", "Year"), w.Text("WIKI_SEARCH_YEARS", "Years"), 6);
		}
		CWikiCategories categories = Categories(r);
		Add(new CWikiAddress(EWikiKind.Lists, ""), w.Text("WIKI_LISTS_TITLE", "Lists"), w.Text("WIKI_SEARCH_LIST", "List"), w.Text("WIKI_SEARCH_LISTS", "Lists"), 6);
		// The Wiki's page about itself, by its title and by the name an encyclopedia gives its own.
		foreach (string name in new[] { CWikiSpecialPage.Title(w), w.Text("WIKI_SPECIAL_SEARCH_NAME", "Special:Version") })
		{
			Add(CWikiSpecialPage.Address, name, w.Text("WIKI_KIND_SPECIAL", "Special page"), w.Text("WIKI_SEARCH_SPECIAL", "Special pages"), 6);
		}
		foreach (string key in CWikiCategories.ListKeys)
		{
			Add(new CWikiAddress(EWikiKind.List, key), categories.ListTitle(key)!, w.Text("WIKI_SEARCH_LIST", "List"), w.Text("WIKI_SEARCH_LISTS", "Lists"), 6);
		}
		foreach ((CWikiAddress page, string title) in CWikiMemorialPage.Searchable(r))
		{
			Add(page, title, w.Text("WIKI_SEARCH_LIST", "List"), w.Text("WIKI_SEARCH_LISTS", "Lists"), 6);
		}
		// A category only where something is in it, which is asked only of the titles a search matches: each its title
		// here, its members counted as the search is.
		foreach (string key in categories.Candidates())
		{
			string title = categories.Title(key) ?? "";
			if (title.Length > 0)
			{
				Add(new CWikiAddress(EWikiKind.Category, key), title, w.Text("WIKI_SEARCH_CATEGORY", "Category"), w.Text("WIKI_SEARCH_CATEGORIES", "Categories"), CategoryHere,
					key, w.Text("WIKI_COL_PAGES", "Pages"));
			}
		}

		// The player's own articles, and the category of the player's notes where there are any (section 8).
		AddNotes(state, w, Add);

		// Former names: a unit's before it was renamed, a battle's earlier titles - its form's while it was fought, and each
		// before a later battle of its name gave it its year or made it the First - each leading to the page as it is named now.
		string formerHeading = w.Text("WIKI_SEARCH_FORMER_NAMES", "Former names"), nowHeading = w.Text("WIKI_COL_NOW", "Now");
		CPlaythroughTable renamed = r.T("unit_renamed");
		foreach (int unit in Enumerable.Range(0, renamed.Count).Select(row => renamed[row, CWikiRecord.C(renamed, "unit")]).Distinct())
		{
			var page = new CWikiAddress(EWikiKind.Unit, unit.ToString());
			foreach (string former in r.FormerNames(unit))
			{
				Add(CWikiAddress.RedirectTo(page, former), former, w.Text("WIKI_SEARCH_FORMER_NAME", "Former name"), formerHeading, 1, r.UnitName(unit), nowHeading);
			}
		}
		// A battle's bare name - its form's at its place, without the year or number that tells it from others - by the
		// battles told apart under it: "battle of kharkov" leads to the page that tells them apart.
		var bare = new Dictionary<string, (string Name, List<CWikiAddress> Pages)>();
		foreach (int battle in r.AllBattles())
		{
			var page = new CWikiAddress(EWikiKind.Battle, battle.ToString());
			foreach (string former in r.BattleFormerNames(battle))
			{
				Add(CWikiAddress.RedirectTo(page, former), former, w.Text("WIKI_SEARCH_FORMER_NAME", "Former name"),
					formerHeading, 1, r.BattleName(battle), nowHeading);
			}
			if (r.BattleBareName(battle) is var name && name != r.BattleName(battle))
			{
				string key = Collapsed(Fold(name));
				(bare.TryGetValue(key, out var those) ? those : bare[key] = (name, new List<CWikiAddress>())).Pages.Add(page);
			}
		}

		_index = index;
		_bare = bare;
		_indexRecord = r;
		_indexLive = live;
		_indexGrown = grown;
		_shared = Shared(index);
		return index;
	}

	/// <summary>
	/// The names in the search's index that two pages or more have exactly - folded, spaces as one - each with its pages, a
	/// former name as the page it leads to: what has a disambiguation page (<see cref="Namesakes"/>). Made with the index;
	/// the mods' pages and the categories, asked only as a search is, are not among them.
	/// </summary>
	private static Dictionary<string, HashSet<CWikiAddress>> Shared(List<(CWikiAddress Address, string Name, string Folded, string Kind, string Detail, string Heading, string DetailHeading, int Weight, bool Capped)> index)
	{
		// Each name's first page, and a set made only for a name a second page has: most names are one page's, and a set
		// for each of a long game's million names was a fifth of the index's making.
		var first = new Dictionary<string, CWikiAddress>(index.Count);
		var pages = new Dictionary<string, HashSet<CWikiAddress>>();
		foreach (var e in index)
		{
			if (e.Weight is ModPagesHere or CategoryHere || e.Folded.Length == 0)
			{
				continue;
			}
			string name = Collapsed(e.Folded);
			CWikiAddress page = e.Address.Redirected() is { } redirect ? redirect.Target : e.Address;
			if (first.TryAdd(name, page))
			{
				continue;
			}
			if (pages.TryGetValue(name, out var those))
			{
				those.Add(page);
			}
			else if (!first[name].Equals(page))
			{
				pages[name] = new HashSet<CWikiAddress> { first[name], page };
			}
		}
		return pages;
	}

	/// <summary>A folded name with its spaces as one and none at either end, as a search compares a name typed whole.</summary>
	private static string Collapsed(string folded) =>
		// Most names have no space to take out: kept as they are, not split and joined again.
		folded.Length == 0 || folded[0] != ' ' && folded[^1] != ' ' && !folded.Contains("  ", StringComparison.Ordinal)
			? folded : string.Join(' ', folded.Split(' ', StringSplitOptions.RemoveEmptyEntries));

	/// <summary>The names two pages or more have, made with the search's index (<see cref="Shared"/>).</summary>
	private Dictionary<string, HashSet<CWikiAddress>>? _shared;

	/// <summary>
	/// The bare names of battles told apart by year or number at their place - folded, spaces as one - each as written and
	/// with its battles in the order they began: made with the search's index, and what a disambiguation page lists for one.
	/// </summary>
	private Dictionary<string, (string Name, List<CWikiAddress> Pages)>? _bare;

	/// <summary>
	/// "For other uses, see Berlin (disambiguation).": the hatnote of a page whose title other pages have too, at
	/// <paramref name="at"/> among its hatnotes - after a redirect's line - and not where the page already sends the reader
	/// to that disambiguation page, as a unit's or a ship's among its namesakes does. Asks the names as the search's index
	/// was last made for this game, never making it again for a page: a page the window makes again each day while the clock
	/// runs would make it each day, most of a second on a long BlackICE game. It is made again as the window warms the record
	/// with the clock stopped (<see cref="Warm"/>), as the search box is clicked into, and for a search or a disambiguation
	/// page; only where none was made yet for this game is it made here. Names only come, so a set made days before misses
	/// at most a hatnote for a name shared since, and never gives a wrong one.
	/// </summary>
	private void AddOtherUses(CGameState state, CWikiPage page, int at, CWikiAccess access)
	{
		if (page.Title.Length == 0 || page.Hatnotes.Any(note => note.Any(run => run.Link is { Kind: EWikiKind.Disambiguation })))
		{
			return;
		}
		if (_shared is null || _indexRecord is null || !ReferenceEquals(_indexRecord.State, state))
		{
			SearchIndex(state);
		}
		// A view its filters make is the page itself among the pages a name is shared by.
		if (_shared is null || !_shared.TryGetValue(Collapsed(Folded(page.Title)), out var pages) || !pages.Contains(page.Address.Identity))
		{
			return;
		}
		// Under the Wiki's fog of war only where another page of the name is one the reader may open: the disambiguation
		// page lists no other, and the note on the reader's own division told the day a foreign one of its name was raised.
		if (!access.FullAccess && !pages.Any(other => !other.Equals(page.Address.Identity) && access.Visible(other)))
		{
			return;
		}
		page.Hatnotes.Insert(at, _words.Runs("WIKI_HATNOTE_OTHER_USES", "For other uses, see $LINK$.", ("LINK", new List<CWikiRun>
		{
			new(_words.Text("WIKI_DISAMBIGUATION_LINK", "$NAME$ (disambiguation)", ("NAME", page.Title)), new CWikiAddress(EWikiKind.Disambiguation, page.Title)),
		})));
	}

	/// <summary>Makes the search's index for the game as it stands, where it is not made yet: as the search box is clicked into.</summary>
	public void WarmSearch(CGameState state) => SearchIndex(state, refresh: true);

	/// <summary>The search's index as made, the record it was made from, and what the game held then (<see cref="Live"/>).</summary>
	private List<(CWikiAddress Address, string Name, string Folded, string Kind, string Detail, string Heading, string DetailHeading, int Weight, bool Capped)>? _index;
	private CWikiRecord? _indexRecord;
	private long _indexLive;
	private long _indexGrown;

	/// <summary>
	/// How many rows the record's tables the search names pages from hold beyond the battles: units and their brigades,
	/// names given, encirclements and governments - asked as the search box is clicked into (<see cref="WarmSearch"/>).
	/// </summary>
	private static long Grown(CGameState state)
	{
		long rows = 0;
		foreach (string name in new[] { "unit_created", "brigade_created", "unit_renamed", "pocket_started", "minister" })
		{
			rows += state.Playthrough.TableNamed(name)?.Count ?? 0;
		}
		return rows;
	}

	/// <summary>
	/// What of the game the search's index names that changes without a row of the record: how many wars and commanders
	/// there are, each government's members, and which countries have units - folded into one figure, a few hundred steps.
	/// </summary>
	private static long Live(CGameState state)
	{
		long live = state.Wars.Count * 1_000_003L + state.Leaders.Count + state.Notes.Version * 7_919L;
		foreach (var country in state.Countries)
		{
			live = live * 31 + (country.Units.Count > 0 ? 1 : 0);
			foreach (var minister in country.Government.Values)
			{
				live = live * 31 + minister.Id;
			}
		}
		return live;
	}

	/// <summary>Marks in the search's index, by weight: the mods' pages' place, and a category.</summary>
	private const int ModPagesHere = -1, CategoryHere = -2;

	/// <summary>The most pages the results page lists.</summary>
	public const int SearchPageMost = 200;

	/// <summary>
	/// The results of a search, <c>wiki://search/</c> and the text (<c>docs/mechanics/wiki.md</c>, section 3): the pages
	/// found, at most <see cref="SearchPageMost"/>, a section of each kind - the weightiest kind first - each a table of
	/// their names and what tells them apart. A text that names nothing has a page that says so.
	/// </summary>
	private CWikiPage SearchPage(CGameState state, CWikiRecord r, string text, string player)
	{
		CWikiWords w = _words;
		var found = Find(state, text, player);
		string typed = text.Trim();
		var page = new CWikiPage(new CWikiAddress(EWikiKind.Search, typed), w.Text("WIKI_SEARCH_TITLE", "Search results"))
		{
			Kind = w.Text("WIKI_KIND_SEARCH", "Search"),		};
		// A name several pages have exactly: the page that tells them apart, under the title, not among the results.
		if (found.FirstOrDefault(f => f.Address.Kind == EWikiKind.Disambiguation) is { Name: not null } several)
		{
			found.Remove(several);
			page.Hatnotes.Add(w.Runs("WIKI_SEARCH_SEVERAL", "“$NAME$” may refer to $N$: see $LINK$.", ("NAME", CWikiLinks.Plain(several.Name)),
				("N", CWikiLinks.Plain(several.Detail)), ("LINK", new List<CWikiRun> { new(w.Text("WIKI_DISAMBIGUATION_LINK", "$NAME$ (disambiguation)", ("NAME", several.Name)), several.Address) })));
		}
		(int firstYear, int lastYear) = CWikiYearPage.Years(r);
		string yearHeading = w.Text("WIKI_COL_YEAR", "Year");
		page.Lead.AddRange(CWikiLinks.Plain(CWikiWords.Capital(found.Count switch
		{
			0 => w.Text("WIKI_SEARCH_NONE", "No page is named “$TEXT$”.", ("TEXT", typed)),
			1 => w.Text("WIKI_SEARCH_LEAD_ONE", "One page matches “$TEXT$”.", ("TEXT", typed)),
			<= SearchPageMost => w.Text("WIKI_SEARCH_LEAD", "$N$ pages match “$TEXT$”.", ("N", w.Count(found.Count)), ("TEXT", typed)),
			_ => w.Text("WIKI_SEARCH_LEAD_MORE", "$N$ pages match “$TEXT$”; the first $MOST$ are listed.", ("N", CWikiWords.Figure(found.Count)), ("TEXT", typed),
				("MOST", CWikiWords.Figure(SearchPageMost))),
		})));
		var shown = found.Take(SearchPageMost).ToList();
		var kinds = shown.Select(f => (f.Heading, f.Weight)).Distinct().OrderByDescending(k => k.Weight).ToList();
		foreach ((string heading, int weight) in kinds)
		{
			var mine = shown.Where(f => f.Heading == heading && f.Weight == weight).ToList();
			bool detail = mine.Any(f => f.Detail.Length > 0);
			var table = new CWikiTable { Fit = true, Cap = 15 };
			table.Columns.Add((w.Text("WIKI_COL_NAME", "Name"), false));
			if (detail)
			{
				table.Columns.Add((mine.First(f => f.Detail.Length > 0).DetailHeading, false));
			}
			foreach (var f in mine)
			{
				var cells = new List<List<CWikiRun>> { new() { new CWikiRun(f.Name, f.Address) } };
				if (detail)
				{
					// A year is a link to the year's page.
					cells.Add(f.DetailHeading == yearHeading && int.TryParse(f.Detail, out int year) && year >= firstYear && year <= lastYear
						? new List<CWikiRun> { new(f.Detail, CWikiAddress.OfYear(year)) } : CWikiLinks.Plain(f.Detail));
				}
				table.Rows.Add((cells, false));
			}
			var section = new CWikiSection(w.Text("WIKI_SEARCH_SECTION", "$KIND$ ($N$)", ("KIND", heading), ("N", CWikiWords.Figure(mine.Count))));
			section.Blocks.Add(new CWikiBlock { Table = table });
			page.Sections.Add(section);
		}
		return page;
	}

	/// <summary>
	/// What a search finds of the player's notes (section 8): each article by its name, with the day it was last written, and
	/// the category of them all where there are any. The talk of a page is found by its page.
	/// </summary>
	private static void AddNotes(CGameState state, CWikiWords w, Action<CWikiAddress, string, string, string, int, string, string, bool> add)
	{
		var notes = state.Notes.All();
		foreach (var note in notes.Where(n => n.Article))
		{
			add(CWikiNotes.Article(note.Title), note.Title, w.Text("WIKI_SEARCH_NOTE", "Your article"), w.Text("WIKI_SEARCH_NOTES", "Your articles"), 6,
				w.ShortDate((long)note.Day * CGameState.HoursPerDay), w.Text("WIKI_COL_WRITTEN", "Last written"), false);
		}
		if (notes.Count > 0)
		{
			add(CWikiNotes.Category, w.Text("WIKI_CAT_NOTES", "Your notes"), w.Text("WIKI_SEARCH_CATEGORY", "Category"), w.Text("WIKI_SEARCH_CATEGORIES", "Categories"), 2,
				w.Counted(notes.Count, "WIKI_N_PAGES", "page", "pages"), w.Text("WIKI_COL_PAGES", "Pages"), false);
		}
	}

	/// <summary>
	/// A random article, as an encyclopedia's "Random article" leads to one (<c>docs/mechanics/wiki.md</c>, section 5): one of
	/// the search's index that <see cref="CWikiRandom.Takes"/> - drawn on <paramref name="random"/>, the window's own
	/// generator, never the game's. Null where there is none. Reads the game: only while no hours run.
	/// </summary>
	public CWikiAddress? RandomArticle(CGameState state, Random random, string player = "")
	{
		var index = SearchIndex(state, refresh: true);
		CWikiRecord r = Record(state, fresh: false);
		// Under a rule on the Wiki's intelligence, only a page the reader may open (section 10).
		CWikiAccess access = Access(state, r, player, EndGame);
		var pool = index.Where(e => e.Weight >= 0 && CWikiRandom.Takes(r, e.Address) && access.Visible(e.Address)).Select(e => e.Address).Distinct().ToList();
		return pool.Count == 0 ? null : pool[random.Next(pool.Count)];
	}

	/// <summary>The mods laid over the install, in their order, each with a page of its own (<c>wiki://mod/</c>); none in the base game.</summary>
	public IReadOnlyList<OpenHOI3.Content.Mods.CMod> LaidMods { get; set; } = Array.Empty<OpenHOI3.Content.Mods.CMod>();

	/// <summary>What the page about the Wiki (<c>wiki://special</c>) says of the software it runs on: whatever made the Wiki tells it; nothing by default.</summary>
	public CWikiEngineFacts EngineFacts { get; set; } = new();

	/// <summary>
	/// The window's own generator, which draws the main page's "Did you know" from the stories each time it is made (section
	/// 4b): never the game's, so reading the Wiki changes nothing a replay or another machine plays. Null draws nothing by
	/// chance: each pattern's latest story, the patterns in their order.
	/// </summary>
	public Random? Rotation { get; set; } = new();

	// ---- The Wiki on any date (section 9) ------------------------------------------------------------------------------

	/// <summary>The records as of the past hours last read, the latest last, and the categories made from each: kept apart from the present's.</summary>
	private readonly List<CWikiRecord> _past = new();
	private readonly List<CWikiCategories> _pastCategories = new();

	/// <summary>The most past records kept at once: a comparison's two days and the page last read.</summary>
	private const int PastKept = 3;

	/// <summary>
	/// The record cut at the world's day under the Wiki's fog of war (section 10), which the search reads a category's
	/// members from at every keystroke: kept apart from the few others, so that reading the pages of several foreign
	/// countries, each of a day of its own, does not make it again under the next letter typed. Null where none is read.
	/// </summary>
	private CWikiRecord? _worldPast;

	/// <summary>
	/// The record cut at a past hour: kept for the last few hours read, and made again where the record as it stands has
	/// grown, as the present's is (<see cref="Record"/>). <paramref name="world"/>: the world's day's, held as
	/// <see cref="_worldPast"/> until another day is the world's; any read of the same hour is answered by it.
	/// </summary>
	private CWikiRecord PastRecord(CGameState state, long hour, bool world = false)
	{
		if (_worldPast is { } held && (!ReferenceEquals(held.State, state) || held.Rows != state.Playthrough.Rows))
		{
			_worldPast = null;
		}
		if (_worldPast is { } pinned && pinned.AsOf == hour)
		{
			return pinned;
		}
		_past.RemoveAll(p => !ReferenceEquals(p.State, state) || p.Rows != state.Playthrough.Rows);
		CWikiRecord? kept = _past.FirstOrDefault(p => p.AsOf == hour);
		if (kept is not null)
		{
			_past.Remove(kept);
		}
		else
		{
			kept = new CWikiRecord(state, _words, hour) { Map = Map };
			if (_past.Count >= PastKept && !world)
			{
				_past.RemoveAt(0);
			}
		}
		if (world)
		{
			_worldPast = kept;
			return kept;
		}
		_past.Add(kept);
		return kept;
	}

	/// <summary>
	/// A comparison's page (<see cref="CWikiComparePage"/>): the page made as of each of its days - the later, where not
	/// before today's, as it stands by a past page's rules - and set side by side. None for a day the record does not
	/// hold: the earlier before it began, or the later after today.
	/// </summary>
	private CWikiPage? ComparePage(CGameState state, CWikiAddress address, string player)
	{
		if (CWikiComparePage.Parse(address.Id) is not (int from, int to, CWikiAddress subject)
			|| to > state.Date.DayNumber || CWikiAsOf.Hour(from) < PastRecord(state, CWikiAsOf.Hour(from)).Began)
		{
			return null;
		}
		// Under a rule on the Wiki's intelligence, no later than the day the reader sees the subject at (section 10): a later
		// day is that day, and an earlier after it is no comparison.
		CWikiAccess access = Access(state, Record(state), player, EndGame);
		if (access.SeenDay(subject) is > 0 and int seen && to > seen)
		{
			if (from >= seen)
			{
				return null;
			}
			to = seen;
		}
		var saved = _gathered;
		try
		{
			CWikiPage? Made(int day)
			{
				var making = new CWikiMaking(state, subject with { AsOfDay = day }, player, saved?.Pages, saved?.Wiki);
				Make(making);
				return making.Page;
			}
			// Today's side made by a past page's rules, read at the hour now: what a past page leaves out - the figures read
			// from the game as it stands, an order of battle, a commander's - is left out of both, not shown as new.
			_todayAsPast = true;
			CWikiPage? after;
			try
			{
				after = Made(to);
			}
			finally
			{
				_todayAsPast = false;
			}
			if (after is null || Made(from) is not { } before)
			{
				return null;
			}
			return CWikiComparePage.Build(_words, address, before, after, from, to, state.Date);
		}
		finally
		{
			_gathered = saved;
		}
	}

	/// <summary>
	/// A page as it read on a past day (<see cref="CWikiAddress.AsOfDay"/>): made from the record cut at the day's last hour,
	/// its links to kept kinds led to the same day, and a hatnote saying so. A day not before today's is the page as it
	/// stands; a kind not kept for past days is shown as it stands and says so; a subject the record held nothing of yet
	/// has a page that says that. <paramref name="day"/> is the day it is made as of; <paramref name="latest"/> the latest
	/// day the reader may see it at under the rule on the Wiki's intelligence, its revision header's latest - 0 for today -
	/// on which the hatnote of what a past page leaves out is not written; and with <paramref name="anyKind"/> a kind not kept is made from the record cut at the day as well, as that rule
	/// shows every page a reader does not see live (section 10).
	/// </summary>
	private void MakePast(CWikiMaking making, int day, int latest, bool anyKind)
	{
		CGameState state = making.State;
		CWikiAddress address = making.Address with { AsOfDay = day };
		CWikiAddress present = address.Present;
		long hour = CWikiAsOf.Hour(address.AsOfDay);
		bool kept = CWikiAsOf.Kept(address.Kind);
		if (_todayAsPast && hour >= state.TotalHours && kept)
		{
			// A comparison's today: the record cut at the hour now, a past page's rules.
			hour = state.TotalHours;
		}
		else if (hour >= state.TotalHours || (!kept && !anyKind))
		{
			making.Built = present;
			MakeAt(making, present);
			if (!kept && hour < state.TotalHours && making.Page is { } now)
			{
				now.Hatnotes.Insert(0, CWikiAsOf.NotKept(_words, state.Date));
				if (NotesInBody)
				{
					FoldNote(now, now.Hatnotes[0]);
				}
			}
			return;
		}
		CWikiRecord r = PastRecord(state, hour);
		making.Record = r;
		r.Rotation = Rotation;
		CWikiAddress built = present.Redirected() is { } redirect ? redirect.Target : present;
		making.Built = built with { AsOfDay = address.AsOfDay };
		CWikiPage? page;
		try
		{
			page = hour < r.Began ? null : Build(state, r, built, making.Player);
		}
		catch (Exception e) when (e is KeyNotFoundException or ArgumentOutOfRangeException or IndexOutOfRangeException or InvalidOperationException)
		{
			OpenHOI3.Content.CDiagnostics.Warn($"Wiki: {address} could not be made as of its day: {e.Message}");
			page = null;
		}
		if (page is null)
		{
			// The record held nothing of it yet: its title as the page stands now, where there is one.
			making.Built = built;
			MakeAt(making, built);
			if (making.Page is not { } now)
			{
				return;
			}
			making.Record = r;
			making.Page = CWikiAsOf.NotYet(_words, address with { Id = built.Id, Kind = built.Kind }, now.Title, hour);
			return;
		}
		page.Infobox.RemoveAll(row => !row.Band && row.Left is null && (row.Value is null || row.Value.All(run =>
			string.IsNullOrWhiteSpace(run.Text) && string.IsNullOrEmpty(run.Flag))));
		page.Categories.AddRange(Categories(r).Line(page.Address));
		CWikiTrivia.Tidy(page);
		// A preview shows none of the stories told on the page: none sifted for it, as for a page as it stands.
		if (!making.Preview)
		{
			Stories.CWikiStoryBoxes.AddTo(r, page);
		}
		page.Squares = page.Address.Kind == EWikiKind.War && int.TryParse(page.Address.Id, out int war) ? CWikiWarSquares.Text(r, war, making.Player) : null;
		page.Address = page.Address with { AsOfDay = address.AsOfDay };
		CWikiAsOf.Date(page, address.AsOfDay);
		// Not on the latest revision a reader the rule on the Wiki's intelligence restricts may see: its two lines of source
		// stand for it (MakeRestricted; section 10). An earlier day asked for on purpose keeps it.
		if (latest == 0 || address.AsOfDay != latest)
		{
			page.Hatnotes.Insert(0, CWikiAsOf.Note(_words));
		}
		if (!_todayAsPast && (kept || latest > 0))
		{
			// The latest a reader the rule restricts may see is its own day: no revision after it is offered. A kind not kept
			// for past days, so made for such a reader, has no history to step through: its header gives its day alone.
			List<int> revisions = kept ? Revisions(state, page.Address.Present) : new List<int>();
			page.Revision = latest > 0
				? CWikiAsOf.Revision(_words, page.Address.Present, address.AsOfDay, revisions.Where(d => d < latest).ToList(), CDate.FromDayNumber(latest))
				: CWikiAsOf.Revision(_words, page.Address.Present, address.AsOfDay, revisions, state.Date);
		}
		if (NotesInBody)
		{
			Fold(page);
		}
		making.Page = page;
	}

	/// <summary>While a comparison makes its later side, today's: made by a past page's rules (<see cref="ComparePage"/>).</summary>
	private bool _todayAsPast;

	/// <summary>
	/// The days of a page's revisions as its history lists them (<see cref="CWikiHistoryPage.Revisions"/>), from the record
	/// as it stands: kept by page until the record is read again, a past page's header asking for them as it is made.
	/// </summary>
	private List<int> Revisions(CGameState state, CWikiAddress page)
	{
		CWikiRecord full = Record(state);
		if (!ReferenceEquals(_revisionsOf, full))
		{
			_revisionsOf = full;
			_revisions.Clear();
		}
		if (!_revisions.TryGetValue(page, out List<int>? days))
		{
			days = CWikiHistoryPage.Revisions(full, page);
			_revisions[page] = days;
		}
		return days;
	}

	private CWikiRecord? _revisionsOf;
	private readonly Dictionary<CWikiAddress, List<int>> _revisions = new();

	// ---- What it holds while its window is shut (section 5) ----------------------------------------------------------

	/// <summary>Whether it holds anything made from the record: the record read and its indexes, the search's, a past day's.</summary>
	public bool HoldsRecord => _record is not null || _index is not null || _past.Count > 0 || _worldPast is not null;

	/// <summary>
	/// Whether the record it holds is one no page will read again: of another game, or grown since it was read - a page
	/// asked for reads it afresh (<see cref="Record"/>), and so would the search's index. Reads the game: asked only while
	/// no hours run.
	/// </summary>
	public bool Outgrown(CGameState state) => _record is not null
		&& (!ReferenceEquals(_record.State, state) || _record.Rows != state.Playthrough.Rows);

	/// <summary>
	/// Lets go of the records cut at past hours (section 9) and their categories: each made again as a past page asks for
	/// it. As the window is shut.
	/// </summary>
	public void LetGoPast()
	{
		_past.Clear();
		_worldPast = null;
		_pastCategories.Clear();
	}

	/// <summary>
	/// Lets go of everything made from the record - the record read and every index it keeps, its warming, the categories,
	/// the search's index and names shared, the past days' records and the revisions - to be made again by the next page,
	/// search or warming as after the record grew. What a page says is the same: every page is made from the record as it
	/// stands (<see cref="Record"/>), and the names a hatnote reads are made afresh where none are held
	/// (<see cref="AddOtherUses"/>), as the warming makes them. Not while a page is being made.
	/// </summary>
	public void LetGo()
	{
		_record = null;
		_warmed = null;
		_warmSteps = 0;
		_warmDone = false;
		_categories = null;
		_index = null;
		_indexRecord = null;
		_indexLive = 0;
		_indexGrown = 0;
		_shared = null;
		_bare = null;
		_revisionsOf = null;
		_revisions.Clear();
		LetGoPast();
	}
}
