using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The event or decision a change the record tells by its kind alone - a war left by a script's effect, land released or
/// handed over - was the work of, as "the event X" or "the decision Y", linked where it has a page
/// (<c>docs/mechanics/wiki.md</c>, section 4). The record keeps how a war was left or a province changed owner, and the
/// events and decisions that ran, but not which ran what; so of the events fired or answered in that very hour, and the
/// decisions taken then, those are found whose effects that ran then hold, at any depth, an effect that does such a
/// change. An event's are its immediate ones in the hour it fired and the option chosen in the hour it was answered; where
/// the record holds no answer to one fired that hour, every option must hold it, for which was chosen is not known. First
/// those of the two parties; where nothing of theirs did it, those of any country's that hold the fallback's effects, where
/// one is given. Where a country is <c>named</c>, an effect that names a country by its tag must name that one - an effect
/// that names it by a scope's word (<c>THIS</c>, <c>FROM</c>) is taken. Null where the record names none, or more than one:
/// the script is not guessed at.
/// </summary>
public static class CWikiScriptCause
{
	public static List<CWikiRun>? Of(CWikiRecord r, long hour, string country, string by, IReadOnlyCollection<string> keywords,
		IReadOnlyCollection<string>? fallback = null, string? named = null)
	{
		bool Has(IEnumerable<CEffect> effects, string keyword) => effects.Any(e =>
			e.Keyword == keyword && (named is null || CEventScope.Known(e.Argument.Tag) is not { } tag || tag.Value == named) || Has(e.Children, keyword));
		bool Ours(string tag) => tag.Length > 0 && (tag == country || tag == by);
		bool Ran(CEvent e, CWikiEventFiring f, Func<IEnumerable<CEffect>, bool> leaves)
		{
			if (f.Hour == hour && leaves(e.Immediate.Effects))
			{
				return true;
			}
			bool known = f.Option >= 0 && f.Option < e.Options.Count;
			if (f.Answered == hour && known)
			{
				return leaves(e.Options[f.Option].Effects);
			}
			return f.Hour == hour && f.Answered < 0 && e.Options.Count > 0 && e.Options.All(o => leaves(o.Effects));
		}
		(List<int> Events, List<string> Decisions) Found(Func<string, bool> who, Func<IEnumerable<CEffect>, bool> leaves) => (
			r.EventFirings()
				.Where(pair => r.EventOf(pair.Key) is { } e && pair.Value.Any(f => who(f.Country) && (f.Hour == hour || f.Answered == hour) && Ran(e, f, leaves)))
				.Select(pair => pair.Key).ToList(),
			r.DecisionTakings()
				.Where(pair => pair.Value.Any(t => who(t.Country) && t.Hour == hour) && r.DecisionOf(pair.Key) is { } d && leaves(d.Effects))
				.Select(pair => pair.Key).ToList());
		var (events, decisions) = Found(Ours, effects => keywords.Any(k => Has(effects, k)));
		if (events.Count + decisions.Count == 0 && fallback is not null)
		{
			(events, decisions) = Found(_ => true, effects => fallback.Any(k => Has(effects, k)));
		}
		if (events.Count + decisions.Count != 1)
		{
			return null;
		}
		return events.Count == 1
			? r.Words.Runs("WIKI_THE_EVENT", "the event $E$", ("E", CWikiEventPage.Link(r, events[0])))
			: r.Words.Runs("WIKI_THE_DECISION", "the decision $D$", ("D", CWikiDecisionPage.Link(r, decisions[0])));
	}
}
