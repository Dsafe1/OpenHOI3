using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Interface.Text;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Interface.Screens;

/// <summary>What the map says while seas are marked, every line a key of the mod's. See <c>docs/mechanics/ownconvoys.md</c>, section 7.</summary>
public static class CSeaMarkText
{
	/// <summary>The strip with the brushes, and the question before a mark that would stop convoys: both the mod's.</summary>
	public const string SeasName = "openhoi_convoy_seas";
	public const string WarningName = "openhoi_convoy_warning";

	/// <summary>How many convoys are named before the rest is only counted.</summary>
	private const int Named = 5;

	/// <summary>And how many that pass a sea.</summary>
	private const int NamedPassing = 3;

	private static string Fill(Func<string, string> localise, string name, params (string Key, string Value)[] values) =>
		CTextTemplate.Fill(COwnConvoyText.Say(localise, name), values);

	private static string Number(int number) => number.ToString(CultureInfo.InvariantCulture);

	/// <summary>What to do, how many seas are marked, and where seas are darkened why.</summary>
	public static string Hint(Func<string, string> localise, CSeaMarking seas, bool darkened = false)
	{
		int never = seas.Marks.Values.Count(mark => mark == ESeaMark.Never);
		return COwnConvoyText.Say(localise, seas.Brush == ESeaMark.None ? "SEAS_RUB_OUT" : "SEAS_PAINT") + "\n"
			+ Fill(localise, "SEAS_MARKED", ("AVOID", Number(seas.Marks.Count - never)), ("NEVER", Number(never)))
			+ (darkened ? "\n" + COwnConvoyText.Say(localise, "SEAS_DARK") : "");
	}

	/// <summary>How many seas the box being drawn holds.</summary>
	public static string InBox(Func<string, string> localise, int count) => Fill(localise, "SEAS_IN_BOX", ("NUM", Number(count)));

	/// <summary>A sea pointed at: its name, its mark, why it is dangerous where it is, and our convoys that pass it.</summary>
	/// <param name="danger">What makes it dangerous (<see cref="CConvoyDrawing.DangerFrom"/>).</param>
	public static string AtPointer(Func<string, string> localise, CGameState state, CCountry country, (bool Harbour, bool Met) danger, int sea)
	{
		if (sea <= 0 || sea >= state.Provinces.Count || !CSeaMarks.CanMark(state.Province(sea)))
		{
			return "";
		}
		var lines = new List<string>
		{
			"§Y" + state.Province(sea).Name + "§!",
			COwnConvoyText.Say(localise, CSeaMarks.At(state, country.Tag, sea) switch
			{
				ESeaMark.Avoid => "SEA_AVOID",
				ESeaMark.Never => "SEA_NEVER",
				_ => "SEA_OPEN",
			}),
		};
		if (danger.Harbour || danger.Met)
		{
			lines.Add(Fill(localise, "SEA_DANGER", ("DANGER", string.Join(", ", new[] { danger.Harbour ? "SEA_DANGER_HARBOUR" : "", danger.Met ? "SEA_DANGER_MET" : "" }
				.Where(key => key.Length > 0).Select(key => COwnConvoyText.Say(localise, key))))));
		}
		List<CConvoy> passing = country.Convoys.Where(convoy => convoy.Path.Contains(sea)).ToList();
		if (passing.Count > 0)
		{
			lines.Add(Fill(localise, "SEA_CONVOYS", ("NUM", Number(passing.Count))));
			lines.AddRange(List(localise, state, passing, NamedPassing));
		}
		return string.Join("\n", lines);
	}

	/// <summary>Which convoys a mark would stop, the first few by name, and how many it would send to another harbour.</summary>
	public static string Warning(Func<string, string> localise, CGameState state, IReadOnlyList<CConvoy> stopped, int elsewhere = 0) =>
		Fill(localise, "STOPS", ("NUM", Number(stopped.Count))) + "\n" + string.Join("\n", List(localise, state,
			// Supplies first: what they stop for starves.
			stopped.OrderBy(convoy => convoy.IsSupply ? 0 : convoy.IsTrade || convoy.IsLendLease ? 2 : 1).ToList(), Named))
			+ "\n" + COwnConvoyText.Say(localise, "STOPS_WHAT")
			+ (elsewhere == 0 ? "" : "\n" + Fill(localise, "STOPS_ELSEWHERE", ("NUM", Number(elsewhere))));

	/// <summary>
	/// The first few by name and the rest counted. Convoys that read the same - two trades between the same harbours - are one
	/// line with their number, where the mod words it; otherwise a line each.
	/// </summary>
	private static IEnumerable<string> List(Func<string, string> localise, CGameState state, IReadOnlyList<CConvoy> convoys, int named)
	{
		bool merges = COwnConvoyText.IsWorded(localise, "SEA_SAME");
		var lines = new List<(string Line, int Count)>();
		foreach (CConvoy convoy in convoys)
		{
			string line = Fill(localise, convoy.IsTrade || convoy.IsLendLease ? "SEA_TRADE" : convoy.IsSupply ? "SEA_SUPPLY" : "SEA_RESOURCES",
				("WAY", COwnConvoyText.Way(localise, state, convoy.Start, convoy.End)));
			int at = merges ? lines.FindIndex(one => one.Line == line) : -1;
			if (at < 0)
			{
				lines.Add((line, 1));
			}
			else
			{
				lines[at] = (line, lines[at].Count + 1);
			}
		}
		foreach ((string line, int count) in lines.Take(named))
		{
			yield return count == 1 ? line : Fill(localise, "SEA_SAME", ("CONVOY", line), ("NUM", Number(count)));
		}
		int more = lines.Skip(named).Sum(one => one.Count);
		if (more > 0)
		{
			yield return Fill(localise, "AND_MORE", ("NUM", Number(more)));
		}
	}
}
