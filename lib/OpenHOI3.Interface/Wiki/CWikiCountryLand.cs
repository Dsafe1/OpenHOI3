using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// How a country came into being and went out of it, as the record tells it (<c>docs/mechanics/wiki.md</c>, section 4,
/// <i>Country</i>): a country is while it owns a province, so its steps are the changes of owner (<c>province_owner</c>)
/// that gave it land where it held none, and that took the last of it - each with how (<see cref="ESettlement"/>), the
/// other country, and the event or decision that did it where the record tells which (<see cref="CWikiScriptCause"/>).
/// What each country owned as the record began is each province's first change's "from", or its owner now where it never
/// changed hands, as <see cref="CWikiRecord.Formed"/> reads it. Its lead's sentences, its history's entries and its
/// infobox's rows are made here.
/// </summary>
public static class CWikiCountryLand
{
	/// <summary>What the record tells of every country's land: those that held some as it began, and each one's steps.</summary>
	internal sealed class CHeld
	{
		public HashSet<string> AtStart { get; } = new();

		public Dictionary<string, List<CWikiLandStep>> Steps { get; } = new();
	}

	/// <summary>A country's steps into land and out of it, in time order, to the page's hour.</summary>
	public static IReadOnlyList<CWikiLandStep> Steps(CWikiRecord r, string tag) =>
		Held(r).Steps.TryGetValue(tag, out var steps) ? steps : new List<CWikiLandStep>();

	/// <summary>Whether a country owned land as the record began.</summary>
	public static bool HeldAtStart(CWikiRecord r, string tag) => Held(r).AtStart.Contains(tag);

	private static CHeld Held(CWikiRecord r) => r.Land(Read);

	private static CHeld Read(CWikiRecord r)
	{
		var held = new CHeld();
		CPlaythroughTable whole = r.Full("province_owner");
		int province = CWikiRecord.C(whole, "province"), from = CWikiRecord.C(whole, "from"), to = CWikiRecord.C(whole, "to");
		// Each province's owner as the record began: its first change's "from", else its owner now.
		var first = new Dictionary<int, string>();
		for (int row = 0; row < whole.Count; row++)
		{
			first.TryAdd(whole[row, province], r.Text(whole[row, from]));
		}
		var count = new Dictionary<string, int>();
		for (int id = 1; id < r.State.Provinces.Count; id++)
		{
			string owner = first.TryGetValue(id, out string? was) ? was : r.State.Province(id).Owner?.Value ?? "";
			if (owner.Length > 0)
			{
				count[owner] = count.GetValueOrDefault(owner) + 1;
			}
		}
		held.AtStart.UnionWith(count.Keys);
		// Then each change to the page's hour: a country's first province from none, and its last lost.
		CPlaythroughTable owners = r.T("province_owner");
		int how = CWikiRecord.C(owners, "how");
		for (int row = 0; row < owners.Count; row++)
		{
			string giver = r.Text(owners[row, from]), taker = r.Text(owners[row, to]);
			var settled = (ESettlement)owners[row, how];
			if (giver.Length > 0 && (count[giver] = count.GetValueOrDefault(giver) - 1) == 0)
			{
				Add(held, giver, new CWikiLandStep(owners.Hours[row], false, row, settled, taker));
			}
			if (taker.Length > 0 && (count[taker] = count.GetValueOrDefault(taker) + 1) == 1)
			{
				Add(held, taker, new CWikiLandStep(owners.Hours[row], true, row, settled, giver));
			}
		}
		return held;
	}

	private static void Add(CHeld held, string tag, CWikiLandStep step)
	{
		if (!held.Steps.TryGetValue(tag, out var steps))
		{
			held.Steps[tag] = steps = new List<CWikiLandStep>();
		}
		steps.Add(step);
	}

	/// <summary>
	/// The effects a script gives or takes land by, for each way, which the event or decision that did it must hold: a
	/// release (<c>release</c>, <c>release_vassal</c>), a province handed over (<c>secede_province</c>), an annexation
	/// (<c>inherit</c>), a puppet made (<c>create_vassal</c>). A peace, a capitulation and a way not known are no script's.
	/// </summary>
	private static string[]? Effects(ESettlement how) => how switch
	{
		ESettlement.Release => new[] { "release", "release_vassal" },
		ESettlement.Script => new[] { "secede_province" },
		ESettlement.Annexation => new[] { "inherit", "surrender_inherit" },
		ESettlement.Puppet => new[] { "create_vassal" },
		_ => null,
	};

