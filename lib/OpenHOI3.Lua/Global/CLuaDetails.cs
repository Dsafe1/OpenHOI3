using System.Collections.Generic;
using System.Linq;
using System.Text;
using OpenHOI3.Lua.Native;

namespace OpenHOI3.Lua.Global;

/// <summary>
/// The larger reads of the game a page makes in its <c>Collect</c>: <c>OpenHOI3.LeaderDetails(id)</c>,
/// <c>OpenHOI3.ProvinceDetails(id)</c> and <c>OpenHOI3.OrderOfBattle(tag)</c>. The first two have the shape BiceLib's
/// reads have on the original, so that the mod's data function asks whichever is there
/// (<c>docs/mechanics/modwindows.md</c>, section 6).
/// </summary>
public sealed class CLuaDetails : ILuaGlobalPart
{
	private readonly CLuaPageGame _game;

	public CLuaDetails(CLuaPageGame game)
	{
		_game = game;
	}

	public IReadOnlyList<string> Members { get; } = new[] { "LeaderDetails", "ProvinceDetails", "OrderOfBattle" };

	public IReadOnlyDictionary<string, CLuaFunction> Natives => new Dictionary<string, CLuaFunction>
	{
		["leader"] = LeaderDetails,
		["province"] = ProvinceDetails,
		["oob"] = OrderOfBattle,
	};

	public string Glue => CLuaGlobal.Lines +
		// Where the running game has a leader: nil for none of that number, else whether he is in service and, where
		// he commands a unit, its name and the province it stands in.
		"OpenHOI3.LeaderDetails = function(id) local known, active, unit, province = leader(tonumber(id) or -1) " +
		"if not known then return nil end " +
		"return { active = active, unit_name = unit, province_id = province } end " +
		// A province's own figures, in thousandths as the mod's data divides them: nil for no province of that number.
		"OpenHOI3.ProvinceDetails = function(id) " +
		"local known, supply, fuel, oil, metal, energy, rares, manpower, leadership, lic, loil, lenergy, lmetal, lrares, lleadership = province(tonumber(id) or -1) " +
		"if not known then return nil end " +
		"return { id = tonumber(id), supply_pool = supply, fuel_pool = fuel, oil = oil, metal = metal, energy = energy, rares = rares, " +
		"manpower = manpower, leadership = leadership, modifiers = { local_ic = lic, local_oil = loil, local_energy = lenergy, " +
		"local_metal = lmetal, local_rares = lrares, local_leadership = lleadership } } end " +
		// A country's order of battle, every unit with what it holds: a line a unit and a line a regiment, their parts
		// by tabs, made into tables here. A unit's parent is the number of the unit over it, 0 for none.
		"OpenHOI3.OrderOfBattle = function(tag) local units, byId = {}, {} " +
		"for _, line in ipairs(lines(oob(tostring(tag)))) do local p = {} " +
		"for part in string.gmatch(line .. '\\t', '(.-)\\t') do p[#p + 1] = part end " +
		"if p[1] == 'U' then local unit = { id = tonumber(p[2]), parent = tonumber(p[3]), branch = p[4], kind = p[5], name = p[6], " +
		"province = tonumber(p[7]), supply = tonumber(p[11]), fuel = tonumber(p[12]), supply_used = tonumber(p[13]), fuel_used = tonumber(p[14]), " +
		"dug_in = tonumber(p[15]), combined_arms = tonumber(p[16]), cooldown = tonumber(p[17]), orders = p[18], regiments = {} } " +
		"if p[8] ~= '' or p[9] ~= '-1' then unit.leader = { name = p[8], skill = tonumber(p[9]), max_skill = tonumber(p[10]) } end " +
		"units[#units + 1] = unit byId[unit.id] = unit " +
		"elseif p[1] == 'R' and byId[tonumber(p[2])] ~= nil then local regiments = byId[tonumber(p[2])].regiments " +
		"regiments[#regiments + 1] = { name = p[3], type = p[4], strength = tonumber(p[5]), organisation = tonumber(p[6]) } end end " +
		"return units end";

	/// <summary>
	/// A leader by his number: whether there is one, whether he is in service, and where he commands a unit its name
	/// and the province it stands in - neither where he commands none.
	/// </summary>
	private int LeaderDetails(CLuaCall call)
	{
		if (_game.State is not { } state || !state.Leaders.TryGetValue(call.Integer(1), out Sim.Leaders.CLeader? leader))
		{
			return call.Return(false);
		}
		bool active = leader.Country is { } tag && state.Country(tag) is { } country && country.ActiveLeaders.Contains(leader);
		return leader.Unit is { } unit
			? call.ReturnMany(true, active, unit.Name, (double)unit.Location)
			: call.ReturnMany(true, active);
	}

