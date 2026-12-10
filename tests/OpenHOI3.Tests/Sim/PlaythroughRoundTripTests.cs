using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Saves;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Rules;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The playthrough record comes back row for row through a save and a load, every table of it
/// (<c>docs/mechanics/playthrough.md</c>, section 5): rows in two years of each table, texts and figures of either sign,
/// written, read back and written again word for word; and an older save's year of fewer columns - <c>decision</c>'s two,
/// from before its <c>by</c> - read with nought in the column it lacks, written of all three, and so the same from then
/// on. The first writing of such a save is the only one not word for word, which the savegame tool's <c>playthrough</c>
/// tells table by table.
/// </summary>
public class PlaythroughRoundTripTests
{
	private static CGameState World()
	{
		CGameState state = ScriptWorld.State();
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		state.Playthrough.Start(state);
		state.Playthrough.Clear();
		return state;
	}

	private static string Written(CGameState state)
	{
		var writer = new CSaveTextWriter();
		CSavePlaythrough.Write(writer, state);
		return writer.Text;
	}

	private static CGameState Loaded(string text)
	{
		CGameState loaded = World();
		var report = new CSaveReport();
		CSavePlaythrough.Read(loaded, ClausewitzParser.Parse(text).Children.Single(node => node.Key == CSavePlaythrough.Key), report);
		Assert.Empty(report.UnreadKeys);
		return loaded;
	}

	/// <summary>Each table's rows as words, a text by its own letters: what a load has to give back.</summary>
	private static Dictionary<string, List<string>> Rows(CPlaythrough record) => record.Tables.ToDictionary(table => table.Name,
		table => Enumerable.Range(0, table.Count).Select(row => table.Hours[row] + " " + string.Join(" ",
			Enumerable.Range(0, table.Columns.Length).Select(column => table.IsText[column]
				? "\"" + record.Texts.Text(table[row, column]) + "\"" : table[row, column].ToString()))).ToList());

	[Fact]
	public void Every_table_comes_back_row_for_row_and_is_written_again_word_for_word()
	{
		CGameState state = World();
		CPlaythrough record = state.Playthrough;
		long first = 1940 * CSaveCombatReports.HoursInYear + 100;
		foreach (CPlaythroughTable table in record.Tables)
		{
			// Two rows in one year and one in the next; a figure of each sign, a text of each column's own.
			foreach ((long hour, int n) in new[] { (first, 1), (first + 5, 2), (first + CSaveCombatReports.HoursInYear, 3) })
			{
				table.Add(hour, Enumerable.Range(0, table.Columns.Length).Select(column => table.IsText[column]
					? record.Texts.Of($"{table.Name}_{table.Columns[column]}_{n}") : (column % 2 == 0 ? 1 : -1) * (column * 1000 + n)).ToArray());
			}
		}
		// Pacts kept from the first hour, as a record that has pact rows keeps them (a save without says it from its rows).
		record.Pacts.Reopen(first);
		string written = Written(state);

		CGameState loaded = Loaded(written);
		Dictionary<string, List<string>> before = Rows(record), after = Rows(loaded.Playthrough);
		foreach (CPlaythroughTable table in record.Tables)
		{
			Assert.Equal(3, after[table.Name].Count);
			Assert.Equal(before[table.Name], after[table.Name]);
		}
		Assert.Equal(written, Written(loaded));
	}

	[Fact]
	public void An_older_saves_decisions_of_two_columns_come_back_with_who_not_known_and_are_the_same_from_then_on()
	{
		// A year as a save from before 5 December 2026 packed it: country and decision, no taker.
		var texts = new CPlaythroughTexts();
		var older = new CPlaythroughTable("decision", "*$country $decision");
		long hour = 1938 * CSaveCombatReports.HoursInYear + 42;
		older.Add(hour, texts.Of("GER"), texts.Of("anschluss_of_austria"));
		older.Add(hour + 7, texts.Of("ITA"), texts.Of("annexation_of_albania"));
		string save = $"{CSavePlaythrough.Key} = {{ decision = {{ y = {{ 1938 2 " +
			$"{CSaveStatistics.Letters(CPlaythroughBlock.Pack(older, 0, 2, texts))} }} }} }}";

		CGameState loaded = Loaded(save);
		var rows = new List<string> { $"{hour} \"GER\" \"anschluss_of_austria\" 0", $"{hour + 7} \"ITA\" \"annexation_of_albania\" 0" };
		Assert.Equal(rows, Rows(loaded.Playthrough)["decision"]);
		Assert.Equal(EDecisionTaker.Unknown, (EDecisionTaker)loaded.Playthrough.TableNamed("decision")![0, 2]);

		// Written again of all three columns, so not the save's words - but its rows, and from then on its words too.
		string written = Written(loaded);
		Assert.DoesNotContain(save.Split(' ')[^4], written);
		CGameState again = Loaded(written);
		Assert.Equal(rows, Rows(again.Playthrough)["decision"]);
		Assert.Equal(written, Written(again));
	}
}
