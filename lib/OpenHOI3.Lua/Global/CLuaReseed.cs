using System;
using System.Collections.Generic;
using OpenHOI3.Lua.Native;

namespace OpenHOI3.Lua.Global;

/// <summary>
/// The game's seed as a page reads it, <c>OpenHOI3.Seed()</c>, and the order that seeds it again,
/// <c>OpenHOI3.Reseed([seed])</c> (<c>docs/mechanics/modwindows.md</c>, section 6.6): for testing by hand, where a battle
/// played again from one save would otherwise go the same way each time.
/// </summary>
public sealed class CLuaReseed : ILuaGlobalPart
{
	/// <summary>The largest seed: a seed is a whole number of 32 bits.</summary>
	private const double LargestSeed = uint.MaxValue;

	private readonly CLuaPageGame _game;

	/// <summary>Where a seed not given is taken from: a draw over the whole range of seeds.</summary>
	private readonly Func<uint> _draw;

	public CLuaReseed(CLuaPageGame game, Func<uint>? draw = null)
	{
		_game = game;
		_draw = draw ?? DrawnSeed;
	}

	/// <summary>Whether this machine may give an order that is the host's alone (<see cref="Sim.Commands.IHostOrder"/>).</summary>
	public Func<bool> MayGiveHostOrders { get; set; } = () => true;

	public IReadOnlyList<string> Members { get; } = new[] { "Seed", "Reseed" };

	public IReadOnlyDictionary<string, CLuaFunction> Natives => new Dictionary<string, CLuaFunction>
	{
		["seed"] = Seed,
		["reseed"] = Reseed,
	};

	public string Glue =>
		"OpenHOI3.Seed = function() local seed, may_change = seed() " +
		"if seed == nil then return nil end " +
		"return { seed = seed, may_change = may_change } end " +
		"OpenHOI3.Reseed = function(seed) return reseed(seed) end";

	/// <summary>The seed the game holds and whether this machine may seed it again; nothing with no game to ask.</summary>
	private int Seed(CLuaCall call)
	{
		if (_game.State is not { } state)
		{
			return 0;
		}
		return call.ReturnMany((double)state.Seed, MayGiveHostOrders());
	}

	/// <summary>
	/// An order to seed the game again, kept for the screen to post: with the seed given, a whole number from 0 to
	/// 4294967295, or one drawn at random. It asks no game, so a page may give it as it draws. Answers the seed ordered,
	/// or nothing where this machine is not the host's or the seed given is no such number.
	/// </summary>
	private int Reseed(CLuaCall call)
	{
		// A refusal answers nil itself, so that a page may write what it was answered.
		if (!MayGiveHostOrders())
		{
			return call.Return(null);
		}
		uint seed;
		if (call.TypeOf(1) is ELuaType.None or ELuaType.Nil)
		{
			seed = _draw();
		}
		else
		{
			double given = call.Number(1);
			if (given < 0 || given > LargestSeed || Math.Floor(given) != given)
			{
				return call.Return(null);
			}
			seed = (uint)given;
		}
		_game.Posted.Add(new Sim.Commands.CReseedCommand(seed));
		return call.Return((double)seed);
	}

	/// <summary>
	/// A seed drawn from the program's own source, any of the 4294967296 as likely. Not the clock's, as a new game's is:
	/// its ticks' two halves folded together change only in their low digits from one press to the next minutes later,
	/// so every seed of an afternoon began with the same figure (the user's, 2026-12-15). Chosen where the order is given
	/// and carried in it, so nothing of the game hangs on where it came from.
	/// </summary>
	private static uint DrawnSeed()
	{
		return (uint)Random.Shared.NextInt64(0, 1L << 32);
	}
}
