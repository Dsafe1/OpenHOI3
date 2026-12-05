using System;
using System.Collections.Generic;
using System.Text;
using OpenHOI3.Lua.Native;

namespace OpenHOI3.Lua.Global;

/// <summary>
/// The global <c>OpenHOI3</c> of one Lua state, which the original does not have: a script that finds it knows it runs
/// under this engine (<c>docs/mechanics/mods.md</c>, section 6). Everything under it comes the one way, in two steps:
///
/// <list type="number">
/// <item><b>Every state</b> - the game's own, each of the hour's trading's workers, a tool's - as it is made
/// (<see cref="CAiScripts"/>): <see cref="Create"/> makes the empty table, then <see cref="CLuaFiles"/>,
/// <see cref="CLuaRules"/> and <see cref="CLuaLogSink"/> are added. That is all an AI script may count on.</item>
/// <item><b>The screens' state only</b>, once a mod's pages are loaded (<see cref="CLuaWindows"/>): what a page reads
/// the game by, the orders it gives, and what it draws itself with, a part for each subject
/// (<c>docs/mechanics/modwindows.md</c>, section 6).</item>
/// </list>
///
/// A member is there because a part names it (<see cref="ILuaGlobalPart.Members"/>) and was added, and for no other
/// reason: nothing else writes to the table. <see cref="Members"/> is what a state holds, in the order it came.
/// </summary>
public sealed class CLuaGlobal
{
	/// <summary>The global's name.</summary>
	public const string Name = "OpenHOI3";

	/// <summary>
	/// What a native is handed to a part's chunk under: a global of this prefix and its name, there only while the
	/// chunk is run.
	/// </summary>
	public const string HandoverPrefix = "__ohoi_part_";

	/// <summary>
	/// A helper of the glue's, for a part that begins its glue with it: a text of lines as a list of them, empty lines
	/// left out - how a list crosses from the engine.
	/// </summary>
	public const string Lines =
		"local function lines(joined) local list = {} " +
		"for line in string.gmatch(joined or '', '[^\\n]+') do list[#list + 1] = line end return list end ";

	/// <summary>
	/// The marks between a record's fields and between two records, where a part's texts may hold tabs and line
	/// breaks of their own: no text holds these, and the part's glue splits by them.
	/// </summary>
	public const char FieldMark = '\x1f';

	public const char RecordMark = '\x1e';

	private readonly CLuaState _lua;
	private readonly List<ILuaGlobalPart> _parts = new();
	private readonly List<string> _members = new();

	private CLuaGlobal(CLuaState lua)
	{
		_lua = lua;
	}

	/// <summary>The first step: the empty table, in a state that has none.</summary>
	public static CLuaGlobal Create(CLuaState lua)
	{
		lua.Run(Encoding.Latin1.GetBytes(Name + " = {}"), "=" + Name);
		return new CLuaGlobal(lua);
	}

	/// <summary>The parts added, in the order they were.</summary>
	public IReadOnlyList<ILuaGlobalPart> Parts => _parts;

	/// <summary>Every member the global holds, in the order it came: what a script of this state may ask.</summary>
	public IReadOnlyList<string> Members => _members;

	/// <summary>
	/// Puts a part under the global: its natives handed to its glue as locals, and the glue run once. A member two
	/// parts name is a mistake of ours and is refused before anything runs; a Lua error in the glue is a
	/// <see cref="CLuaException"/>, and the part is then not among <see cref="Parts"/>.
	/// </summary>
	public void Add(ILuaGlobalPart part)
	{
		foreach (string member in part.Members)
		{
			if (_members.Contains(member))
			{
				throw new InvalidOperationException($"{Name}.{member} is given by two parts");
			}
		}
		IReadOnlyDictionary<string, CLuaFunction> natives = part.Natives;
		var chunk = new StringBuilder();
		foreach ((string name, CLuaFunction function) in natives)
		{
			_lua.SetGlobal(HandoverPrefix + name, function);
			chunk.Append("local ").Append(name).Append(" = ").Append(HandoverPrefix).Append(name).Append(' ');
		}
		chunk.Append(part.Glue);
		try
		{
			_lua.Run(Encoding.Latin1.GetBytes(chunk.ToString()), "=" + Name);
		}
		finally
		{
			// The natives stay with the chunk's own functions; no script finds them among the globals.
			foreach (string name in natives.Keys)
			{
				_lua.SetGlobal(HandoverPrefix + name, null);
			}
		}
		_parts.Add(part);
		_members.AddRange(part.Members);
	}
}
