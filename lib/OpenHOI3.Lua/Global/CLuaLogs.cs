using System.Collections.Generic;
using System.Text;
using OpenHOI3.Lua.Native;

namespace OpenHOI3.Lua.Global;

/// <summary>
/// <c>OpenHOI3.Logs</c>: the program's log as a page reads it, <c>Read(after [, most])</c>
/// (<c>docs/mechanics/modwindows.md</c>, section 6.7). No game is asked, so a page may read it as it draws.
/// </summary>
public sealed class CLuaLogs : ILuaGlobalPart
{
	/// <summary>The lines a page reads: the program's own unless a test gives others.</summary>
	public Content.Logs.CLogLines LogLines { get; set; } = Content.Logs.CLogLines.Instance;

	public IReadOnlyList<string> Members { get; } = new[] { "Logs" };

	public IReadOnlyDictionary<string, CLuaFunction> Natives => new Dictionary<string, CLuaFunction>
	{
		["logs"] = Logs,
	};

	// The lines after the last a page has, each a record between separators.
	public string Glue =>
		// The kinds by their words, in the order of ELogKind.
		"local logkinds = { 'info', 'warning', 'error', 'problem', 'script' } " +
		"OpenHOI3.Logs = { Read = function(after, most) " +
		"local first, last, joined = logs(tonumber(after) or 0, tonumber(most) or 0) local lines = {} " +
		"for record in string.gmatch(joined, '[^\\30]+') do " +
		"local number, time, kind, text = string.match(record, '^(%d+)\\31([^\\31]*)\\31(%d)\\31(.*)$') " +
		"if number ~= nil then lines[#lines + 1] = { number = tonumber(number), time = time, kind = logkinds[tonumber(kind) + 1], text = text } end end " +
		"return { first = first, last = last, lines = lines } end }";

	/// <summary>
	/// The oldest line still kept, the last logged, and the lines after the number given - at most as many as asked
	/// for, all where nought is - each a record of number, time, kind and text between separators no text holds.
	/// </summary>
	private int Logs(CLuaCall call)
	{
		long after = (long)call.Number(1);
		int most = call.ArgumentCount >= 2 && call.Integer(2) > 0 ? call.Integer(2) : int.MaxValue;
		List<Content.Logs.CLogLine> lines = LogLines.After(after, most, out long first, out long last);
		var joined = new StringBuilder();
		foreach (Content.Logs.CLogLine line in lines)
		{
			joined.Append(line.Number).Append(CLuaGlobal.FieldMark)
				.Append(line.Time.ToString("HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture)).Append(CLuaGlobal.FieldMark)
				.Append((int)line.Kind).Append(CLuaGlobal.FieldMark)
				.Append(line.Text.Replace(CLuaGlobal.FieldMark, ' ').Replace(CLuaGlobal.RecordMark, ' ')).Append(CLuaGlobal.RecordMark);
		}
		return call.ReturnMany((double)first, (double)last, joined.ToString());
	}
}
