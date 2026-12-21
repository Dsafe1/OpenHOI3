using System;
using System.Collections.Generic;
using OpenHOI3.Content.Shaders;
using Xunit;

namespace OpenHOI3.Tests.Content;

/// <summary>
/// The map surface's table of the engine's names for an effect's parameters is kept by which translations are asked
/// for, not by the array they are handed over in (<c>docs/performance.md</c>, section 33): by the array, a caller
/// that makes one for the call - the battle plans, every frame - added an entry at every asking and found none again.
/// </summary>
public sealed class TranslationSetComparerTests
{
	private static CGodotShader Translation(string technique) => new(technique, "p0", "", Array.Empty<CShaderUniform>(),
		Array.Empty<CShaderTexture>(), Array.Empty<CShaderVertexInput>(), Array.Empty<CFxPassState>(), Array.Empty<string>());

	[Fact]
	public void AnAskingWithAnArrayMadeForTheCallIsFoundAgain()
	{
		CGodotShader icon = Translation("MapInfo");
		var kept = new Dictionary<(CGodotShader?[], string, bool), int>(CTranslationSetComparer.Instance);
		// A frame after a frame, each with an array of its own, as the battle plans' icons ask.
		for (int frame = 0; frame < 1000; frame++)
		{
			foreach (string name in new[] { "ArrowColorAlpha", "IconTransparency", "IconRotation", "IconPosition" })
			{
				CGodotShader?[] one = { icon };
				kept[(one, name, false)] = frame;
			}
		}
		Assert.Equal(4, kept.Count);
		Assert.Equal(999, kept[(new CGodotShader?[] { icon }, "IconPosition", false)]);
	}

	[Fact]
	public void AnotherTranslationNameKindOrOrderIsAnotherAsking()
	{
		// Two translations that hold the same, as a record compares them, are still two: each has names of its own.
		CGodotShader first = Translation("Arrow"), second = Translation("Arrow");
		Assert.Equal(first, second);
		var comparer = CTranslationSetComparer.Instance;
		(CGodotShader?[], string, bool) asked = (new[] { first, second }, "tex0", true);
		Assert.True(comparer.Equals(asked, (new[] { first, second }, "tex0", true)));
		Assert.Equal(comparer.GetHashCode(asked), comparer.GetHashCode((new[] { first, second }, "tex0", true)));
		Assert.False(comparer.Equals(asked, (new[] { second, first }, "tex0", true)));
		Assert.False(comparer.Equals(asked, (new[] { first }, "tex0", true)));
		Assert.False(comparer.Equals(asked, (new[] { first, second }, "tex1", true)));
		Assert.False(comparer.Equals(asked, (new[] { first, second }, "Tex0", true)));
		Assert.False(comparer.Equals(asked, (new[] { first, second }, "tex0", false)));
		// A translation that could not be made stands as none, and is none again.
		Assert.True(comparer.Equals((new CGodotShader?[] { null }, "tex0", true), (new CGodotShader?[] { null }, "tex0", true)));
		Assert.False(comparer.Equals((new CGodotShader?[] { null }, "tex0", true), (new CGodotShader?[] { first }, "tex0", true)));
	}
}
