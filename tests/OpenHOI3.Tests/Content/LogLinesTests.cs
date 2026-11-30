using System;
using System.Linq;
using OpenHOI3.Content.Logs;
using Xunit;

namespace OpenHOI3.Tests.Content;

public sealed class LogLinesTests
{
	[Fact]
	public void LinesAreNumberedFromOneAndReadAfterTheLastAReaderHas()
	{
		var lines = new CLogLines();
		Assert.Equal(0, lines.Last);
		Assert.Equal(1, lines.First);
		Assert.Empty(lines.After(0));

		Assert.Equal(1, lines.Add(ELogKind.Info, "one"));
		Assert.Equal(2, lines.Add(ELogKind.Warning, "two"));
		Assert.Equal(3, lines.Add(ELogKind.Problem, "three\n   and more"));

		Assert.Equal(new[] { "one", "two", "three\n   and more" }, lines.After(0).Select(line => line.Text));
		Assert.Equal(new[] { 3L }, lines.After(2).Select(line => line.Number));
		Assert.Equal(ELogKind.Problem, lines.After(2)[0].Kind);
		Assert.Empty(lines.After(3));
		// At most as many as asked for, the oldest of them.
		Assert.Equal(new[] { 2L }, lines.After(1, 1).Select(line => line.Number));
	}

	[Fact]
	public void WhenFullTheOldestGoAndAReaderFallenBehindIsGivenWhatIsLeft()
	{
		var lines = new CLogLines(3);
		var time = new DateTime(2026, 11, 30, 12, 0, 0);
		for (int i = 1; i <= 5; i++)
		{
			lines.Add(ELogKind.Info, "line " + i, time);
		}
		Assert.Equal(5, lines.Last);
		Assert.Equal(3, lines.First);
		Assert.Equal(new[] { 3L, 4L, 5L }, lines.After(0, int.MaxValue, out long first, out long last).Select(line => line.Number));
		Assert.Equal((3L, 5L), (first, last));
		Assert.Equal(new[] { "line 5" }, lines.After(4).Select(line => line.Text));
		Assert.Equal(time, lines.After(4)[0].Time);
	}
}
