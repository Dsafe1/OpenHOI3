using System.Collections.Generic;
using OpenHOI3.Lua.Native;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Lua.Global;

/// <summary>
/// A country's two conversions as a page reads them, <c>OpenHOI3.Conversion(tag)</c>, and the order that sets one,
/// <c>OpenHOI3.SetConversion(tag, which, own, per_day, keep, target)</c> (<c>docs/mechanics/ic.md</c>, section 4.1;
/// <c>docs/mechanics/modwindows.md</c>, sections 6 and 6.1).
/// </summary>
public sealed class CLuaConversions : ILuaGlobalPart
{
	private readonly CLuaPageGame _game;

	public CLuaConversions(CLuaPageGame game)
	{
		_game = game;
	}

	public IReadOnlyList<string> Members { get; } = new[] { "Conversion", "SetConversion" };

	public IReadOnlyDictionary<string, CLuaFunction> Natives => new Dictionary<string, CLuaFunction>
	{
		["conversion"] = Conversion,
		["setconversion"] = SetConversion,
	};

	public string Glue =>
		"OpenHOI3.Conversion = function(tag) " +
		"local played, rate, ecap, efloor, ccap, energy, crude, fuel, eo, ep, ek, et, co, cp, ck, ct = conversion(tostring(tag)) " +
		"if played == nil then return nil end " +
		"return { played = played, oil_rate = rate, energy_cap = ecap, energy_floor = efloor, crude_cap = ccap, " +
		"energy = energy, crude_oil = crude, fuel = fuel, " +
		"energy_conversion = { own = eo, per_day = ep, keep = ek, target = et }, " +
		"crude_oil_conversion = { own = co, per_day = cp, keep = ck, target = ct } } end " +
		"OpenHOI3.SetConversion = function(tag, which, own, per_day, keep, target) " +
		"return setconversion(tostring(tag), tostring(which), own and true or false, " +
		"tonumber(per_day) or 0, tonumber(keep) or 0, tonumber(target) or 0) end";

	/// <summary>
	/// A country's two conversions as sixteen figures, which the Lua's side makes a table of: whether a person plays it,
	/// the crude oil one energy makes, the most energy a day, the energy kept for industry, the most crude oil a day,
	/// the energy, crude oil and fuel it holds, and each setting's four. Nothing where no game is asked or the tag is
	/// no country's.
	/// </summary>
	private int Conversion(CLuaCall call)
	{
		if (_game.State is not { } state || _game.Country(call) is not { } country)
		{
			return 0;
		}
		Sim.Economy.CGoodsPool? pool = state.Stockpile(country);
		double Held(Sim.Economy.EGoods goods) => pool is null ? 0.0 : CLuaPageGame.Number(pool[goods]);
		Sim.Economy.CConversionSetting energy = country.EnergyConversion;
		Sim.Economy.CConversionSetting crude = country.CrudeOilConversion;
		return call.ReturnMany(
			state.Played.Contains(country.Tag),
			CLuaPageGame.Number(Sim.Economy.CConversions.OilRate(country)),
			CLuaPageGame.Number(Sim.Economy.CConversions.EnergyCapacity(country)),
			CLuaPageGame.Number(Sim.Economy.CConversions.EnergyFloor(country)),
			CLuaPageGame.Number(Sim.Economy.CConversions.CrudeOilCapacity(country)),
			Held(Sim.Economy.EGoods.Energy), Held(Sim.Economy.EGoods.CrudeOil), Held(Sim.Economy.EGoods.Fuel),
			energy.Own, CLuaPageGame.Number(energy.PerDay), CLuaPageGame.Number(energy.Keep), CLuaPageGame.Number(energy.Target),
			crude.Own, CLuaPageGame.Number(crude.PerDay), CLuaPageGame.Number(crude.Keep), CLuaPageGame.Number(crude.Target));
	}

	/// <summary>
	/// An order to set one of a country's conversions, kept for the screen to post: <c>energy</c> or <c>crude_oil</c>,
	/// whether the country sets it itself, and the three figures in a stockpile's units. It asks no game, so a page may
	/// give it as it draws - on the press of a button. Answers whether the order was understood.
	/// </summary>
	private int SetConversion(CLuaCall call)
	{
		Sim.Economy.EConversion? which = call.String(2) switch
		{
			"energy" => Sim.Economy.EConversion.EnergyIntoCrudeOil,
			"crude_oil" => Sim.Economy.EConversion.CrudeOilIntoFuel,
			_ => null,
		};
		string tag = call.String(1);
		if (which is not { } conversion || tag.Length != 3)
		{
			return call.Return(false);
		}
		_game.Posted.Add(new Sim.Commands.CSetConversionCommand(new CCountryTag(tag.ToUpperInvariant()), conversion, call.Boolean(3),
			CLuaPageGame.Fixed(call.Number(4)), CLuaPageGame.Fixed(call.Number(5)), CLuaPageGame.Fixed(call.Number(6))));
		return call.Return(true);
	}
}
