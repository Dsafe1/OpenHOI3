using System.Collections.Generic;
using OpenHOI3.Lua.Native;

namespace OpenHOI3.Lua.Global;

/// <summary>
/// One part of the global <c>OpenHOI3</c>: the members it puts there, the engine's functions they are made of, and the
/// Lua that makes them. A part only says what it is; <see cref="CLuaGlobal.Add"/> puts it in a state.
/// </summary>
public interface ILuaGlobalPart
{
	/// <summary>
	/// What the part puts under <c>OpenHOI3</c>, each by the name a script reads it by: <c>Files</c>, <c>Profile</c>,
	/// <c>CountryFlags</c>. A table of functions is one member.
	/// </summary>
	IReadOnlyList<string> Members { get; }

	/// <summary>
	/// The engine's functions the part's Lua calls, each under the name <see cref="Glue"/> knows it by: a local of the
	/// chunk the glue runs in, which no script of a mod's can reach. A name is a Lua name, and none that the glue also
	/// needs of Lua's own - <c>string</c>, <c>tonumber</c>.
	/// </summary>
	IReadOnlyDictionary<string, CLuaFunction> Natives { get; }

	/// <summary>
	/// The Lua that sets the members, written against the global <c>OpenHOI3</c> and the natives' names. What crosses
	/// into Lua is numbers, booleans and texts, so a list comes as one text and is made a table here.
	/// </summary>
	string Glue { get; }
}
