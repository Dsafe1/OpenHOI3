using System;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// Ours: for each province, the texels of a generated map texture that read it - so that where a few provinces' colours
/// or fog change, only their texels are written again (<c>docs/mechanics/mapdraw.md</c>, section 5; <c>docs/performance.md</c>,
/// section 18). Made once from the texture's samples, the map never changing: each texel reads <c>stride</c> samples, a
/// province's number each, and is listed once under each province among them, in the texels' order.
/// </summary>
public sealed class CProvinceTexels
{
	private readonly int[] _starts;
	private readonly int[] _texels;

	private CProvinceTexels(int[] starts, int[] texels)
	{
		_starts = starts;
		_texels = texels;
	}

	/// <summary>The texels that read the province, in their order; none for a number outside the provinces.</summary>
	public ReadOnlySpan<int> Of(int province)
	{
		return province <= 0 || province >= _starts.Length - 1
			? ReadOnlySpan<int>.Empty
			: _texels.AsSpan(_starts[province], _starts[province + 1] - _starts[province]);
	}

	/// <summary>
	/// The lists for a texture whose texel <c>t</c> reads the samples from <c>t × stride</c>. A sample of nought, of
	/// <see cref="ushort.MaxValue"/> - the fog's mark for no province near one - or of no province below
	/// <paramref name="provinces"/> lists the texel under none.
	/// </summary>
	public static CProvinceTexels Of(ushort[] samples, int stride, int provinces)
	{
		int texelCount = samples.Length / stride;
		var starts = new int[provinces + 1];
		// Counted first, then laid out: a texel under each province it reads, however many of its samples read it.
		for (int texel = 0; texel < texelCount; texel++)
		{
			int at = texel * stride;
			for (int s = 0; s < stride; s++)
			{
				int id = samples[at + s];
				if (Counts(id, provinces) && !ReadBefore(samples, at, s, id))
				{
					starts[id + 1]++;
				}
			}
		}
		for (int id = 1; id <= provinces; id++)
		{
			starts[id] += starts[id - 1];
		}
		var texels = new int[starts[provinces]];
		var next = (int[])starts.Clone();
		for (int texel = 0; texel < texelCount; texel++)
		{
			int at = texel * stride;
			for (int s = 0; s < stride; s++)
			{
				int id = samples[at + s];
				if (Counts(id, provinces) && !ReadBefore(samples, at, s, id))
				{
					texels[next[id]++] = texel;
				}
			}
		}
		return new CProvinceTexels(starts, texels);
	}

	private static bool Counts(int id, int provinces) => id > 0 && id < provinces && id != ushort.MaxValue;

	/// <summary>Whether one of the texel's earlier samples reads the same province.</summary>
	private static bool ReadBefore(ushort[] samples, int at, int s, int id)
	{
		for (int earlier = 0; earlier < s; earlier++)
		{
			if (samples[at + earlier] == id)
			{
				return true;
			}
		}
		return false;
	}
}
