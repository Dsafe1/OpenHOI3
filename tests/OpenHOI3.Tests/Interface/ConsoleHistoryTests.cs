using System;
using System.IO;
using System.Linq;
using System.Text;
using OpenHOI3.Interface.Console;

namespace OpenHOI3.Tests.Interface;

/// <summary>The lines typed into the console and their file, against <c>docs/mechanics/console.md</c>, section 1.</summary>
public sealed class ConsoleHistoryTests : IDisposable
{
	private readonly string _folder = Path.Combine(Path.GetTempPath(), "openhoi3-console-" + Guid.NewGuid().ToString("N"));

	private string FilePath => Path.Combine(_folder, CConsoleHistory.FileName);

	public void Dispose()
	{
		if (Directory.Exists(_folder))
		{
			Directory.Delete(_folder, recursive: true);
		}
	}

	[Fact]
	public void TheArrowsGoBackToTheOldestAndForwardToAnEmptyLine()
	{
		var history = new CConsoleHistory();
		Assert.Null(history.Older());
		history.Add("tag GER");
		history.Add("money 5");

		// Down with no Up before it leaves the box as it is.
		Assert.Null(history.Newer());
		Assert.Equal("money 5", history.Older());
		Assert.Equal("tag GER", history.Older());
		Assert.Null(history.Older());
		Assert.Equal("money 5", history.Newer());
		Assert.Equal("", history.Newer());
		Assert.Null(history.Newer());
		Assert.Equal("money 5", history.Older());
	}

	[Fact]
	public void ALineTypedPutsTheArrowsBackAtTheNewest()
	{
		var history = new CConsoleHistory();
		history.Add("a");
		history.Add("b");
		history.Older();
		history.Older();
		history.Add("c");
		Assert.Equal("c", history.Older());
	}

	[Fact]
	public void TheFileIsAddedToAsTheOriginalWritesItAndReadByTheNextGame()
	{
		var first = new CConsoleHistory(FilePath);
		first.Add("tag GER");
		first.Add("debug fow");
		Assert.Equal("tag GER\r\ndebug fow\r\n", Encoding.Latin1.GetString(File.ReadAllBytes(FilePath)));

		var second = new CConsoleHistory(FilePath);
		Assert.Equal(new[] { "tag GER", "debug fow" }, second.Lines);
		Assert.Equal("debug fow", second.Older());
		second.Add("help");
		Assert.Equal("tag GER\r\ndebug fow\r\nhelp\r\n", Encoding.Latin1.GetString(File.ReadAllBytes(FilePath)));
	}

	[Fact]
	public void EmptyLinesOfTheFileAreLeftOut()
	{
		Directory.CreateDirectory(_folder);
		File.WriteAllText(FilePath, "\r\n  help \r\n\r\ntag ITA");
		Assert.Equal(new[] { "help", "tag ITA" }, new CConsoleHistory(FilePath).Lines);
	}

	[Fact]
	public void PastAHundredEachLineTypedTakesTheOldestAway()
	{
		var history = new CConsoleHistory();
		for (int i = 0; i < 101; i++)
		{
			history.Add(i.ToString());
		}
		Assert.Equal(100, history.Lines.Count);
		Assert.Equal("1", history.Lines[0]);

		// A longer file is read whole, and stays as long.
		Directory.CreateDirectory(_folder);
		File.WriteAllLines(FilePath, Enumerable.Range(0, 150).Select(i => i.ToString()));
		var read = new CConsoleHistory(FilePath);
		Assert.Equal(150, read.Lines.Count);
		read.Add("x");
		Assert.Equal(150, read.Lines.Count);
		Assert.Equal("1", read.Lines[0]);
	}

	[Fact]
	public void TheSessionBeforesLinesTakeThePlaceOfTheFiles()
	{
		new CConsoleHistory(FilePath).Add("help");
		var next = new CConsoleHistory(FilePath);
		next.Replace(new[] { "help" });
		Assert.Equal(new[] { "help" }, next.Lines);
	}

	[Fact]
	public void AFileThatCannotBeWrittenLeavesTheHistoryOfTheGame()
	{
		// A folder of the file's name: neither read nor written.
		Directory.CreateDirectory(FilePath);
		var history = new CConsoleHistory(FilePath);
		history.Add("help");
		Assert.Equal("help", history.Older());
	}
}
