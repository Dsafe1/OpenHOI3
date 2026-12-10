using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Interface.Wiki.Stories;

/// <summary>
/// The story index (<c>docs/mechanics/wiki.md</c>, section 4b): every pattern's matches in the record, sifted once as the
/// record is read and kept with it - so it is made again as the record grows, and nothing of it is saved - with the
/// unusual battles beside them, and the stories the mods' Lua tells, gathered on the frame's thread.
/// </summary>
public sealed class CWikiStories
{
	/// <summary>The engine's patterns, in the order their lists are shown. They hold nothing of a game.</summary>
	public static readonly IReadOnlyList<CWikiStoryPattern> Patterns = new CWikiStoryPattern[]
	{
		new CWikiRebuiltPattern(), new CWikiReturnPattern(), new CWikiUndefeatedPattern(), new CWikiCampaignsPattern(), new CWikiGiantKillerPattern(),
		new CWikiAfloatPattern(), new CWikiCapitalPattern(), new CWikiSiegePattern(), new CWikiSweepPattern(), new CWikiPocketPattern(),
	};

	/// <summary>The address word of the unusual battles' page, <c>wiki://stories/unusual</c>: no pattern's.</summary>
	public const string UnusualKey = "unusual";

	private readonly CWikiRecord _r;
	private CWikiStoryFacts? _facts;
	private Dictionary<CWikiStoryPattern, List<CWikiStory>>? _found;
	private List<(int Battle, List<CWikiRun> Words, int Of)>? _unusual;

	public CWikiStories(CWikiRecord r)
	{
		_r = r;
	}

	private CWikiStoryFacts Facts => _facts ??= new CWikiStoryFacts(_r);

	/// <summary>
	/// The stories of a record read later: the facts the patterns share grown (<see cref="CWikiStoryFacts.Grown"/>), every
	/// pattern sifted again from them as it is asked for - and the mods' stories gathered again.
	/// </summary>
	/// <param name="again">The battles the record book made again, those touched and those not settled before; null where it was not grown.</param>
	/// <param name="taken">The units whose provinces taken may have changed; null for every unit.</param>
	/// <param name="renamed">The battles whose titles changed; null where the titles were named whole.</param>
	internal CWikiStories Grown(CWikiRecord r, IReadOnlySet<int> touched, IReadOnlySet<int> placedAgain, System.Func<int, bool>? kept,
		IReadOnlySet<int>? again, IReadOnlySet<int>? taken, IReadOnlySet<int>? renamed)
	{
		CWikiStoryFacts? facts = _facts?.Grown(r, touched, placedAgain, kept);
		bool grown = facts?.Redone is not null;
		return new CWikiStories(r)
		{
			_facts = facts, _was = grown ? _kept : null, _touched = touched, _redone = facts?.Redone,
			_wasUnusual = grown && kept is not null ? _unusualKept : null, _keptBattle = kept, _again = again, _takenChanged = taken, _renamed = renamed,
		};
	}

	/// <summary>What each pattern kept of its sifting (<see cref="CWikiStoryGrowth.Now"/>), and of the sifting before this one's.</summary>
	private readonly Dictionary<CWikiStoryPattern, object?> _kept = new();
	private Dictionary<CWikiStoryPattern, object?>? _was;

	/// <summary>The battles touched and the units whose land battles were read again since the sifting before (<see cref="CWikiStoryGrowth"/>).</summary>
	private IReadOnlySet<int>? _touched, _redone;

	/// <summary>The battles the book made again, and the units whose provinces taken may have changed (<see cref="CWikiStoryGrowth"/>).</summary>
	private IReadOnlySet<int>? _again, _takenChanged, _renamed;

	/// <summary>Each of the engine's patterns with its stories, sifted on first asking.</summary>
	public IReadOnlyDictionary<CWikiStoryPattern, List<CWikiStory>> Found
	{
		get
		{
			if (_found is null)
			{
				var found = new Dictionary<CWikiStoryPattern, List<CWikiStory>>();
				foreach (CWikiStoryPattern pattern in Patterns)
				{
					found[pattern] = Sifted(pattern);
				}
				_found = found;
			}
			return _found;
		}
	}

	/// <summary>
	/// The mods' patterns and their stories (<see cref="CWikiStoryMods"/>), null until gathered - on the frame's thread, as
	/// a page is finished, their Lua being that thread's.
	/// </summary>
	public List<(CWikiStoryPattern Pattern, List<CWikiStory> Stories)>? Mods { get; set; }

