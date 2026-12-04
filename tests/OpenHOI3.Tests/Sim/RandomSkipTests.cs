using OpenHOI3.Sim;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The generator's skip and its twist, written for speed (performance.md, "Loading a save"): a skip leaves the state that
/// many draws would, and the twist - eight words at a time where the processor can, with no branch - draws what the twist
/// written plainly, one word at a time with remainders, draws.
/// </summary>
public class RandomSkipTests
{
	[Fact]
	public void DrawsAreThoseOfTheTwistWrittenPlainly()
	{
		foreach (uint seed in new uint[] { 1, 42, 0x80000000, 0xFFFFFFFF, 12345 })
		{
			var random = new CRandom(seed);
			var plain = new PlainTwister(seed);
			for (int draw = 0; draw < 20_000; draw++)
			{
				Assert.Equal(plain.Next(), random.Next());
			}
		}
	}

	[Fact]
	public void SkipLeavesTheStateThatManyDrawsWould()
	{
		// From each place in a block - its start, inside, its last draw - by nothing, within the block, to its end, past it
		// and over many blocks.
		foreach (int lead in new[] { 0, 1, 300, 623, 624, 625, 1000 })
		{
			foreach (long skip in new long[] { 0, 1, 2, 323, 623, 624, 625, 1247, 1248, 1249, 100_000, 1_000_003 })
			{
				var skipped = new CRandom(7);
				var drawn = new CRandom(7);
				for (int i = 0; i < lead; i++)
				{
					skipped.Next();
					drawn.Next();
				}
				skipped.Skip(skip);
				for (long i = 0; i < skip; i++)
				{
					drawn.Next();
				}
				Assert.Equal(drawn.Draws, skipped.Draws);
				for (int i = 0; i < 1500; i++)
				{
					Assert.True(drawn.Next() == skipped.Next(), $"lead {lead}, skip {skip}: draw {i} after it differs");
				}
			}
		}
	}

	[Fact]
	public void SkippingNothingOrLessChangesNothing()
	{
		var random = new CRandom(3);
		random.Next();
		(uint[] words, int index, long draws) = random.Snapshot();
		random.Skip(0);
		random.Skip(-5);
		(uint[] after, int indexAfter, long drawsAfter) = random.Snapshot();
		Assert.Equal(words, after);
		Assert.Equal(index, indexAfter);
		Assert.Equal(draws, drawsAfter);
	}

	/// <summary>The generator as it was written before: every word of the twist in turn, its neighbours by remainder.</summary>
	private sealed class PlainTwister
	{
		private readonly uint[] _words = new uint[624];
		private int _index;

		public PlainTwister(uint seed)
		{
			_words[0] = seed;
			for (int i = 1; i < 624; i++)
			{
				_words[i] = 1812433253 * (_words[i - 1] ^ (uint)((int)_words[i - 1] >> 30)) + (uint)i;
			}
		}

		public int Next()
		{
			if (_index == 0)
			{
				for (int i = 0; i < 624; i++)
				{
					uint y = ((_words[(i + 1) % 624] ^ _words[i]) & 0x7FFFFFFF) ^ _words[i];
					uint word = _words[(i + 397) % 624] ^ (uint)((int)y >> 1);
					if ((y & 0x80000001) == 1)
					{
						word ^= 0x9908B0DF;
					}
					_words[i] = word;
				}
			}
			int x = (int)_words[_index];
			x ^= x >> 11;
			x ^= (int)(((uint)x & 0xFF3A58AD) << 7);
			x ^= (int)(((uint)x & 0xFFFFDF8C) << 15);
			x ^= x >> 18;
			_index = (_index + 1) % 624;
			return x;
		}
	}
}
