using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using OpenHOI3.Content;
using OpenHOI3.Content.Logs;
using OpenHOI3.Lua;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Tests.Lua;

/// <summary>
/// <c>OpenHOI3.Log</c>, against <c>docs/mechanics/logs.md</c>, section 5: a line a script sends is kept among the
/// program's log lines under the kind of its own, whatever it was given is written out, and a page reads it through
/// <c>OpenHOI3.Logs</c> as <c>script</c>.
/// </summary>
public sealed class LuaLogSinkTests : IDisposable
{
	private readonly string _root = Path.Combine(Path.GetTempPath(), "ohoi-lualogsink-" + Guid.NewGuid().ToString("N"));
	private readonly List<string> _reports = new();

	public LuaLogSinkTests()
	{
		Directory.CreateDirectory(Path.Combine(_root, "script", "openhoi", "windows"));
	}

	public void Dispose() => Directory.Delete(_root, recursive: true);

	private void Autoexec(string lua) => File.WriteAllText(Path.Combine(_root, "script", "autoexec.lua"), lua);

	private static void Run(CAiScripts scripts, string lua) => scripts.Lua.Run(Encoding.Latin1.GetBytes(lua), "=test");

	[Fact]
	public void ALineAScriptSendsIsKeptUnderItsOwnKind()
	{
		Autoexec("");
		using var scripts = new CAiScripts(CDirectorySettings.At(_root), _reports.Add) { LogLines = new CLogLines(10) };
		Run(scripts, "OpenHOI3.Log('GER resource shortfall: queued 3')");
		Assert.Equal(new[] { new { Kind = ELogKind.Script, Text = "GER resource shortfall: queued 3" } },
			scripts.LogLines.After(0).Select(line => new { line.Kind, line.Text }));
		Assert.Empty(_reports);
	}

	[Fact]
	public void WhateverIsSentIsWrittenOut()
	{
		Autoexec("");
		using var scripts = new CAiScripts(CDirectorySettings.At(_root), _reports.Add) { LogLines = new CLogLines(10) };
		Run(scripts, "OpenHOI3.Log(12.5) OpenHOI3.Log(nil) OpenHOI3.Log(true) OpenHOI3.Log('two\\nlines') OpenHOI3.Log()");
		Assert.Equal(new[] { "12.5", "nil", "true", "two\nlines", "nil" }, scripts.LogLines.After(0).Select(line => line.Text));
		Assert.Empty(_reports);
	}

	[Fact]
	public void AScriptMayLogAsItLoadsWhichIsBeforeAnyGame()
	{
		// As the mod's own debug output is called from the top of a file: the global is there before autoexec runs.
		// The lines are the program's own here, there being no state yet to give others to, so they are found by text.
		string mark = "loaded " + Guid.NewGuid().ToString("N");
		Autoexec("OpenHOI3.Log('" + mark + "')");
		long before = CLogLines.Instance.Last;
		using var scripts = new CAiScripts(CDirectorySettings.At(_root), _reports.Add);
		Assert.Contains(CLogLines.Instance.After(before), line => line.Kind == ELogKind.Script && line.Text == mark);
		Assert.Empty(_reports);
	}

	[Fact]
	public void APageReadsAScriptsLinesByTheirKind()
	{
		Autoexec("");
		File.WriteAllText(Path.Combine(_root, "script", "openhoi", "windows", "logs.lua"),
			"local ImGui = OpenHOI3.ImGui return { Draw = function() OpenHOI3.Log('from the page') "
			+ "for _, line in ipairs(OpenHOI3.Logs.Read(0).lines) do ImGui.Text(line.kind .. ' ' .. line.text) end end }");
		CDirectorySettings directories = CDirectorySettings.At(_root);
		var lines = new CLogLines(10);
		using var scripts = new CAiScripts(directories, _reports.Add) { LogLines = lines };
		var windows = new CLuaWindows(scripts, directories, key => key, _reports.Add) { LogLines = lines };
		lines.Add(ELogKind.Warning, "the engine's");
		Run(scripts, "OpenHOI3.Log('from a script')");

		// Sent as the page draws, with no game to ask: the sink asks none.
		var canvas = new CRecordingCanvas();
		windows.Draw(windows.Pages[0], new CCountryTag("GER"), canvas);
		Assert.Equal(new[] { "Text warning the engine's", "Text script from a script", "Text script from the page" }, canvas.Calls);
		Assert.Empty(_reports);
	}
}