	/// <summary>
	/// The event or decision that did a step, "the event X", where the record tells which; else null. Its effect must name
	/// the country it is about where it names one by its tag: a release and a province handed over the one given land, an
	/// annexation and a puppet made the one annexed or made a puppet - so that of the Soviet Union's three answers to the
	/// Baltic ultimatum in one hour, each inheriting one of the three, Estonia's is Estonia's.
	/// </summary>
	public static List<CWikiRun>? Script(CWikiRecord r, string tag, CWikiLandStep step)
	{
		if (Effects(step.How) is not { } effects)
		{
			return null;
		}
		bool gainerNamed = step.How is ESettlement.Release or ESettlement.Script;
		string named = gainerNamed == step.Gained ? tag : step.Other;
		return CWikiScriptCause.Of(r, step.Hour, tag, step.Other, effects, named: named);
	}

	/// <summary>" by the event X", where the record tells which script did a step; else nothing.</summary>
	private static List<CWikiRun> By(CWikiRecord r, string tag, CWikiLandStep step) =>
		Script(r, tag, step) is { } script ? r.Words.Runs("WIKI_LAND_BY", " by $S$", ("S", script)) : new List<CWikiRun>();

	/// <summary>
	/// " through the event X": the script an annexation of a country in an hour, by another, was the work of, where the
	/// record tells which - the one that took the last of its land in that hour, an annexation's or a script's handing it
	/// over; else, where its land was gone before, the one that annexed it then (<c>inherit</c>; the base game's Soviet
	/// answer to the Baltic ultimatum, whose own event had handed the land over earlier that day). Nothing where it tells none.
	/// </summary>
	public static List<CWikiRun> AnnexedThrough(CWikiRecord r, string tag, long hour, string by)
	{
		CWikiLandStep? loss = Steps(r, tag).LastOrDefault(s => !s.Gained && s.Hour == hour);
		List<CWikiRun>? script = loss is not null ? Script(r, tag, loss) : CWikiScriptCause.Of(r, hour, tag, by, Effects(ESettlement.Annexation)!, named: tag);
		return script is null ? new List<CWikiRun>() : r.Words.Runs("WIKI_LAND_THROUGH", " through $S$", ("S", script));
	}

	/// <summary>
	/// Whether a loss is told by the annexation of the country that followed it, which the history and the fate tell: one
	/// in its very hour, or later that day through the same script (<see cref="AnnexedThrough"/>) - BlackICE's event that
	/// hands Luxembourg's land to Germany and annexes it, the land in one hour and the country in the next.
	/// </summary>
	private static bool ToldByAnnexation(CWikiRecord r, string tag, CWikiLandStep loss)
	{
		CPlaythroughTable annexed = r.T("annexed");
		int code = r.Record.Texts.Find(tag);
		if (code == 0)
		{
			return false;
		}
		const long day = CGameState.HoursPerDay;
		string? script = null;
		foreach (int row in annexed.Where(CWikiRecord.C(annexed, "country"), code, loss.Hour, (loss.Hour / day + 1) * day))
		{
			if (annexed.Hours[row] == loss.Hour)
			{
				return true;
			}
			script ??= Script(r, tag, loss) is { } runs ? Said(r.Words.Runs("WIKI_LAND_THROUGH", " through $S$", ("S", runs))) : "";
			if (script.Length > 0 && Said(AnnexedThrough(r, tag, annexed.Hours[row], r.Text(annexed[row, CWikiRecord.C(annexed, "by")]))) == script)
			{
				return true;
			}
		}
		return false;
	}

	private static string Said(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(run => run.Text));

