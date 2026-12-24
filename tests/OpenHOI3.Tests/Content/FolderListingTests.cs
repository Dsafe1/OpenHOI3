using System;
using System.IO;
using System.Linq;
using OpenHOI3.Content;

namespace OpenHOI3.Tests.Content;

/// <summary><see cref="CFolderListing"/> beside .NET's own listing: the same paths in the same order, and the same errors.</summary>
public class FolderListingTests : IDisposable
{
	private readonly string _root = Path.Combine(Path.GetTempPath(), "openhoi3-tests-" + Guid.NewGuid().ToString("N"));

	public FolderListingTests()
	{
		// More than one buffer of the C library's (32 KB), names of every length, and what is no plain file.
		Directory.CreateDirectory(Path.Combine(_root, "Häfen", "below"));
		Directory.CreateDirectory(Path.Combine(_root, ".hidden"));
		for (int index = 0; index < 2500; index++)
		{
			File.WriteAllText(Path.Combine(_root, index + new string('x', index % 90) + ".txt"), "");
		}
		File.WriteAllText(Path.Combine(_root, new string('n', 255)), "");
		File.WriteAllText(Path.Combine(_root, ".dot"), "");
		File.WriteAllText(Path.Combine(_root, "Häfen", "below", "Łódź.txt"), "");
		if (OperatingSystem.IsLinux())
		{
			Directory.CreateSymbolicLink(Path.Combine(_root, "to folder"), Path.Combine(_root, ".hidden"));
			File.CreateSymbolicLink(Path.Combine(_root, "to file"), Path.Combine(_root, ".dot"));
			File.CreateSymbolicLink(Path.Combine(_root, "to nothing"), Path.Combine(_root, "gone"));
		}
	}

	public void Dispose()
	{
		Directory.Delete(_root, recursive: true);
		GC.SuppressFinalize(this);
	}

	[Fact]
	public void It_lists_what_the_runtime_lists_in_its_order()
	{
		foreach (string folder in new[] { _root, _root + Path.DirectorySeparatorChar })
		{
			Assert.Equal(Directory.EnumerateFileSystemEntries(folder), CFolderListing.Entries(folder));
			Assert.Equal(Directory.EnumerateFiles(folder), CFolderListing.Files(folder));
			Assert.Equal(Directory.EnumerateDirectories(folder), CFolderListing.Folders(folder));
		}
		Assert.Empty(CFolderListing.Entries(Path.Combine(_root, ".hidden")));
	}

	[Fact]
	public void Every_file_below_is_listed()
	{
		Assert.Equal(Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal),
			CFolderListing.FilesBelow(_root).Order(StringComparer.Ordinal));
	}

	[Fact]
	public void What_is_no_folder_is_the_runtimes_error()
	{
		Assert.Throws<DirectoryNotFoundException>(() => CFolderListing.Entries(Path.Combine(_root, "gone")).ToList());
		Assert.ThrowsAny<IOException>(() => CFolderListing.Files(Path.Combine(_root, ".dot")).ToList());
	}
}
