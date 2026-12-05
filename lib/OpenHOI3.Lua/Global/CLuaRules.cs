using System.Collections.Generic;
using System.Linq;
using System.Text;
using OpenHOI3.Lua.Native;
using OpenHOI3.Sim.Rules;

namespace OpenHOI3.Lua.Global;

/// <summary>
/// <c>OpenHOI3.Enhanced</c> and <c>OpenHOI3.Fixes</c>, in every state: <c>Enhanced</c> is true where the rules make an
/// enhanced game and false where not, and <c>Fixes</c> a table with <c>true</c> under the name of each fix that is on -
/// empty in a faithful game. So a mod's script made for both engines asks <c>OpenHOI3 ~= nil and OpenHOI3.Enhanced</c>
/// before it leans on the enhanced mode, and <c>OpenHOI3.Fixes.minister_tech_decay</c> before it does by script what a
/// fix already does. <c>docs/enhanced.md</c>, <i>The shape</i>.
///
/// The two are the only members set more than once: first from the folders' rules, as the scripts load and before
/// there is a game, and again from a game's own whenever those are another (<see cref="Tell"/>).
/// </summary>
public sealed class CLuaRules : ILuaGlobalPart
{
	private readonly CRules _rules;

	/// <param name="rules">The rules the scripts are told as they load: the folders'.</param>
	public CLuaRules(CRules rules)
	{
		_rules = rules;
	}

	public IReadOnlyList<string> Members { get; } = new[] { "Enhanced", "Fixes" };

	public IReadOnlyDictionary<string, CLuaFunction> Natives { get; } = new Dictionary<string, CLuaFunction>();

	public string Glue => Chunk(_rules);

	/// <summary>Sets the two again, from a game's rules, in a state the part was added to.</summary>
	public static void Tell(CLuaState lua, CRules rules)
	{
		lua.Run(Encoding.Latin1.GetBytes(Chunk(rules)), "=" + CLuaGlobal.Name);
	}

	private static string Chunk(CRules rules)
	{
		// A fix's name is lower case letters and underscores, so it stands in the chunk as it is.
		string fixes = string.Join(", ", rules.Fixes.Select(fix => CFixes.Name(fix) + " = true"));
		return $"OpenHOI3.Enhanced = {(rules.Enhanced ? "true" : "false")} OpenHOI3.Fixes = {{ {fixes} }}";
	}
}
