using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agents;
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

	/// <summary>By country and month, added up over its midnights: the divisions, those on the move, the line's positions beside an enemy's land unit, and those of them nobody stands in.</summary>
	private readonly SortedDictionary<(string Tag, int Year, int Month), (long Days, long Divisions, long Moving, long Faced, long Empty)> _months = new();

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

	/// <summary>Called at each midnight.</summary>
	public void Midnight(CGameState state)
	{
		foreach (CCountry country in _tags.Select(tag => state.Country(new CCountryTag(tag))).OfType<CCountry>())
		{
			List<CUnit> divisions = country.AllUnits().Where(unit => unit.Kind == EUnitKind.Division && !unit.IsRemoved).ToList();
			List<CPosition> faced = country.UnitAi.Agents.Where(agent => agent.FrontierAtWar).SelectMany(agent => agent.LinePositions)
				.Where(position => position.Want > 0 && CSectorRelief.HasEnemyBeside(state, country, position.Province)).ToList();
			var key = (country.Tag.Value, state.Date.Year, state.Date.Month);
			var sum = _months.GetValueOrDefault(key);
			_months[key] = (sum.Days + 1, sum.Divisions + divisions.Count, sum.Moving + divisions.Count(unit => unit.IsMoving), sum.Faced + faced.Count,
				sum.Empty + faced.Count(position => !state.Positions.Of(position.Province).Any(unit => unit.Kind == EUnitKind.Division)));
		}
	}

	public void Print(CGameState state)
	{
		Console.WriteLine("at the midnights of each month: divisions, on the move; positions of the line beside an enemy's units, with no division in them:");
		foreach (((string tag, int year, int month), (long days, long divisions, long moving, long faced, long empty)) in _months)
		{
			Console.WriteLine($"  {tag} {year}.{month}: {divisions / days} divisions, {100.0 * moving / Math.Max(1, divisions):0.0}% moving; {faced / days} positions, {100.0 * empty / Math.Max(1, faced):0.0}% empty");
		}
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
			var roles = new SortedDictionary<string, int>();
			void Role(string role) => roles[role] = roles.GetValueOrDefault(role) + 1;
			foreach (CAgent agent in country.UnitAi.Agents.Where(agent => agent.Unit is not null))
			{
				var home = new CSectorHomes(state, agent.Unit!);
				HashSet<int> positions = agent.LinePositions.Select(position => position.Province).ToHashSet();
				foreach (CUnit unit in agent.Land.Where(unit => unit.Kind == EUnitKind.Division && !unit.IsRemoved))
				{
					int place = CAgentUnits.DestinationOrPlace(unit);
					string role = CArmyRole.Of(unit) == CArmyRole.Garrison ? "garrison brigades" : unit.IsGarrison ? "kept as garrisons" : unit.IsHeldBack ? "held back"
						: !positions.Contains(place) ? "elsewhere" : "line";
					Role(role == "garrison brigades" ? role : role + ", " + (home.Distance(unit, place) switch { 0 => "at home", <= 100 => "to 100 km off", <= 400 => "to 400 km off", _ => "over 400 km off" }));
				}
			}
			Console.WriteLine($"  {country.Tag}: " + string.Join(", ", roles.Select(role => $"{role.Key} {role.Value}")));
			var bound = country.UnitAi.Agents.Where(agent => agent.Unit is not null && agent.DivisionNeed > 0).ToList();
			Console.WriteLine($"  {country.Tag}: {bound.Count} theatres that need divisions, {bound.Count(a => 2 * a.DivisionCount < a.DivisionNeed)} with under half, "
				+ $"short {bound.Sum(a => Math.Max(0, a.DivisionNeed - a.DivisionCount))} in all - " + string.Join(" ", bound.Select(a => $"{a.DivisionCount}/{a.DivisionNeed}")));
		}
	}
}
