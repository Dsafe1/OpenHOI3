using System;
using System.IO;
using OpenHOI3.Content.Launch;

namespace OpenHOI3.Tests.Content;

/// <summary>
/// An engine a mod ships is built for one system, and <c>engine.txt</c> does not say which (<c>docs/linux.md</c>,
/// section 6): the launcher tells it by the program's first bytes and passes over one this system cannot run, rather
/// than start it; a program it cannot tell is taken as before.
/// </summary>
public sealed class EngineSystemTests : IDisposable
{
	private readonly string _root = Path.Combine(Path.GetTempPath(), "ohoi-enginesystem-" + Guid.NewGuid().ToString("N"));

	public EngineSystemTests()
	{
		Directory.CreateDirectory(_root);
	}

	public void Dispose() => Directory.Delete(_root, recursive: true);

	/// <summary>An engine folder whose program begins with these bytes.</summary>
	private string Engine(string name, byte[] head)
	{
		string folder = Path.Combine(_root, name);
		Directory.CreateDirectory(folder);
		File.WriteAllBytes(Path.Combine(folder, "OpenHOI3"), head);
		File.WriteAllText(Path.Combine(folder, CEngineFile.FileName), CEngineFile.Text("openhoi3-1.0", "OpenHOI3", CLaunchContract.Version));
		return folder;
	}

	private static readonly byte[] Windows = { (byte)'M', (byte)'Z', 0x90, 0 };
	private static readonly byte[] Linux = { 0x7F, (byte)'E', (byte)'L', (byte)'F', 2, 1, 1 };
	private static readonly byte[] MacOS = { 0xCF, 0xFA, 0xED, 0xFE };

	[Fact]
	public void A_programs_system_is_told_by_its_first_bytes()
	{
		Assert.Equal("Windows", CEngineFile.SystemOf(Path.Combine(Engine("w", Windows), "OpenHOI3")));
		Assert.Equal("Linux", CEngineFile.SystemOf(Path.Combine(Engine("l", Linux), "OpenHOI3")));
		Assert.Equal("macOS", CEngineFile.SystemOf(Path.Combine(Engine("m", MacOS), "OpenHOI3")));
		Assert.Null(CEngineFile.SystemOf(Path.Combine(Engine("t", "not a program"u8.ToArray()), "OpenHOI3")));
	}

	[Fact]
	public void An_engine_for_another_system_is_passed_over_and_one_for_this_taken()
	{
		byte[] here = OperatingSystem.IsWindows() ? Windows : OperatingSystem.IsMacOS() ? MacOS : Linux;
		byte[] other = OperatingSystem.IsWindows() ? Linux : Windows;
		Assert.NotNull(CEngineFile.Read(Engine("here", here)));
		string? said = null;
		Assert.Null(CEngineFile.Read(Engine("other", other), reason => said = reason));
		Assert.Contains("which this system cannot run", said);
	}

	[Fact]
	public void A_program_that_cannot_be_told_is_taken_as_before()
	{
		Assert.NotNull(CEngineFile.Read(Engine("unknown", "#!/bin/sh\n"u8.ToArray())));
	}
}
