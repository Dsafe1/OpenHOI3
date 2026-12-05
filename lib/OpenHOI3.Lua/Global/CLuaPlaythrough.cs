using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OpenHOI3.Lua.Native;
using OpenHOI3.Sim;

namespace OpenHOI3.Lua.Global;

/// <summary>
/// <c>OpenHOI3.Playthrough</c>: an enhanced game's playthrough record as a page reads it
/// (<c>docs/mechanics/playthrough.md</c>, section 6) - the tables and their columns, the names of the coded figures,
/// the two questions the engine answers - a column holding a value, and a span of hours - each row a table of its
/// columns by name, and the pages' questions made of them: a unit's, a battle's, a leader's and so on. Read as the
/// page collects, while the game runs no hours.
/// </summary>
public sealed class CLuaPlaythrough : ILuaGlobalPart
{
	private readonly CLuaPageGame _game;
	private readonly Func<string, string> _localise;

	/// <param name="localise">The localisation played, which a war's name is written out in.</param>
	public CLuaPlaythrough(CLuaPageGame game, Func<string, string> localise)
	{
		_game = game;
		_localise = localise;
	}

	public IReadOnlyList<string> Members { get; } = new[] { "Playthrough" };

	public IReadOnlyDictionary<string, CLuaFunction> Natives => new Dictionary<string, CLuaFunction>
	{
		["pt_on"] = call => call.Return(_game.State is { } game && Sim.Playthrough.CPlaythrough.IsRecording(game)),
		["pt_tables"] = Tables,
		["pt_names"] = Names,
		["pt_find"] = Find,
		["pt_between"] = Between,
		["pt_war_name"] = WarName,
	};

