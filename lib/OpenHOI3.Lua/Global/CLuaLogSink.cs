using System;
using System.Collections.Generic;
using OpenHOI3.Content.Logs;
using OpenHOI3.Lua.Native;

namespace OpenHOI3.Lua.Global;

/// <summary>
/// <c>OpenHOI3.Log(text)</c>, in every state: a line of a script's own, kept among the program's log lines under a kind
/// of its own, <see cref="ELogKind.Script"/> - what a mod's own debug output is sent to beside the file it writes
/// (<c>docs/mechanics/logs.md</c>, section 5). A page reads the lines through <c>OpenHOI3.Logs</c>
/// (<see cref="CLuaLogs"/>) and tells them from the engine's by the kind.
///
/// Anything but a text is written out as <c>tostring</c> has it. The line is kept in memory only: neither log file is
/// given it, a script's output being as long as the script likes. It asks no game and changes none, so it may be called
/// anywhere - by a script of the AI's, one of those run side by side among them, and a page as it draws.
/// </summary>
public sealed class CLuaLogSink : ILuaGlobalPart
{
	private readonly Func<CLogLines> _lines;

	/// <param name="lines">Answers where the lines are kept, asked at every line.</param>
	public CLuaLogSink(Func<CLogLines> lines)
	{
		_lines = lines;
	}

	public IReadOnlyList<string> Members { get; } = new[] { "Log" };

	public IReadOnlyDictionary<string, CLuaFunction> Natives => new Dictionary<string, CLuaFunction>
	{
		["log"] = call =>
		{
			_lines().Add(ELogKind.Script, call.String(1));
			return 0;
		},
	};

	public string Glue => @"
OpenHOI3.Log = function(text)
	log(tostring(text))
end";
}