	/// <summary>
	/// The lead's sentences of its coming and going, each with its full stop: "It held no land as the game began, and came
	/// into being on 3 March 1946, when it was released from France by the event Syria Gains Independence."; "It was annexed
	/// by Germany on 26 March 1939."; "It was restored on ...". The loss the lead already tells - the annexation that ended
	/// a country gone (<paramref name="toldEnd"/>, its hour, -1 for none), by whatever step its land went in that hour, or
	/// earlier that day through the same script - is left out.
	/// </summary>
	public static List<List<CWikiRun>> Lead(CWikiRecord r, string tag, long toldEnd)
	{
		CWikiWords w = r.Words;
		var sentences = new List<List<CWikiRun>>();
		bool lost = HeldAtStart(r, tag);
		bool formed = false;
		foreach (CWikiLandStep step in Steps(r, tag))
		{
			var date = ("DATE", Plain(w.Date(step.Hour)));
			if (step.Gained)
			{
				List<CWikiRun> how = Gaining(r, tag, step);
				sentences.Add(!formed && !lost
					? (r.BeganLate
						? w.Runs("WIKI_LAND_FORMED_LATE", "It held no land as the record began, and came into being on $DATE$, $HOW$.", date, ("HOW", how))
						: w.Runs("WIKI_LAND_FORMED", "It held no land as the game began, and came into being on $DATE$, $HOW$.", date, ("HOW", how)))
					: w.Runs("WIKI_LAND_RESTORED", "It was restored on $DATE$, $HOW$.", date, ("HOW", how)));
				formed = true;
			}
			else
			{
				lost = true;
				if (step.Hour != toldEnd && !(toldEnd >= 0 && ToldByAnnexation(r, tag, step)))
				{
					// Its land gone earlier on the day it was annexed - by an event of its own, before the annexer's: so said.
					bool thatDay = toldEnd > step.Hour && toldEnd / CGameState.HoursPerDay == step.Hour / CGameState.HoursPerDay;
					sentences.Add(Losing(r, tag, step, thatDay ? Plain(w.Text("WIKI_LAND_EARLIER", "earlier that day"))
						: w.Runs("WIKI_LAND_ON", "on $DATE$", ("DATE", Plain(w.Date(step.Hour))))));
				}
			}
		}
		return sentences;
	}

	/// <summary>How it came into land, a clause: "when it was released from France by the event X".</summary>
	private static List<CWikiRun> Gaining(CWikiRecord r, string tag, CWikiLandStep step)
	{
		CWikiWords w = r.Words;
		var from = ("FROM", Prose(r, step.Other));
		var by = ("BY", By(r, tag, step));
		if (step.Other.Length == 0)
		{
			return w.Runs("WIKI_LAND_GAINED", "when it gained land$BY$", by);
		}
		return step.How switch
		{
			ESettlement.Release => w.Runs("WIKI_LAND_RELEASED_FROM", "when it was released from $FROM$$BY$", from, by),
			ESettlement.Script => w.Runs("WIKI_LAND_CEDED_TO_IT", "when $FROM$ ceded land to it$BY$", from, by),
			ESettlement.Peace => w.Runs("WIKI_LAND_GAINED_PEACE", "when it gained land from $FROM$ in a peace", from),
			_ => w.Runs("WIKI_LAND_GAINED_FROM", "when it gained land from $FROM$$BY$", from, by),
		};
	}

	/// <summary>
	/// How it lost the last of its land, a sentence: "It was annexed by Germany on 26 March 1939." <paramref name="when"/>:
	/// "on 26 March 1939", or "earlier that day" after the sentence of its annexation.
	/// </summary>
	private static List<CWikiRun> Losing(CWikiRecord r, string tag, CWikiLandStep step, List<CWikiRun> when)
	{
		CWikiWords w = r.Words;
		var to = ("TO", Prose(r, step.Other));
		var at = ("WHEN", when);
		var by = ("BY", By(r, tag, step));
		if (step.Other.Length == 0)
		{
			return w.Runs("WIKI_LAND_LOST_ALL", "It lost the last of its land $WHEN$$BY$.", at, by);
		}
		return step.How switch
		{
			ESettlement.Annexation => w.Runs("WIKI_LAND_LOST_ANNEXED", "It was annexed by $TO$ $WHEN$$THROUGH$.", to, at,
				("THROUGH", Script(r, tag, step) is { } script ? w.Runs("WIKI_LAND_THROUGH", " through $S$", ("S", script)) : new List<CWikiRun>())),
			ESettlement.Peace => w.Runs("WIKI_LAND_LOST_PEACE", "It ceded the last of its land to $TO$ in a peace $WHEN$.", to, at),
			ESettlement.Capitulation => w.Runs("WIKI_LAND_LOST_CAPITULATION", "It lost the last of its land to $TO$ at its capitulation $WHEN$.", to, at),
			ESettlement.Release => w.Runs("WIKI_LAND_LOST_RELEASED", "The last of its land was released as $TO$ $WHEN$$BY$.", to, at, by),
			_ => w.Runs("WIKI_LAND_LOST", "The last of its land passed to $TO$ $WHEN$$BY$.", to, at, by),
		};
	}