	public string Glue => CLuaGlobal.Lines +
		"local pt_columns = nil " +
		"local function pt_split(line) local p = {} for part in string.gmatch(line .. '\\t', '(.-)\\t') do p[#p + 1] = part end return p end " +
		"local function pt_known() if pt_columns ~= nil then return pt_columns end local known = {} local any = false " +
		"for _, line in ipairs(lines(pt_tables())) do local p = pt_split(line) local columns = {} " +
		"for column in string.gmatch(p[2] or '', '[^,]+') do columns[#columns + 1] = { name = column:gsub('^%$', ''), text = column:sub(1, 1) == '$' } end " +
		"known[p[1]] = columns any = true end if any then pt_columns = known end return known end " +
		"local function pt_rows(name, joined) local columns = pt_known()[name] local list = {} if columns == nil then return list end " +
		"for _, line in ipairs(lines(joined)) do local p = pt_split(line) " +
		"local row = { hour = tonumber(p[1]), date = p[2], hour_of_day = tonumber(p[3]) } " +
		"for i, column in ipairs(columns) do local value = p[i + 3] if column.text then row[column.name] = value else row[column.name] = tonumber(value) end end " +
		"list[#list + 1] = row end return list end " +
		"local function pt_first(list) return list[1] end " +
		"local P = {} OpenHOI3.Playthrough = P " +
		"P.Recording = function() return pt_on() end " +
		"P.Tables = function() local tables = {} for name, columns in pairs(pt_known()) do local list = {} " +
		"for i, column in ipairs(columns) do list[i] = column.name end tables[name] = list end return tables end " +
		"P.Names = function() local names = {} for _, line in ipairs(lines(pt_names())) do local p = pt_split(line) local list = {} local i = 0 " +
		"for name in string.gmatch(p[2] or '', '[^,]+') do list[i] = name i = i + 1 end names[p[1]] = list end return names end " +
		"P.Find = function(name, column, value, from, to, most) return pt_rows(tostring(name), pt_find(tostring(name), tostring(column), value, from, to, most)) end " +
		"P.Between = function(name, from, to, most) return pt_rows(tostring(name), pt_between(tostring(name), from, to, most)) end " +
		"P.Unit = function(id) id = tonumber(id) return { created = pt_first(P.Find('unit_created', 'unit', id)), " +
		"removed = pt_first(P.Find('unit_removed', 'unit', id)), renamed = P.Find('unit_renamed', 'unit', id), owners = P.Find('unit_owner', 'unit', id), " +
		"parents = P.Find('unit_parent', 'unit', id), children = P.Find('unit_parent', 'to', id), leaders = P.Find('unit_leader', 'unit', id), " +
		"brigades = P.Find('brigade_created', 'unit', id), brigades_in = P.Find('brigade_moved', 'to', id), brigades_out = P.Find('brigade_moved', 'from', id), " +
		"battles = P.Find('battle_unit', 'unit', id), months = P.Find('unit_month', 'unit', id), losses = P.Find('losses', 'unit', id), " +
		"convoy_raids = P.Find('convoy_raid', 'unit', id) } end " +
		"P.UnitMoves = function(id, from, to, most) return P.Find('unit_moved', 'unit', tonumber(id), from, to, most) end " +
		"P.Brigade = function(id) id = tonumber(id) return { created = pt_first(P.Find('brigade_created', 'brigade', id)), " +
		"moves = P.Find('brigade_moved', 'brigade', id), sunk = pt_first(P.Find('ship_sunk', 'brigade', id)), sank = P.Find('ship_sunk', 'by', id), " +
		"removed = pt_first(P.Find('brigade_removed', 'brigade', id)) } end " +
		"P.Battle = function(n) n = tonumber(n) return { started = pt_first(P.Find('battle_started', 'battle', n)), " +
		"ended = pt_first(P.Find('battle_ended', 'battle', n)), countries = P.Find('battle_country', 'battle', n), units = P.Find('battle_unit', 'battle', n) } end " +
		"P.Leader = function(id) id = tonumber(id) return { ranks = P.Find('leader_rank', 'leader', id), skills = P.Find('leader_skill', 'leader', id), " +
		"traits = P.Find('leader_trait', 'leader', id), left = pt_first(P.Find('leader_left', 'leader', id)), given = P.Find('unit_leader', 'to', id), " +
		"relieved = P.Find('unit_leader', 'from', id), attacked = P.Find('battle_ended', 'attacker_leader', id), " +
		"defended = P.Find('battle_ended', 'defender_leader', id), in_battles = P.Find('battle_unit', 'leader', id), " +
		"units_lost = P.Find('unit_removed', 'leader', id) } end " +
		"P.War = function(n) n = tonumber(n) return { name = pt_war_name(n), started = pt_first(P.Find('war_started', 'war', n)), " +
		"ended = pt_first(P.Find('war_ended', 'war', n)), sides = P.Find('war_side', 'war', n), battles = P.Find('battle_ended', 'war', n), " +
		"surrenders = P.Find('surrender', 'war', n) } end " +
		"P.Country = function(tag, from, to) tag = tostring(tag) local function f(name, column) return P.Find(name, column, tag, from, to) end " +
		"return { months = f('country_month', 'country'), ministers = f('minister', 'country'), laws = f('law', 'country'), " +
		"technologies = f('technology', 'country'), factions = f('faction', 'country'), overlords = f('overlord', 'country'), " +
		"annexed = pt_first(P.Find('annexed', 'country', tag)), annexations = f('annexed', 'by'), events = f('event', 'country'), " +
		"decisions = f('decision', 'country'), wars = f('war_side', 'country'), battles = f('battle_country', 'country'), " +
		"units_created = f('unit_created', 'owner'), units_removed = f('unit_removed', 'owner'), losses = f('losses', 'owner'), " +
		"reinforced = f('country_reinforced', 'country'), " +
		"fronts = f('front_month', 'country'), raids = f('convoy_raid', 'raider'), raided = f('convoy_raid', 'convoy'), " +
		"parties = f('party_month', 'country'), surrenders = f('surrender', 'country'), gained = f('province_owner', 'to'), " +
		"lost = f('province_owner', 'from') } end " +
		"P.Province = function(p, from, to) p = tonumber(p) local function f(name) return P.Find(name, 'province', p, from, to) end " +
		"return { battles = f('battle_started'), raids = f('convoy_raid'), stationed = f('unit_month'), fronts = f('front_province'), " +
		"events = f('event'), owners = f('province_owner') } end " +
		"P.Minister = function(id) return P.Find('minister', 'minister', tonumber(id)) end";

	/// <summary>Each table: its name, then its columns apart by commas, a text column's after <c>$</c> - a line a table.</summary>
	private int Tables(CLuaCall call)
	{
		if (_game.State is not { } state)
		{
			return call.Return("");
		}
		return call.Return(string.Join("\n", state.Playthrough.Tables.Select(table => table.Name + "\t"
			+ string.Join(",", table.Columns.Select((column, i) => table.IsText[i] ? "$" + column : column)))));
	}

