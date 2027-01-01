using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;

/// <summary>
/// For <c>headless ... watchmarks</c>: every change of a country's marked seas and of the convoys it holds as its own, a line
/// a country and midnight, and at the end how often a mark or a hold came back within three months of being taken off - the
/// coming and going an AI should not show (<c>docs/mechanics/ownconvoys.md</c>, section 9). It only looks.
/// </summary>
internal sealed class CConvoyMarksWatch
{
	private const int Soon = 90;

	private readonly Dictionary<(string Tag, string What), bool> _held = new();
	private readonly Dictionary<(string Tag, string What), int> _gone = new();
	private readonly SortedDictionary<string, (int On, int Off, int Back)> _counts = new(StringComparer.Ordinal);

	private readonly SortedDictionary<string, (int Raids, int Off, int Transports, int Escorts)> _guarded = new(StringComparer.Ordinal);

	/// <summary>Counts, from now on, the raids on convoys held with a number of escorts: those beaten off, and what the others sank.</summary>
	public CConvoyMarksWatch(CGameState state)
	{
		state.ConvoyRaidMessaged += message =>
		{
			bool off = message.Type == CConvoyRaidMessage.TooStrong;
			if ((!off && message.Type != CConvoyRaidMessage.Lost) || state.Country(off ? message.Second : message.Told) is not { } owner
				|| !owner.Convoys.Exists(convoy => convoy.IsOwn && convoy.KeepEscorts > 0 && convoy.Start == message.ConvoyStart && convoy.End == message.ConvoyEnd))
			{
				return;
			}
			(int raids, int beaten, int transports, int escorts) = _guarded.GetValueOrDefault(owner.Tag.Value);
			_guarded[owner.Tag.Value] = (raids + 1, beaten + (off ? 1 : 0), transports + (off ? 0 : message.Transports), escorts + (off ? 0 : message.Escorts));
		};
	}

	public void Midnight(CGameState state)
	{
		int today = (int)(state.TotalHours / CGameState.HoursPerDay);
		foreach (CCountry country in state.Countries)
		{
			string tag = country.Tag.Value;
			var now = country.SeaMarks.Select(mark => $"{mark.Value} {mark.Key}")
				.Concat(country.Convoys.Where(convoy => convoy.IsOwn).Select(convoy => $"own {convoy.Id}")).ToHashSet();
			List<string> on = now.Where(what => !_held.GetValueOrDefault((tag, what))).ToList();
			List<string> off = _held.Where(held => held.Key.Tag == tag && held.Value && !now.Contains(held.Key.What)).Select(held => held.Key.What).ToList();
			if (on.Count + off.Count == 0)
			{
				continue;
			}
			int back = on.Count(what => _gone.TryGetValue((tag, what), out int day) && today - day <= Soon);
			foreach (string what in on)
			{
				_held[(tag, what)] = true;
			}
			foreach (string what in off)
			{
				_held[(tag, what)] = false;
				_gone[(tag, what)] = today;
			}
			(int a, int b, int c) = _counts.GetValueOrDefault(tag);
			_counts[tag] = (a + on.Count, b + off.Count, c + back);
			Console.WriteLine($"MARKS {state.Date} {tag}: {on.Count} on, {off.Count} off, {back} of them back again; now {country.SeaMarks.Count(mark => mark.Value == ESeaMark.Avoid)} avoided, "
				+ $"{country.SeaMarks.Count(mark => mark.Value == ESeaMark.Never)} never, {country.Convoys.Count(convoy => convoy.IsOwn)} own");
		}
	}

	public void End()
	{
		foreach ((string tag, (int raids, int off, int transports, int escorts)) in _guarded)
		{
			Console.WriteLine($"GUARDED convoys of {tag}: {raids} raids told of, {off} beaten off, the others sank {transports} transports and {escorts} escorts");
		}
		foreach ((string tag, (int on, int off, int back)) in _counts)
		{
			Console.WriteLine($"MARKS in all, {tag}: {on} on, {off} off, {back} back within three months");
		}
	}
}
