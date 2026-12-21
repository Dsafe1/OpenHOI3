using System;
using System.Collections.Generic;
using System.Text;
using OpenHOI3.Content.Memory;
using OpenHOI3.Lua.Native;

namespace OpenHOI3.Lua.Global;

/// <summary>
/// <c>OpenHOI3.Memory</c>: what the program holds as a page reads it, <c>Read()</c>, the classes there are most
/// objects of and the largest objects, <c>Objects()</c>, and the report it has written on a press, <c>Report()</c>
/// (<c>docs/mechanics/modwindows.md</c>, section 6.11). No game is asked, so a page may call any of them as it draws.
/// </summary>
public sealed class CLuaMemory : ILuaGlobalPart
{
	/// <summary>
	/// The figures a page reads: the process's and the collector's, which this library reads for itself, unless the
	/// screen gives its own with the engine's among them.
	/// </summary>
	public Func<CMemoryFigures> Figures
	{
		get => _figures;
		set
		{
			_figures = value;
			_read = null;
		}
	}

	private Func<CMemoryFigures> _figures = CProcessMemory.Read;

	/// <summary>
	/// How long the figures read are answered again, in milliseconds: a page reads them as it draws, a frame after a
	/// frame, and asking the system for the process's is a millisecond or more of each.
	/// </summary>
	public const long KeptMs = 500;

	private CMemoryFigures? _read;
	private long _readAt;

	/// <summary>
	/// A report written now and its file's path, or null where it could not be: given by the screen, which knows the
	/// logs folder and the engine. None in a tool, where <c>Report()</c> answers nothing.
	/// </summary>
	public Func<string?>? Report { get; set; }

	/// <summary>
	/// The classes there are most objects of and the largest single objects, gathered now: given by the screen, which
	/// has the engine whose objects they are. None in a tool, where <c>Objects()</c> answers nothing.
	/// </summary>
	public Func<CMemoryTop?>? Top { get; set; }

	public IReadOnlyList<string> Members { get; } = new[] { "Memory" };

	public IReadOnlyDictionary<string, CLuaFunction> Natives => new Dictionary<string, CLuaFunction>
	{
		["memory"] = Read,
		["memoryreport"] = call => call.Return(Report?.Invoke()),
		["memoryobjects"] = Objects,
	};

	public string Glue => CLuaGlobal.Lines + @"
OpenHOI3.Memory = {
	Read = function()
		local result = {}
		for _, line in ipairs(lines(memory())) do
			local key, value = string.match(line, '^(.*)\t(.*)$')
			result[key] = tonumber(value)
		end
		return result
	end,
	Report = function() return memoryreport() end,
	Objects = function()
		local numerous, largest = memoryobjects()
		if numerous == nil then return nil end
		local result = { numerous = {}, largest = {} }
		for _, line in ipairs(lines(numerous)) do
			local name, count = string.match(line, '^(.*)\t(.*)$')
			result.numerous[#result.numerous + 1] = { name = name, count = tonumber(count) }
		end
		for _, line in ipairs(lines(largest)) do
			local name, mb, about = string.match(line, '^(.*)\t(.*)\t(.*)$')
			result.largest[#result.largest + 1] = { name = name, mb = tonumber(mb), about = about == '1' }
		end
		return result
	end
}";

	/// <summary>
	/// The classes there are most objects of, a line each of name and count, and the largest objects, a line each of
	/// name, megabytes and whether the size is worked out and not counted; nothing where no screen gives them.
	/// </summary>
	private int Objects(CLuaCall call)
	{
		if (Top?.Invoke() is not { } top)
		{
			return 0;
		}
		static string Clean(string name) => name.Replace('\t', ' ').Replace('\n', ' ').Replace('\r', ' ');
		var numerous = new StringBuilder();
		foreach ((string name, int count) in top.Numerous)
		{
			numerous.Append(Clean(name)).Append('\t').Append(count).Append('\n');
		}
		var largest = new StringBuilder();
		foreach (CMemoryObject one in top.Largest)
		{
			largest.Append(Clean(one.Name)).Append('\t')
				.Append((one.Bytes / (1024.0 * 1024)).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)).Append('\t')
				.Append(one.About ? '1' : '0').Append('\n');
		}
		return call.ReturnMany(numerous.ToString(), largest.ToString());
	}

	/// <summary>
	/// The figures, a line each of key and value (<see cref="CMemoryFigures.Keyed"/>): read anew where the last reading
	/// is older than <see cref="KeptMs"/>.
	/// </summary>
	private int Read(CLuaCall call)
	{
		long now = Environment.TickCount64;
		if (_read is null || now - _readAt >= KeptMs)
		{
			_read = _figures();
			_readAt = now;
		}
		var figures = new StringBuilder();
		foreach ((string key, double value) in _read.Keyed())
		{
			figures.Append(key).Append('\t').Append(value.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)).Append('\n');
		}
		return call.Return(figures.ToString());
	}
}