	/// <summary>
	/// <c>Playthrough.War(n).name</c>: the war of that number - its place in the game's wars, from 1 - named as the Wiki's
	/// war page names it (<c>CWarText.Name</c>, in a library this one does not reference): the history's name, or a
	/// declaration's written out in the localisation played; nil where there is no such war. Asked of the war itself,
	/// never kept in the record, and answered as the rest of <c>OpenHOI3.Playthrough</c> is: while the page collects, the
	/// game bound and running no hours - asked as the page draws, it is nil, as <c>War(n)</c>'s rows are empty then
	/// (playthrough.md, section 6).
	/// </summary>
	private int WarName(CLuaCall call)
	{
		if (_game.State is not { } state || call.TypeOf(1) != ELuaType.Number || call.Integer(1) is var n && (n < 1 || n > state.Wars.Count))
		{
			return call.Return(null);
		}
		Sim.Wars.CWar war = state.Wars[n - 1];
		return call.Return(war.MadeName?.Text(_localise) ?? war.Name);
	}

	/// <summary>The names the coded columns' numbers stand for: removal reasons, loss causes, battle kinds and settlements, a line each.</summary>
	private int Names(CLuaCall call)
	{
		static string Line(string name, Type codes) => name + "\t" + string.Join(",", Enum.GetNames(codes));
		return call.Return(string.Join("\n", Line("reason", typeof(Sim.Units.EUnitRemoval)), Line("cause", typeof(Sim.Units.ELossCause)),
			Line("kind", typeof(Sim.Combat.ECombatKind)), Line("how", typeof(Sim.Playthrough.ESettlement)), Line("pact", typeof(Sim.Playthrough.EPact))));
	}

	/// <summary>
	/// <c>Find(table, column, value, from, to, most)</c>: the rows of a table whose column holds a value - a text column's by
	/// its text - recorded from one hour up to another, at most so many; through the column's index where it has one. Each
	/// row a line: the hour, its date, the hour of the day, then its figures, a text column's as its text.
	/// </summary>
	private int Find(CLuaCall call)
	{
		if (_game.State is not { } state || Table(state, call, 1) is not { } table
			|| call.TypeOf(2) != ELuaType.String || table.ColumnOf(call.String(2)) is var column && column < 0)
		{
			return call.Return("");
		}
		int value;
		if (table.IsText[column])
		{
			value = call.TypeOf(3) == ELuaType.String ? state.Playthrough.Texts.Find(call.String(3)) : 0;
			if (value == 0)
			{
				return call.Return("");
			}
		}
		else
		{
			value = call.TypeOf(3) == ELuaType.Number ? call.Integer(3) : 0;
		}
		(long from, long to, int most) = Range(call, 4);
		return call.Return(Rows(state, table, table.Where(column, value, from, to), most));
	}

	/// <summary><c>Between(table, from, to, most)</c>: a table's rows recorded from one hour up to another, at most so many.</summary>
	private int Between(CLuaCall call)
	{
		if (_game.State is not { } state || Table(state, call, 1) is not { } table)
		{
			return call.Return("");
		}
		(long from, long to, int most) = Range(call, 2);
		(int first, int end) = table.Between(from, to);
		return call.Return(Rows(state, table, Enumerable.Range(first, end - first), most));
	}

	private static Sim.Playthrough.CPlaythroughTable? Table(CGameState state, CLuaCall call, int argument)
	{
		return call.TypeOf(argument) == ELuaType.String ? state.Playthrough.TableNamed(call.String(argument)) : null;
	}

	/// <summary>From, to and most from the arguments at <paramref name="first"/>: the whole game and every row where not given.</summary>
	private static (long From, long To, int Most) Range(CLuaCall call, int first)
	{
		long from = call.TypeOf(first) == ELuaType.Number ? (long)call.Number(first) : 0;
		long to = call.TypeOf(first + 1) == ELuaType.Number ? (long)call.Number(first + 1) : long.MaxValue;
		int most = call.TypeOf(first + 2) == ELuaType.Number ? Math.Max(0, call.Integer(first + 2)) : int.MaxValue;
		return (from, to, most);
	}

	private static string Rows(CGameState state, Sim.Playthrough.CPlaythroughTable table, IEnumerable<int> rows, int most)
	{
		var text = new StringBuilder();
		int written = 0;
		foreach (int row in rows)
		{
			if (written++ >= most)
			{
				break;
			}
			int hour = table.Hours[row];
			text.Append(hour).Append('\t').Append(CDate.FromDayNumber(hour / CGameState.HoursPerDay)).Append('\t')
				.Append(hour % CGameState.HoursPerDay);
			for (int column = 0; column < table.Columns.Length; column++)
			{
				int figure = table[row, column];
				text.Append('\t');
				if (table.IsText[column])
				{
					text.Append(state.Playthrough.Texts.Text(figure));
				}
				else
				{
					text.Append(figure);
				}
			}
			text.Append('\n');
		}
		return text.ToString();
	}
}
