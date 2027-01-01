using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Modifiers;
using Xunit;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// Modifiers that share one list of their kinds (<c>docs/performance.md</c>, section 52), set beside plain lists of their
/// own: a change of one must show in that one alone.
/// </summary>
public class SharedKindsTests
{
	private static void Give(List<(string Kind, long Value)> plain, string kind, long value, bool add)
	{
		int at = plain.FindIndex(row => string.Equals(row.Kind, kind, StringComparison.OrdinalIgnoreCase));
		if (at < 0)
		{
			plain.Add((kind, value));
		}
		else
		{
			plain[at] = (plain[at].Kind, add ? plain[at].Value + value : value);
		}
	}

	private static void AssertSame(CModifier modifier, List<(string Kind, long Value)> plain)
	{
		Assert.Equal(plain, modifier.Values.Select(row => (row.Key, row.Value.Raw)));
		foreach ((string kind, long value) in plain)
		{
			Assert.Equal(value, modifier[kind.ToUpperInvariant()].Raw);
		}
	}

	/// <summary>Twenty modifiers set, added to, copied, summed and cleared at random, with the lists beside them.</summary>
	private static void Play(int seed, int kinds, int steps)
	{
		var random = new Random(seed);
		var all = Enumerable.Range(0, 20).Select(_ => (Modifier: new CModifier(), Plain: new List<(string Kind, long Value)>())).ToArray();
		for (int step = 0; step < steps; step++)
		{
			(CModifier one, List<(string Kind, long Value)> onePlain) = all[random.Next(all.Length)];
			(CModifier other, List<(string Kind, long Value)> otherPlain) = all[random.Next(all.Length)];
			string kind = $"kinds_test_{random.Next(random.Next(3) == 0 ? kinds : Math.Min(kinds, 12))}";
			kind = random.Next(10) == 0 ? kind.ToUpperInvariant() : kind;
			int value = random.Next(-5000, 5000), chosen = random.Next(100);
			if (chosen < 40)
			{
				one.Set(kind, new CFixedPoint(value));
				Give(onePlain, kind, value, add: false);
			}
			else if (chosen < 80)
			{
				one.Add(kind, new CFixedPoint(value));
				Give(onePlain, kind, value, add: true);
			}
			else if (!ReferenceEquals(one, other))
			{
				if (chosen < 95)
				{
					one.Clear();
					onePlain.Clear();
				}
				one.Add(other);
				foreach ((string theirs, long worth) in otherPlain)
				{
					Give(onePlain, theirs, worth, add: true);
				}
			}
			AssertSame(one, onePlain);
			AssertSame(other, otherPlain);
			if (step % 50 == 0 || step == steps - 1)
			{
				foreach ((CModifier modifier, List<(string Kind, long Value)> plain) in all)
				{
					AssertSame(modifier, plain);
				}
			}
		}
	}

	[Theory]
	[InlineData(6)]     // few enough to be looked along
	[InlineData(30)]    // an index by key
	[InlineData(200)]   // more than are shared
	public void AChangeOfOneShowsInNoOther(int kinds)
	{
		for (int seed = 0; seed < 4; seed++)
		{
			Play(seed, kinds, steps: 3000);
		}
	}

	[Fact]
	public void TheListsMayBeAskedFromManyThreadsAtOnce()
	{
		Parallel.For(0, 32, seed => Play(1000 + seed, seed % 3 == 0 ? 150 : 20, steps: 1500));
	}

	[Fact]
	public void TheSameKindsInTheSameOrderAreOneList()
	{
		CSharedKinds none = CSharedKinds.Empty();
		CSharedKinds? one = none.With(7, "a")?.With(9, "b");

		Assert.NotNull(one);
		Assert.Same(one, none.With(7, "a")?.With(9, "b"));
		// Another order and another spelling are other lists: both are told to whoever goes through the kinds.
		Assert.NotSame(one, none.With(9, "b")?.With(7, "a"));
		Assert.NotSame(one, none.With(7, "a")?.With(9, "B"));
		Assert.Equal(5, none.Lists);
	}

	[Fact]
	public void NoMoreListsAreMadeThanIsSaid()
	{
		CSharedKinds none = CSharedKinds.Empty(), longest = none;
		for (int kind = 0; kind < CSharedKinds.MostKinds; kind++)
		{
			longest = longest.With(kind, "a")!;
		}
		Assert.Null(longest.With(99, "a"));

		CSharedKinds one = none.With(0, "a")!;
		Assert.Equal(CSharedKinds.MostNext, Enumerable.Range(1, 100).Count(kind => one.With(kind, "a") is not null));
		int room = CSharedKinds.MostLists - none.Lists;
		Assert.Equal(room, Enumerable.Range(1000, CSharedKinds.MostLists).Count(kind => none.With(kind, "a") is not null));
	}
}