	/// <summary>
	/// A step as an entry of its history, or a row of its infobox: "Released from France", "Lost the last of its land to
	/// Germany at its capitulation" - with the script that did it where <paramref name="withScript"/> and the record tells
	/// which. A loss the annexation that followed tells (<see cref="ToldByAnnexation"/>) is none: the history tells each
	/// annexation, and the infobox its fate, already - with the script, where the record tells it (<see cref="AnnexedThrough"/>).
	/// </summary>
	public static List<CWikiRun>? Entry(CWikiRecord r, string tag, CWikiLandStep step, bool withScript)
	{
		CWikiWords w = r.Words;
		var other = ("C", Country(r, step.Other));
		var by = ("BY", withScript ? By(r, tag, step) : new List<CWikiRun>());
		if (step.Gained)
		{
			if (step.Other.Length == 0)
			{
				return w.Runs("WIKI_LAND_ENTRY_GAINED", "Gained land$BY$", by);
			}
			return step.How switch
			{
				ESettlement.Release => w.Runs("WIKI_LAND_ENTRY_RELEASED", "Released from $C$$BY$", other, by),
				ESettlement.Script => w.Runs("WIKI_LAND_ENTRY_CEDED", "Given land by $C$$BY$", other, by),
				ESettlement.Peace => w.Runs("WIKI_LAND_ENTRY_PEACE", "Gained land from $C$ in a peace", other),
				_ => w.Runs("WIKI_LAND_ENTRY_GAINED_FROM", "Gained land from $C$$BY$", other, by),
			};
		}
		if (step.How == ESettlement.Annexation || ToldByAnnexation(r, tag, step))
		{
			return null;
		}
		if (step.Other.Length == 0)
		{
			return w.Runs("WIKI_LAND_ENTRY_LOST_ALL", "Lost the last of its land$BY$", by);
		}
		return step.How switch
		{
			ESettlement.Peace => w.Runs("WIKI_LAND_ENTRY_LOST_PEACE", "Ceded the last of its land to $C$ in a peace", other),
			ESettlement.Capitulation => w.Runs("WIKI_LAND_ENTRY_LOST_CAPITULATION", "Lost the last of its land to $C$ at its capitulation", other),
			ESettlement.Release => w.Runs("WIKI_LAND_ENTRY_LOST_RELEASED", "The last of its land released as $C$$BY$", other, by),
			_ => w.Runs("WIKI_LAND_ENTRY_LOST", "Lost the last of its land to $C$$BY$", other, by),
		};
	}

	/// <summary>
	/// Its infobox's rows of this: "Formed" for one that held no land as the record began, its first coming into land;
	/// "Restored" for one standing that lost all its land and came into it again, the last such. Each as its history's entry
	/// without the script, and the day: "Released from France, 3 March 1946".
	/// </summary>
	public static List<CWikiInfoRow> Infobox(CWikiRecord r, string tag, bool exists)
	{
		CWikiWords w = r.Words;
		var rows = new List<CWikiInfoRow>();
		IReadOnlyList<CWikiLandStep> steps = Steps(r, tag);
		CWikiLandStep? formed = HeldAtStart(r, tag) ? null : steps.FirstOrDefault(s => s.Gained);
		if (formed is not null && Entry(r, tag, formed, false) is { } forming)
		{
			rows.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_FORMED", "Formed"), Value = Join(forming, Plain(", " + w.Date(formed.Hour))) });
		}
		CWikiLandStep? restored = exists ? steps.LastOrDefault(s => s.Gained && s != formed) : null;
		if (restored is not null && Entry(r, tag, restored, false) is { } restoring)
		{
			rows.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_RESTORED", "Restored"), Value = Join(restoring, Plain(", " + w.Date(restored.Hour))) });
		}
		return rows;
	}

	/// <summary>
	/// The fate of a country gone that the record does not tell as annexed: its last loss, as its history's entry, and the
	/// day - "Ceded the last of its land to the Soviet Union in a peace, 13 March 1940"; null where it tells none.
	/// </summary>
	public static List<CWikiRun>? Fate(CWikiRecord r, string tag)
	{
		CWikiLandStep? last = Steps(r, tag).LastOrDefault();
		return last is { Gained: false } && Entry(r, tag, last, false) is { } entry ? Join(entry, Plain(", " + r.Words.Date(last.Hour))) : null;
	}
}