	/// <summary>
	/// A province's own figures by its number, each in thousandths: what lies there of supplies and of fuel, what it
	/// makes now of crude oil, metal, energy and rare materials, its manpower and leadership, and its own modifier of
	/// six kinds - IC, crude oil, energy, metal, rare materials, leadership. Nothing for no such province. The shape
	/// is the one BiceLib's read has on the original, so that the mod's data asks whichever is there.
	/// </summary>
	private int ProvinceDetails(CLuaCall call)
	{
		int id = call.Integer(1);
		if (_game.State is not { } state || id < 1 || id >= state.Provinces.Count)
		{
			return call.Return(false);
		}
		Sim.Provinces.CProvince province = state.Province(id);
		double Made(Sim.Economy.EGoods goods) => province.CurrentProducing[goods].Raw;
		double Local(string kind) => province.Modifier[kind].Raw;
		return call.ReturnMany(true,
			(double)province.Pool[Sim.Economy.EGoods.Supplies].Raw, (double)province.Pool[Sim.Economy.EGoods.Fuel].Raw,
			Made(Sim.Economy.EGoods.CrudeOil), Made(Sim.Economy.EGoods.Metal), Made(Sim.Economy.EGoods.Energy),
			Made(Sim.Economy.EGoods.RareMaterials), (double)province.Manpower.Raw, (double)province.Leadership.Raw,
			Local("local_ic"), Local("local_crude_oil"), Local("local_energy"), Local("local_metal"),
			Local("local_rare_materials"), Local("local_leadership"));
	}

	/// <summary>
	/// A country's units, a line each and a line for each regiment under its unit's, the parts by tabs: for a unit
	/// <c>U</c>, its number, its parent's (0 for none), its branch, its kind, its name, its province, its leader's
	/// name, skill and highest skill (-1 for no leader), the supplies and the fuel it gets as a share, what it uses a
	/// day of each, how far it is dug in, its combined arms bonus, the hours it may not attack, and its orders; for
	/// a regiment <c>R</c>, its unit's number, its name, its type, its strength and its organisation.
	/// </summary>
	private int OrderOfBattle(CLuaCall call)
	{
		if (_game.State is not { } state || _game.Country(call) is not { } country)
		{
			return call.Return("");
		}
		var text = new StringBuilder();
		// A name as plain text: the parts' separators taken out, and the colour escapes a name may carry - the
		// section sign and the letter after it - which the game's own text draws as colour and a page would as letters.
		static string Clean(string name)
		{
			var plain = new StringBuilder(name.Length);
			for (int i = 0; i < name.Length; i++)
			{
				char c = name[i];
				if (c == '§')
				{
					i++;
				}
				else
				{
					plain.Append(c is '\t' or '\n' or '\r' ? ' ' : c);
				}
			}
			return plain.ToString();
		}
		static string Figure(double value) => value.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
		static double Number(Sim.CFixedPoint value) => CLuaPageGame.Number(value);
		// Every unit from the top ones down, each before what stands under it.
		foreach (Sim.Units.CUnit unit in country.AllUnits())
		{
			if (unit.IsRemoved)
			{
				continue;
			}
			(string branch, string kind) = unit.Kind switch
			{
				Sim.Units.EUnitKind.Theatre => ("land", "Theatre"),
				Sim.Units.EUnitKind.ArmyGroup => ("land", "Army group"),
				Sim.Units.EUnitKind.Army => ("land", "Army"),
				Sim.Units.EUnitKind.Corps => ("land", "Corps"),
				Sim.Units.EUnitKind.Division => ("land", "Division"),
				Sim.Units.EUnitKind.Navy => ("naval", "Fleet"),
				_ => ("air", "Air wing"),
			};
			bool holds = unit.SubUnits.Count > 0;
			double combined = unit.Kind == Sim.Units.EUnitKind.Division && holds
				? Number(Sim.Units.CCombinedArms.Bonus(state, country, unit.SubUnits.Select(subUnit => subUnit.Type)))
				: 0.0;
			var orders = new List<string>();
			if (unit.IsPrioritised)
			{
				orders.Add("priority");
			}
			if (unit.MayReinforce)
			{
				orders.Add("reinforcing");
			}
			if (unit.MayUpgrade)
			{
				orders.Add("upgrading");
			}
			text.Append("U\t").Append(unit.Id).Append('\t').Append(unit.Parent is { IsRemoved: false } parent ? parent.Id : 0).Append('\t')
				.Append(branch).Append('\t').Append(kind).Append('\t').Append(Clean(unit.Name)).Append('\t').Append(unit.Location).Append('\t')
				.Append(unit.Leader is { } leader ? Clean(leader.Name) : "").Append('\t')
				.Append(unit.Leader?.Skill ?? -1).Append('\t').Append(unit.Leader?.MaxSkill ?? -1).Append('\t')
				.Append(Figure(Number(unit.SuppliesReceived))).Append('\t').Append(Figure(Number(unit.FuelReceived))).Append('\t')
				.Append(Figure(holds ? Number(Sim.Units.CUnitSupply.SupplyConsumption(state, country, unit)) : 0.0)).Append('\t')
				.Append(Figure(holds ? Number(Sim.Units.CUnitSupply.FuelConsumption(state, country, unit)) : 0.0)).Append('\t')
				.Append(Figure(Number(unit.DigIn))).Append('\t').Append(Figure(combined)).Append('\t')
				.Append(Figure(Number(unit.AttackDelay))).Append('\t').Append(string.Join(' ', orders)).Append('\n');
			foreach (Sim.Units.CSubUnit regiment in unit.SubUnits)
			{
				text.Append("R\t").Append(unit.Id).Append('\t').Append(Clean(regiment.Name)).Append('\t').Append(regiment.Type.Key).Append('\t')
					.Append(Figure(Number(regiment.Strength))).Append('\t').Append(Figure(Number(regiment.Organisation))).Append('\n');
			}
		}
		return call.Return(text.ToString());
	}
}