	/// <summary>Every pattern with its stories: the engine's, then the mods' gathered.</summary>
	public IEnumerable<(CWikiStoryPattern Pattern, List<CWikiStory> Stories)> All =>
		Found.Select(p => (p.Key, p.Value)).Concat(Mods ?? Enumerable.Empty<(CWikiStoryPattern, List<CWikiStory>)>());

	/// <summary>Every story, every pattern's.</summary>
	public IEnumerable<CWikiStory> Stories => All.SelectMany(p => p.Stories);

	/// <summary>A pattern by its address word, the engine's or a mod's gathered.</summary>
	public CWikiStoryPattern? Pattern(string key) => All.Select(p => p.Pattern).FirstOrDefault(p => p.Key == key);

	/// <summary>A pattern's stories.</summary>
	public List<CWikiStory> Of(CWikiStoryPattern pattern) => All.Where(p => p.Pattern == pattern).Select(p => p.Stories).FirstOrDefault() ?? new();

	/// <summary>A story by its page's id, its pattern's word and its key: <c>return/1204-3051-512</c>.</summary>
	public CWikiStory? Story(string id)
	{
		int slash = id.IndexOf('/');
		if (slash <= 0 || Pattern(id[..slash]) is not { } pattern)
		{
			return null;
		}
		string key = id[(slash + 1)..];
		return Of(pattern).FirstOrDefault(s => s.Key == key && s.HasPage);
	}

	/// <summary>The stories told on a page: those about it, of a pattern told on its subjects' pages.</summary>
	public IEnumerable<CWikiStory> About(CWikiAddress page) =>
		// Only the patterns told on their subjects' pages are sifted for it - the clean sweeps, the slowest, are not - in
		// the order of all of them; and of those only the ones that can name a page of its kind: a commander's, a
		// country's or a war's page sifts none.
		Patterns.Where(p => p.OnSubjectPages && (p.SubjectKinds is not { } kinds || kinds.Contains(page.Kind))).SelectMany(Sifted)
			.Concat((Mods ?? Enumerable.Empty<(CWikiStoryPattern, List<CWikiStory>)>()).SelectMany(p => p.Item2))
			.Where(s => s.Pattern.OnSubjectPages && s.Subjects.Contains(page));

	/// <summary>The unusual battles, sifted on first asking (<see cref="CWikiUnusual"/>).</summary>
	public List<(int Battle, List<CWikiRun> Words, int Of)> Unusual
	{
		get
		{
			if (_unusual is null)
			{
				_unusual = CWikiUnusual.Find(_r, Facts, _wasUnusual, _keptBattle, out CWikiUnusualKept now);
				if (_wasUnusual is not null && ReferenceEquals(now, _wasUnusual))
				{
					GrownPatterns.Add(UnusualKey);
				}
				_unusualKept = _r.Past ? null : now;
				_wasUnusual = null;
			}
			return _unusual;
		}
	}

	/// <summary>The patterns, and the unusual battles, that grew what their sifting before kept, for the tools' look.</summary>
	public List<string> GrownPatterns { get; } = new();

	/// <summary>What the unusual battles' sifting kept, and that of the sifting before this one's (<see cref="CWikiUnusualKept"/>).</summary>
	private CWikiUnusualKept? _unusualKept, _wasUnusual;

	/// <summary>Whether a battle was kept as it was by the record book grown with these stories; null where none was.</summary>
	private System.Func<int, bool>? _keptBattle;

	private readonly Dictionary<CWikiStoryPattern, List<CWikiStory>> _sifted = new();

	/// <summary>One of the engine's patterns' stories, sifted on first asking - alone, where a page needs only some.</summary>
	private List<CWikiStory> Sifted(CWikiStoryPattern pattern)
	{
		if (!_sifted.TryGetValue(pattern, out var stories))
		{
			var growth = new CWikiStoryGrowth { Was = _was?.GetValueOrDefault(pattern), Touched = _touched, Redone = _redone, Again = _again, Taken = _takenChanged, Renamed = _renamed };
			_sifted[pattern] = stories = pattern.Find(_r, Facts, growth);
			if (!_r.Past)
			{
				_kept[pattern] = growth.Now;
			}
			if (growth.Grew)
			{
				GrownPatterns.Add(pattern.Key);
			}
		}
		return stories;
	}

	/// <summary>
	/// The next of the engine's patterns not yet sifted, sifted ahead of the pages (<see cref="CWiki.Warm"/>): false, sifting
	/// nothing, once every one is. What each finds is what it finds asked for by a page.
	/// </summary>
	public bool SiftNext()
	{
		foreach (CWikiStoryPattern pattern in Patterns)
		{
			if (!_sifted.ContainsKey(pattern))
			{
				Sifted(pattern);
				return true;
			}
		}
		return false;
	}
}
