using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

/// <summary>
/// How often each of the AI's passes takes a division from its corps, by itself, and how often it moves a corps whole
/// (<c>docs/mechanics/sectors.md</c>, section 6). For <see cref="CHeadlessTrial"/>'s <c>attaches=</c>.
/// </summary>
internal sealed class CAttachCount
{
	private readonly string[] _tags;
	private readonly SortedDictionary<(string Tag, string Pass), (int Divisions, int Corps)> _counts = new();

	/// <summary>How often each unit was moved to another theatre by the balance.</summary>
	private readonly Dictionary<CUnit, int> _balanced = new();

	public CAttachCount(string[] tags)
	{
		_tags = tags;
	}

	/// <summary>Called by countries' passes side by side.</summary>
	public void Count(CUnit unit, CUnit to, string pass)
	{
		bool division = unit.Kind == EUnitKind.Division && unit.Parent?.Kind == EUnitKind.Corps && !ReferenceEquals(unit.Parent, to);
		if (!division && unit.Kind != EUnitKind.Corps)
		{
			return;
		}
		lock (_counts)
		{
			if (to.Kind == EUnitKind.Theatre && pass.Contains("balance", StringComparison.Ordinal))
			{
				_balanced[unit] = _balanced.GetValueOrDefault(unit) + 1;
			}
			foreach (string tag in _tags.Where(t => t == unit.Owner.Value).Append("all"))
			{
				(int divisions, int corps) = _counts.GetValueOrDefault((tag, pass));
				_counts[(tag, pass)] = (divisions + (division ? 1 : 0), corps + (division ? 0 : 1));
			}
		}
	}

	public void Print(CGameState state)
	{
		Console.WriteLine("divisions taken from their corps, and corps moved whole, by the pass that did it:");
		foreach (((string tag, string pass), (int divisions, int corps)) in _counts)
		{
			Console.WriteLine($"  {tag} {pass}: {divisions} divisions, {corps} corps");
		}
		foreach (var owner in _balanced.GroupBy(entry => entry.Key.Owner.Value).Where(group => _tags.Contains(group.Key)))
		{
			Console.WriteLine($"  {owner.Key}: the balance moved {owner.Count()} divisions and corps, {owner.Average(entry => entry.Value):0.0} times each, "
				+ $"{owner.Count(entry => entry.Value > 2)} more than twice, one {owner.Max(entry => entry.Value)} times");
		}
		foreach (CCountry country in _tags.Select(tag => state.Country(new CCountryTag(tag))).OfType<CCountry>())
		{
			var bound = country.UnitAi.Agents.Where(agent => agent.Unit is not null && agent.DivisionNeed > 0).ToList();
			Console.WriteLine($"  {country.Tag}: {bound.Count} theatres that need divisions, {bound.Count(a => 2 * a.DivisionCount < a.DivisionNeed)} with under half, "
				+ $"short {bound.Sum(a => Math.Max(0, a.DivisionNeed - a.DivisionCount))} in all - " + string.Join(" ", bound.Select(a => $"{a.DivisionCount}/{a.DivisionNeed}")));
		}
	}
}
