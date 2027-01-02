using System;
using System.Linq;
using OpenHOI3.Sim.Countries;
using Xunit;

namespace OpenHOI3.Tests.Sim;

public class UnitNameListTests
{
	[Fact]
	public void TheNamesComeBackAsTheFileGaveThem()
	{
		// Every character a file's byte can be, a name with a line's end in it and one with nothing.
		string[] names = { "1. Zerstörergeschwader", "", "a\nb", new(Enumerable.Range(0, 256).Select(code => (char)code).ToArray()), "Śląska", "Last" };

		var list = new CUnitNameList(names);

		Assert.Equal(names.Length, list.Count);
		Assert.Equal(names, list);
		Assert.Equal("Last", list[5]);
		Assert.ThrowsAny<Exception>(() => list[6]);
	}

	[Fact]
	public void ListsOfTheSameNamesAreOne()
	{
		var lists = new CUnitNameLists();
		CUnitNameList one = lists.Of(new[] { "ab", "c" });

		Assert.Same(one, lists.Of(new[] { "ab", "c" }));
		// The same letters in all, parted elsewhere.
		Assert.NotSame(one, lists.Of(new[] { "a", "bc" }));
		Assert.Equal(new[] { "a", "bc" }, lists.Of(new[] { "a", "bc" }));
		Assert.NotSame(one, lists.Of(new[] { "c", "ab" }));
	}
}
