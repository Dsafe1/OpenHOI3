using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Sim.Research;

/// <summary>
/// Whether a country may research the next level of each technology (<see cref="CResearch.MayResearchNext"/>), kept over
/// one run of its tech minister's script, which asks it of every technology again at each of its passes - BlackICE's six
/// passes a run, 7,050 asks of the same 1,175 technologies. Nothing an answer reads changes while the run lasts: a script
/// only reads the game and posts, what it posts runs after it, and what runs beside it writes nothing a condition reads
/// (<c>docs/mechanics/ministers.md</c>, *Ours*; <c>docs/performance.md</c>, section 29). Made for one run, dropped at its
/// end and never handed to another thread. Where what is kept is checked (<see cref="CGameState.CheckKept"/>), every ask
/// is worked out again and set beside the kept answer, and every kept answer again at the run's end (<see cref="Check"/>),
/// a difference thrown there - outside the script, which a C# exception must not cross.
/// </summary>
public sealed class CResearchKept
{
	private readonly CGameState _state;
	private readonly Dictionary<CTechnology, bool> _answers = new(ReferenceEqualityComparer.Instance);
	private string? _differed;

	public CResearchKept(CGameState state, CCountry country)
	{
		_state = state;
		Country = country;
	}

	/// <summary>The country whose minister's run this is.</summary>
	public CCountry Country { get; }

	/// <summary><see cref="CResearch.MayResearchNext"/> for <see cref="Country"/>: worked out at the first ask, kept after.</summary>
	public bool MayResearchNext(CTechnology technology)
	{
		if (!_answers.TryGetValue(technology, out bool answer))
		{
			answer = CResearch.MayResearchNext(_state, Country, technology);
			_answers.Add(technology, answer);
		}
		else if (_state.CheckKept && _differed is null && CResearch.MayResearchNext(_state, Country, technology) != answer)
		{
			_differed = $"{Country.Tag} may research {technology.Name}: kept {answer}, worked out {!answer}";
		}
		return answer;
	}

	/// <summary>How many technologies have an answer kept.</summary>
	public int Count => _answers.Count;

	/// <summary>
	/// Where what is kept is checked, at the run's end: every kept answer worked out again, and the first that differed -
	/// at an ask or now - thrown.
	/// </summary>
	public void Check()
	{
		if (!_state.CheckKept)
		{
			return;
		}
		foreach ((CTechnology technology, bool answer) in _answers)
		{
			if (_differed is null && CResearch.MayResearchNext(_state, Country, technology) != answer)
			{
				_differed = $"{Country.Tag} may research {technology.Name}: kept {answer}, worked out at the run's end {!answer}";
			}
		}
		if (_differed is not null)
		{
			throw new InvalidOperationException("the tech minister's kept answer differs: " + _differed);
		}
	}
}
