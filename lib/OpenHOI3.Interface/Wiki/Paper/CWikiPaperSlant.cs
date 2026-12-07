using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Interface.Wiki.Paper;

/// <summary>
/// A country's paper's side (<c>docs/mechanics/wiki.md</c>, section 4.2). It is slanted by what it prints and in what
/// order, never by a figure or a word: its side is its own country and those fighting beside it in the wars it is fighting
/// at the hour a story happened, its enemies those on the other side of them. What its side lost - a battle, men cut off,
/// ships, a country surrendered - it leaves out; what its side won, and what its enemies lost to anyone, it prints first.
/// A country at war with nobody prints every story, and every figure of both sides.
/// </summary>
public sealed class CWikiPaperSlant
{
	private readonly CWikiRecord _r;
	private readonly Dictionary<long, (HashSet<string> Friends, HashSet<string> Enemies)> _days = new();

	public CWikiPaperSlant(CWikiRecord r, string tag)
	{
		_r = r;
		Tag = tag;
	}

	public string Tag { get; }

	/// <summary>
	/// The paper's side at an hour - its country, and those on its side of each war it was in then - and its enemies, those
	/// on the other side of those wars that owned land then; a country in a war counted while it was in it, a war while it
	/// had not ended.
	/// </summary>
	public (HashSet<string> Friends, HashSet<string> Enemies) At(long hour)
	{
		if (_days.TryGetValue(hour, out var known))
		{
			return known;
		}
		var friends = new HashSet<string> { Tag };
		var enemies = new HashSet<string>();
		CPlaythroughTable ended = _r.T("war_ended");
		static bool In(List<(long From, long To)> spans, long hour) => spans.Any(s => hour >= s.From && (s.To < 0 || hour < s.To));
		for (int war = 1; war <= _r.State.Wars.Count; war++)
		{
			var members = _r.WarSpans(war);
			if (!members.TryGetValue(Tag, out var own) || !In(own.Spans, hour))
			{
				continue;
			}
			int end = ended.Where(CWikiRecord.C(ended, "war"), war).FirstOrDefault(-1);
			if (end >= 0 && ended.Hours[end] <= hour)
			{
				continue;
			}
			int side = _r.SideAt(war, Tag, hour);
			foreach ((string tag, var member) in members)
			{
				if (tag == Tag || !In(member.Spans, hour))
				{
					continue;
				}
				if (_r.SideAt(war, tag, hour) == side)
				{
					friends.Add(tag);
				}
				// An enemy owning no land then is none, as the country's lead counts its enemies: a country the game keeps on a
				// side with nothing left, or a government in exile, makes no paper's country at war.
				else if (_r.OwnedExtent.At(tag, hour) > 0)
				{
					enemies.Add(tag);
				}
			}
		}
		enemies.ExceptWith(friends);
		return _days[hour] = (friends, enemies);
	}

	/// <summary>Whether the paper's country was at war with anyone at an hour.</summary>
	public bool AtWar(long hour) => At(hour).Enemies.Count > 0;

	/// <summary>Whether a country was on the paper's side at an hour: its own, or an ally in its war.</summary>
	public bool Friend(string tag, long hour) => At(hour).Friends.Contains(tag);

	/// <summary>
	/// What the paper makes of a story: a loss where its side lost by it; a success where its side won by it, or its enemies
	/// lost; else other news.
	/// </summary>
	public EWikiPaperVerdict Judge(CWikiPaperStory story)
	{
		var (friends, enemies) = At(story.Hour);
		if (story.Losers.Any(friends.Contains))
		{
			return EWikiPaperVerdict.Loss;
		}
		return story.Winners.Any(friends.Contains) || story.Losers.Any(enemies.Contains) ? EWikiPaperVerdict.Success : EWikiPaperVerdict.Other;
	}

	/// <summary>How near a story is to the paper: 0 its own country's, 1 its allies' or enemies', 2 the rest's.</summary>
	public int Nearness(CWikiPaperStory story)
	{
		if (story.Names(Tag))
		{
			return 0;
		}
		var (friends, enemies) = At(story.Hour);
		return friends.Any(story.Names) || enemies.Any(story.Names) ? 1 : 2;
	}

	/// <summary>
	/// The stories a paper prints, in its order: a war begun or ended, a surrender or an annexation first; then its side's
	/// successes; then its own country's news, then its allies' and enemies', then the rest's; then by kind; then by size;
	/// the latest first, then by what they are of. Its side's losses are left out, but for its own country's surrender or
	/// annexation, which no paper of it could leave out.
	/// </summary>
	public List<CWikiPaperStory> Edit(IEnumerable<CWikiPaperStory> stories) => stories
		.Select(s => (Story: s, Verdict: Judge(s)))
		.Where(x => x.Verdict != EWikiPaperVerdict.Loss || Own(x.Story))
		.OrderBy(x => x.Story.Tier <= CWikiPaperDesk.Gravest ? 0 : 1)
		.ThenBy(x => x.Verdict == EWikiPaperVerdict.Success ? 0 : 1)
		.ThenBy(x => Nearness(x.Story))
		.ThenBy(x => x.Story.Tier)
		.ThenByDescending(x => x.Story.Size)
		.ThenByDescending(x => x.Story.Hour)
		.ThenBy(x => x.Story.Kind)
		.ThenBy(x => x.Story.Id)
		.ThenBy(x => x.Story.Row)
		.Select(x => x.Story)
		.ToList();

	/// <summary>Whether a story is the paper's own country's surrender or annexation: printed, though its side lost by it.</summary>
	public bool Own(CWikiPaperStory story) =>
		story.Kind is EWikiPaperStory.Surrender or EWikiPaperStory.Annexed && story.Losers.Contains(Tag);
}
