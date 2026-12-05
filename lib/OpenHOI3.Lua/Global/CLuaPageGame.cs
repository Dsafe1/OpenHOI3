using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Lua.Native;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Lua.Global;

/// <summary>
/// What the pages' parts of the global share: the game their reads are answered from, and the orders a page has given.
/// The pages' owner (<see cref="CLuaWindows"/>) sets the game while a page gathers and takes the orders for the screen;
/// a part only reads the one and adds to the other.
/// </summary>
public sealed class CLuaPageGame
{
	/// <summary>
	/// The game being asked: set while a page gathers or an article of the Wiki's is built, null at every other time -
	/// as a page draws, with the game's hours running beside it - when a read answers as it does with no game.
	/// </summary>
	public CGameState? State { get; set; }

	/// <summary>The orders the pages have given since they were last taken: the screen posts them to the game.</summary>
	public List<CCommand> Posted { get; } = new();

	/// <summary>The country of the tag a call's first argument gives, whatever its case, or none.</summary>
	public CCountry? Country(CLuaCall call)
	{
		string tag = call.String(1);
		return State?.Countries.FirstOrDefault(c => string.Equals(c.Tag.Value, tag, StringComparison.OrdinalIgnoreCase));
	}

	/// <summary>A figure of the game's as the Lua's number.</summary>
	internal static double Number(CFixedPoint value) => value.Raw / (double)CFixedPoint.Scale;

	/// <summary>A figure of the Lua's as thousandths, to the nearest; one below nought is nought.</summary>
	internal static CFixedPoint Fixed(double value)
	{
		return double.IsFinite(value) && value > 0 ? new CFixedPoint((long)Math.Round(Math.Min(value, 1e12) * CFixedPoint.Scale)) : CFixedPoint.Zero;
	}

	/// <summary>Names as one text, a line each, sorted without case.</summary>
	internal static string Joined(IEnumerable<string> names)
	{
		return string.Join("\n", names.OrderBy(name => name, StringComparer.OrdinalIgnoreCase));
	}
}
