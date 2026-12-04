using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using OpenHOI3.Content;
using OpenHOI3.Content.Windows;
using OpenHOI3.Lua.Native;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Lua;

/// <summary>
/// The windows a mod defines for an enhanced game, as its Lua gives them (<c>docs/mechanics/modwindows.md</c>). Every
/// <c>.lua</c> file of <c>script/openhoi/windows</c>, over all the layers, is a page: the file returns a table with
/// the key of its name (<c>title</c>), its place on the menu (<c>order</c>), and two functions -
/// <c>Collect(player)</c>, which reads the game and answers whatever the page will show, and
/// <c>Draw(data, player)</c>, which draws that with <c>OpenHOI3.ImGui</c> (<see cref="CLuaImGui"/>). So a page is
/// added by adding its file, and nothing lists the pages in one place a submod would have to overwrite. The folder's
/// subfolders are walked too, for a mod to keep its pages in order by: a page's name is its path below the folder,
/// and a folder says nothing of the tab a page stands under.
///
/// The two are apart because a page is drawn every frame, the frames in which the game's hours run beside it among
/// them: <c>Draw</c> is given no game to ask, and reads only what <c>Collect</c> kept when the game stood still.
/// The pages run in a Lua state the screens have for themselves, never the one the AI's ministers run in.
/// </summary>
public sealed class CLuaWindows : IModPages
{
	/// <summary>The folder a mod keeps its pages in, a file a page.</summary>
	public const string Folder = "script/openhoi/windows";

	/// <summary>
	/// The Lua the pages are kept and called through, and what the engine gives them under <c>OpenHOI3</c> beside the
	/// widgets: <c>Localise(key)</c>, <c>CountryFlags(tag)</c> and <c>GlobalFlags()</c>, each list sorted by name.
	/// </summary>
	private const string Glue =
		"local localise, countryflags, globalflags = __ohoi_w_localise, __ohoi_w_countryflags, __ohoi_w_globalflags " +
		"local conversion, setconversion = __ohoi_w_conversion, __ohoi_w_setconversion " +
		"__ohoi_w_localise, __ohoi_w_countryflags, __ohoi_w_globalflags = nil, nil, nil " +
		"__ohoi_w_conversion, __ohoi_w_setconversion = nil, nil " +
		// A country's conversions as a page reads them, and the order that sets one (ic.md, section 4.1).
		"OpenHOI3.Conversion = function(tag) " +
		"local played, rate, ecap, efloor, ccap, energy, crude, fuel, eo, ep, ek, et, co, cp, ck, ct = conversion(tostring(tag)) " +
		"if played == nil then return nil end " +
		"return { played = played, oil_rate = rate, energy_cap = ecap, energy_floor = efloor, crude_cap = ccap, " +
		"energy = energy, crude_oil = crude, fuel = fuel, " +
		"energy_conversion = { own = eo, per_day = ep, keep = ek, target = et }, " +
		"crude_oil_conversion = { own = co, per_day = cp, keep = ck, target = ct } } end " +
		"OpenHOI3.SetConversion = function(tag, which, own, per_day, keep, target) " +
		"return setconversion(tostring(tag), tostring(which), own and true or false, " +
		"tonumber(per_day) or 0, tonumber(keep) or 0, tonumber(target) or 0) end " +
		// An enhanced game's rules as a page reads them, and the order that switches one fix (enhanced.md).
		"local rules, setfix = __ohoi_w_rules, __ohoi_w_setfix " +
		"__ohoi_w_rules, __ohoi_w_setfix = nil, nil " +
		"OpenHOI3.Rules = function() local enhanced, may_change, joined = rules() " +
		"if enhanced == nil then return nil end " +
		"local fixes = {} " +
		"for line in string.gmatch(joined or '', '[^\\n]+') do " +
		"local name, on, at_load = string.match(line, '^(.*)\\t(.*)\\t(.*)$') " +
		"fixes[#fixes + 1] = { name = name, on = on == '1', at_load = at_load == '1' } end " +
		"return { enhanced = enhanced, may_change = may_change, fixes = fixes } end " +
		"OpenHOI3.SetFix = function(name, on) return setfix(tostring(name), on and true or false) end " +
		"local pages, data = {}, {} " +
		"local function lines(joined) local list = {} " +
		"for line in string.gmatch(joined or '', '[^\\n]+') do list[#list + 1] = line end return list end " +
		"OpenHOI3.Localise = function(key) return localise(tostring(key)) end " +
		"OpenHOI3.CountryFlags = function(tag) return lines(countryflags(tostring(tag))) end " +
		"OpenHOI3.GlobalFlags = function() return lines(globalflags()) end " +
		// A country's variables and the modifiers it was given for a time, a row a line, the row's parts by tabs.
		"local countryvariables, countrymodifiers, refresh = __ohoi_w_countryvariables, __ohoi_w_countrymodifiers, __ohoi_w_refresh " +
		"__ohoi_w_countryvariables, __ohoi_w_countrymodifiers, __ohoi_w_refresh = nil, nil, nil " +
		"OpenHOI3.CountryVariables = function(tag) local list = {} " +
		"for _, line in ipairs(lines(countryvariables(tostring(tag)))) do " +
		"local name, value = string.match(line, '^(.*)\\t(.*)$') list[#list + 1] = { name = name, value = tonumber(value) or 0 } end " +
		"return list end " +
		"OpenHOI3.CountryModifiers = function(tag) local list = {} " +
		"for _, line in ipairs(lines(countrymodifiers(tostring(tag)))) do " +
		"local name, expires, never = string.match(line, '^(.*)\\t(.*)\\t(.*)$') " +
		"list[#list + 1] = { name = name, expires = expires, never = never == '1' } end " +
		"return list end " +
		// Two figures of a country the original's Lua cannot reach: its off-map IC, in whole IC, and the share of its
		// casualties that returns to its manpower, its modifier's and its technologies' together. Nil for no country.
		"local offmapic, trickleback = __ohoi_w_offmapic, __ohoi_w_trickleback __ohoi_w_offmapic, __ohoi_w_trickleback = nil, nil " +
		"OpenHOI3.OffmapIc = function(tag) return (offmapic(tostring(tag))) end " +
		"OpenHOI3.Trickleback = function(tag) return (trickleback(tostring(tag))) end " +
		// A page asks, as it draws, to gather again at once: what it shows hangs on a choice just made.
		"OpenHOI3.Refresh = function() refresh() end " +
		// A page opens a page of the Wiki's by its address, wiki://leader/272: the Wiki shows it (docs/mechanics/wiki.md).
		"local wikiopen = __ohoi_w_wikiopen __ohoi_w_wikiopen = nil " +
		"OpenHOI3.Wiki = OpenHOI3.Wiki or {} OpenHOI3.Wiki.Open = function(address) wikiopen(tostring(address)) end " +
		// Where the running game has a leader: nil for none of that number, else whether he is in service and, where
		// he commands a unit, its name and the province it stands in.
		"local leader = __ohoi_w_leader __ohoi_w_leader = nil " +
		"OpenHOI3.LeaderDetails = function(id) local known, active, unit, province = leader(tonumber(id) or -1) " +
		"if not known then return nil end " +
		"return { active = active, unit_name = unit, province_id = province } end " +
		// A province's own figures, in thousandths as the mod's data divides them: nil for no province of that number.
		"local province, oob = __ohoi_w_province, __ohoi_w_oob __ohoi_w_province, __ohoi_w_oob = nil, nil " +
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
		"return units end " +
		// The engine's own timing (modwindows.md, section 6.5): asking starts it, and it is read where the game is.
		"local profile, profilereset, profilestop = __ohoi_w_profile, __ohoi_w_profile_reset, __ohoi_w_profile_stop " +
		"__ohoi_w_profile, __ohoi_w_profile_reset, __ohoi_w_profile_stop = nil, nil, nil " +
		"OpenHOI3.Profile = { " +
		"Read = function() " +
		"local seconds, hours, hour_ms, hour_most, days, day_ms, day_most, last, steps, figures, decisions = profile() " +
		"if seconds == nil then return nil end " +
		"local result = { seconds = seconds, hours = hours, hour_ms = hour_ms, hour_most = hour_most, " +
		"days = days, day_ms = day_ms, day_most = day_most, last = {}, steps = {}, engine = {}, decisions = {} } " +
		"for _, line in ipairs(lines(decisions)) do " +
		"local name, orders, taken, ms, ask_ms, most_ms = string.match(line, '^(.*)\\t(.*)\\t(.*)\\t(.*)\\t(.*)\\t(.*)$') " +
		"result.decisions[#result.decisions + 1] = { name = name, orders = tonumber(orders), taken = tonumber(taken), " +
		"ms = tonumber(ms), ask_ms = tonumber(ask_ms), most_ms = tonumber(most_ms) } end " +
		"for value in string.gmatch(last, '%S+') do result.last[#result.last + 1] = tonumber(value) end " +
		"for _, line in ipairs(lines(steps)) do " +
		"local name, ms, calls, part, parent = string.match(line, '^(.*)\\t(.*)\\t(.*)\\t(.*)\\t(.*)$') " +
		"result.steps[#result.steps + 1] = { name = name, ms = tonumber(ms), calls = tonumber(calls), part = part == '1', parent = parent } end " +
		"for _, line in ipairs(lines(figures)) do local key, value = string.match(line, '^(.*)\\t(.*)$') " +
		"result.engine[key] = tonumber(value) end " +
		"return result end, " +
		"Reset = function() profilereset() end, " +
		"Stop = function() profilestop() end } " +
		// The program's log (modwindows.md, section 6.7): the lines after the last a page has, each a record between
		// separators. No game is asked, so a page may read it as it draws.
		"local logs = __ohoi_w_logs __ohoi_w_logs = nil " +
		"local logkinds = { 'info', 'warning', 'error', 'problem' } " +
		"OpenHOI3.Logs = { Read = function(after, most) " +
		"local first, last, joined = logs(tonumber(after) or 0, tonumber(most) or 0) local lines = {} " +
		"for record in string.gmatch(joined, '[^\\30]+') do " +
		"local number, time, kind, text = string.match(record, '^(%d+)\\31([^\\31]*)\\31(%d)\\31(.*)$') " +
		"if number ~= nil then lines[#lines + 1] = { number = tonumber(number), time = time, kind = logkinds[tonumber(kind) + 1], text = text } end end " +
		"return { first = first, last = last, lines = lines } end } " +
		// The interface on screen (modwindows.md, section 6.9): what is under the mouse, an element by its number, the
		// fonts, and an element's font changed - the screen's own and not the game's, so a page asks as it draws. Nil
		// where nothing inspects: a tool with no screen.
		"local ui_under, ui_element, ui_fonts, ui_setfont, ui_do = __ohoi_w_ui_under, __ohoi_w_ui_element, __ohoi_w_ui_fonts, __ohoi_w_ui_setfont, __ohoi_w_ui_do " +
		"__ohoi_w_ui_under, __ohoi_w_ui_element, __ohoi_w_ui_fonts, __ohoi_w_ui_setfont, __ohoi_w_ui_do = nil, nil, nil, nil, nil " +
		"local function ui_record(record) " +
		"local p = {} for part in string.gmatch(record .. '\\31', '([^\\31]*)\\31') do p[#p + 1] = part end " +
		"if #p < 11 then return nil end " +
		"return { id = tonumber(p[1]), name = p[2], kind = p[3], file = p[4], line = tonumber(p[5]), takes_mouse = p[6] == '1', " +
		"shown = p[7] == '1', has_font = p[8] == '1', font = p[9], declared_font = p[10], text = p[11] } end " +
		"OpenHOI3.Interface = { " +
		"UnderMouse = function() local held, joined = ui_under() if held == nil then return nil end local elements = {} " +
		"for record in string.gmatch(joined, '[^\\30]+') do local element = ui_record(record) " +
		"if element ~= nil then elements[#elements + 1] = element end end " +
		"return { held = held, elements = elements } end, " +
		"Element = function(id) local record = ui_element(tonumber(id) or -1) if record == nil then return nil end " +
		"return ui_record(string.gsub(record, '\\30', '')) end, " +
		"Fonts = function() local list = {} for line in string.gmatch(ui_fonts() or '', '[^\\n]+') do " +
		"local name, truetype, file = string.match(line, '^(.*)\\t(.*)\\t(.*)$') " +
		"if name ~= nil then list[#list + 1] = { name = name, true_type = truetype == '1', file = file } end end return list end, " +
		// Each answers one value, nil included, and not none: a page's tostring(...) of none is an error.
		"SetFont = function(id, font, every) local changed = ui_setfont(tonumber(id) or -1, tostring(font), every and true or false) return changed end, " +
		"Restore = function() return ui_do('restore') or 0 end, " +
		"Changed = function() return ui_do('changed') or 0 end, " +
		"Pick = function() ui_do('pick') end, " +
		"CancelPick = function() ui_do('cancel') end, " +
		"Picking = function() return ui_do('picking') == true end, " +
		"TakePicked = function() local picked = ui_do('picked') return picked end } " +
		// The game's date, and a date as the number of its day and back: years of 365 days, as the game counts.
		"local today, daynumber, dateof = __ohoi_w_today, __ohoi_w_daynumber, __ohoi_w_dateof " +
		"__ohoi_w_today, __ohoi_w_daynumber, __ohoi_w_dateof = nil, nil, nil " +
		"OpenHOI3.Today = function() local year, month, day, hour, number = today() if year == nil then return nil end " +
		"return { year = year, month = month, day = day, hour = hour, day_number = number } end " +
		"OpenHOI3.DayNumber = function(year, month, day) return daynumber(tonumber(year) or 0, tonumber(month) or 0, tonumber(day) or 0) end " +
		"OpenHOI3.DateOf = function(number) return dateof(tonumber(number) or 0) end " +
		// An enhanced game's record of finished battles (combatreports.md): a country's counted over days, by kind,
		// and its last ones.
		"local tally, lastcombats = __ohoi_w_combattally, __ohoi_w_lastcombats __ohoi_w_combattally, __ohoi_w_lastcombats = nil, nil " +
		"OpenHOI3.CombatTally = function(tag, from_day, to_day) local joined, recorded = tally(tostring(tag), tonumber(from_day) or 0, tonumber(to_day) or 0) " +
		"local result = { recorded = recorded or 0 } " +
		"for _, line in ipairs(lines(joined)) do local p = {} for part in string.gmatch(line .. '\\t', '(.-)\\t') do p[#p + 1] = part end " +
		"result[p[1]] = { combats = tonumber(p[2]), won = tonumber(p[3]), lost = tonumber(p[4]), as_attacker = tonumber(p[5]), " +
		"as_defender = tonumber(p[6]), kills = tonumber(p[7]), losses = tonumber(p[8]) } end " +
		"return result end " +
		"OpenHOI3.LastCombats = function(tag, count) local list = {} " +
		"for _, line in ipairs(lines(lastcombats(tostring(tag), tonumber(count) or 16))) do local p = {} " +
		"for part in string.gmatch(line .. '\\t', '(.-)\\t') do p[#p + 1] = part end " +
		"list[#list + 1] = { ended = p[1], kind = p[2], result = p[3], role = p[4], against = p[5], enemy_losses = tonumber(p[6]), " +
		"enemy_men = tonumber(p[7]), own_losses = tonumber(p[8]), own_men = tonumber(p[9]), province = tonumber(p[10]) } end " +
		"return list end " +
		// An enhanced game's statistics record (statisticsrecord.md, section 7): whether it is kept, its series and
		// countries, one series of one country as numbers a day, and the whole of it written out as files.
		"local st_on, st_names, st_countries, st_series, st_export = __ohoi_w_st_on, __ohoi_w_st_names, __ohoi_w_st_countries, __ohoi_w_st_series, __ohoi_w_st_export " +
		"__ohoi_w_st_on, __ohoi_w_st_names, __ohoi_w_st_countries, __ohoi_w_st_series, __ohoi_w_st_export = nil, nil, nil, nil, nil " +
		"OpenHOI3.Statistics = { " +
		"Collecting = function() return st_on() end, " +
		"Names = function() return lines(st_names()) end, " +
		"Countries = function() return lines(st_countries()) end, " +
		"Series = function(tag, name) local first, joined = st_series(tostring(tag), tostring(name)) " +
		"if first == nil then return nil end local values = {} " +
		"for value in string.gmatch(joined, '%S+') do values[#values + 1] = tonumber(value) end " +
		"return { first_day = first, values = values } end, " +
		"Export = function() return st_export() end } " +
		// An enhanced game's playthrough record (playthrough.md, section 6): the tables and their columns, the names of the
		// coded figures, the two questions the engine answers - a column holding a value, and a span of hours - each row a
		// table of its columns by name, and the pages' questions made of them: a unit's, a battle's, a leader's and so on.
		"local pt_on, pt_tables, pt_names, pt_find, pt_between = __ohoi_w_pt_on, __ohoi_w_pt_tables, __ohoi_w_pt_names, __ohoi_w_pt_find, __ohoi_w_pt_between " +
		"__ohoi_w_pt_on, __ohoi_w_pt_tables, __ohoi_w_pt_names, __ohoi_w_pt_find, __ohoi_w_pt_between = nil, nil, nil, nil, nil " +
		"local pt_war_name = __ohoi_w_pt_warname __ohoi_w_pt_warname = nil " +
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
		"P.Minister = function(id) return P.Find('minister', 'minister', tonumber(id)) end " +
		"function __ohoi_window_register(name, page) " +
		"if type(page) ~= 'table' then error('the page ' .. name .. ' does not return a table', 0) end " +
		// A page that names a window is a native one and fills it; any other draws itself.
		"local native = type(page.window) == 'string' and page.window ~= '' " +
		"if native and type(page.Fill) ~= 'function' then error('the page ' .. name .. ' names a window and has no Fill function', 0) end " +
		"if not native and type(page.Draw) ~= 'function' then error('the page ' .. name .. ' has no Draw function', 0) end " +
		"pages[name] = page return tostring(page.title or ''), tonumber(page.order) or 0, tostring(page.group or ''), tonumber(page.group_order) or 0, " +
		"native and page.window or '', tostring(page.host or ''), tostring(page.opener or '') end " +
		"function __ohoi_window_fill(name, player) pages[name].Fill(data[name], player) end " +
		"function __ohoi_window_collect(name, player) local page = pages[name] " +
		"if type(page.Collect) == 'function' then data[name] = page.Collect(player) end end " +
		"function __ohoi_window_draw(name, player) pages[name].Draw(data[name], player) end";

	private readonly CAiScripts _scripts;
	private readonly Func<string, string> _localise;
	private readonly Action<string> _report;

	/// <summary>The rules the folders give a new game, which a fix that acts as the files are read went by.</summary>
	private readonly Sim.Rules.CRules _foldersRules;
	private readonly CLuaImGui _widgets = new();
	private readonly CLuaGui _gui = new();
	private readonly List<CModPage> _pages = new();

	/// <summary>Why each page's drawing failed, shown in its window until the page is gathered again.</summary>
	private readonly Dictionary<string, string> _failed = new(StringComparer.Ordinal);

	/// <summary>The game being asked, while a page gathers.</summary>
	private CGameState? _state;

	/// <param name="scripts">The Lua state the screens have for themselves, the install's scripts loaded.</param>
	/// <param name="localise">The localisation, which a page asks through <c>OpenHOI3.Localise</c>.</param>
	public CLuaWindows(CAiScripts scripts, CDirectorySettings directories, Func<string, string> localise, Action<string>? report = null)
	{
		_scripts = scripts;
		_localise = localise;
		_report = report ?? CDiagnostics.Warn;
		_foldersRules = Content.Rules.CRulesReader.Read(directories, _ => { });
		CLuaState lua = scripts.Lua;
		lua.SetGlobal("__ohoi_w_localise", (CLuaFunction)(call => call.Return(_localise(call.String(1)))));
		lua.SetGlobal("__ohoi_w_countryflags", (CLuaFunction)CountryFlags);
		lua.SetGlobal("__ohoi_w_globalflags", (CLuaFunction)GlobalFlags);
		lua.SetGlobal("__ohoi_w_conversion", (CLuaFunction)Conversion);
		lua.SetGlobal("__ohoi_w_setconversion", (CLuaFunction)SetConversion);
		lua.SetGlobal("__ohoi_w_rules", (CLuaFunction)Rules);
		lua.SetGlobal("__ohoi_w_setfix", (CLuaFunction)SetFix);
		lua.SetGlobal("__ohoi_w_countryvariables", (CLuaFunction)CountryVariables);
		lua.SetGlobal("__ohoi_w_countrymodifiers", (CLuaFunction)CountryModifiers);
		lua.SetGlobal("__ohoi_w_refresh", (CLuaFunction)(call => { _refresh = true; return 0; }));
		lua.SetGlobal("__ohoi_w_wikiopen", (CLuaFunction)(call => { _wikiOpen = call.String(1); return 0; }));
		lua.SetGlobal("__ohoi_w_leader", (CLuaFunction)LeaderDetails);
		lua.SetGlobal("__ohoi_w_st_on", (CLuaFunction)(call => call.Return(_state is { } game && game.Statistics.IsCollecting(game))));
		lua.SetGlobal("__ohoi_w_st_names", (CLuaFunction)(call => call.Return(_state is { } game
			? string.Join("\n", game.Statistics.Series(game).Names) : "")));
		lua.SetGlobal("__ohoi_w_st_countries", (CLuaFunction)(call => call.Return(_state is { } game
			? string.Join("\n", game.Statistics.Countries.Keys.Select(tag => tag.Value).OrderBy(tag => tag, StringComparer.Ordinal)) : "")));
		lua.SetGlobal("__ohoi_w_st_series", (CLuaFunction)StatisticsSeries);
		lua.SetGlobal("__ohoi_w_st_export", (CLuaFunction)StatisticsExport);
		lua.SetGlobal("__ohoi_w_pt_on", (CLuaFunction)(call => call.Return(_state is { } game && Sim.Playthrough.CPlaythrough.IsRecording(game))));
		lua.SetGlobal("__ohoi_w_pt_tables", (CLuaFunction)PlaythroughTables);
		lua.SetGlobal("__ohoi_w_pt_names", (CLuaFunction)PlaythroughNames);
		lua.SetGlobal("__ohoi_w_pt_find", (CLuaFunction)PlaythroughFind);
		lua.SetGlobal("__ohoi_w_pt_between", (CLuaFunction)PlaythroughBetween);
		lua.SetGlobal("__ohoi_w_pt_warname", (CLuaFunction)WarName);
		_userFolder = directories.UserFolder;
		lua.SetGlobal("__ohoi_w_offmapic", (CLuaFunction)(call => Country(call) is { } country ? call.Return((double)country.OffmapIc) : 0));
		lua.SetGlobal("__ohoi_w_trickleback", (CLuaFunction)(call => Country(call) is { } country
			? call.Return(Number(Sim.Combat.CCombatDamage.TricklebackOf(country))) : 0));
		lua.SetGlobal("__ohoi_w_province", (CLuaFunction)ProvinceDetails);
		lua.SetGlobal("__ohoi_w_oob", (CLuaFunction)OrderOfBattle);
		lua.SetGlobal("__ohoi_w_today", (CLuaFunction)Today);
		lua.SetGlobal("__ohoi_w_daynumber", (CLuaFunction)DayNumber);
		lua.SetGlobal("__ohoi_w_dateof", (CLuaFunction)DateOf);
		lua.SetGlobal("__ohoi_w_combattally", (CLuaFunction)CombatTally);
		lua.SetGlobal("__ohoi_w_lastcombats", (CLuaFunction)LastCombats);
		lua.SetGlobal("__ohoi_w_logs", (CLuaFunction)Logs);
		lua.SetGlobal("__ohoi_w_ui_under", (CLuaFunction)InterfaceUnderMouse);
		lua.SetGlobal("__ohoi_w_ui_element", (CLuaFunction)InterfaceElement);
		lua.SetGlobal("__ohoi_w_ui_fonts", (CLuaFunction)InterfaceFonts);
		lua.SetGlobal("__ohoi_w_ui_setfont", (CLuaFunction)InterfaceSetFont);
		lua.SetGlobal("__ohoi_w_ui_do", (CLuaFunction)InterfaceDo);
		lua.SetGlobal("__ohoi_w_profile", (CLuaFunction)Profile);
		lua.SetGlobal("__ohoi_w_profile_reset", (CLuaFunction)(call => { _state?.Profile?.Clear(); return 0; }));
		lua.SetGlobal("__ohoi_w_profile_stop", (CLuaFunction)(call =>
		{
			if (_state is { } game)
			{
				game.Profile = null;
			}
			return 0;
		}));
		if (!scripts.RunChunk(Encoding.Latin1.GetBytes(Glue), "=OpenHOI3"))
		{
			return;
		}
		try
		{
			_widgets.Install(lua);
			_gui.Install(lua);
		}
		catch (CLuaException e)
		{
			_report("LUA Error: " + e.Message);
			return;
		}
		foreach (CDirectorySettings.LayeredFile file in directories.ListFilesRecursive(Folder, "*.lua"))
		{
			Register(file.RelativePath, file.AbsolutePath);
		}
		_pages.Sort((a, b) => a.Order != b.Order ? a.Order.CompareTo(b.Order) : string.CompareOrdinal(a.Name, b.Name));
	}

	public IReadOnlyList<CModPage> Pages => _pages;

	/// <summary>
	/// A page's file run and its table kept: the file is the body of a function whose answer is registered under the
	/// file's name, so that what it declares local stays its own. A file that fails is reported and is no page.
	/// </summary>
	/// <param name="relative">The file's path below the pages' folder, written with '/'.</param>
	private void Register(string relative, string file)
	{
		// A page's name is its path below the folder without the ending: "country/conversion".
		string name = relative[..^Path.GetExtension(relative).Length];
		// The name stands in the chunk as a Lua string: only what a string holds as it is.
		if (name.Any(c => !(char.IsLetterOrDigit(c) || c is '_' or '-' or '/') || c > 127))
		{
			_report($"{file}: a page's file and its folders may be named with letters, digits, - and _ only; it is not loaded");
			return;
		}
		byte[] body;
		try
		{
			body = File.ReadAllBytes(file);
		}
		catch (IOException e)
		{
			_report($"{file}: could not be read: {e.Message}");
			return;
		}
		// On the file's own first line, so that a Lua error names the file's line.
		byte[] head = Encoding.Latin1.GetBytes("__ohoi_w_page = (function() ");
		byte[] tail = Encoding.Latin1.GetBytes("\nend)()");
		if (!_scripts.RunChunk(head.Concat(body).Concat(tail).ToArray(), Folder + "/" + relative))
		{
			return;
		}
		if (!_scripts.RunChunk(Encoding.Latin1.GetBytes(
			$"function __ohoi_w_register() local page = __ohoi_w_page __ohoi_w_page = nil return __ohoi_window_register('{name}', page) end"), "=OpenHOI3"))
		{
			return;
		}
		try
		{
			// No game is asked while a page is registered: a page reads one in its Collect.
			if (_scripts.Lua.Call("__ohoi_w_register", 7) is [string title, double order, string group, double groupOrder,
				string window, string host, string opener])
			{
				_pages.Add(new CModPage(name, title, (int)order, group, (int)groupOrder, window, host, opener));
			}
		}
		catch (CLuaException e)
		{
			_report("LUA Error: " + e.Message);
		}
	}

	/// <summary>
	/// The game the engine's helpers read - <c>OpenHOI3.CountryFlags</c>, <c>OpenHOI3.Playthrough</c> - set while something
	/// else of the same Lua state reads it: the Wiki's articles as they are built (<see cref="CLuaWiki"/>); null after.
	/// </summary>
	public void Bind(CGameState? state) => _state = state;

	public void Collect(CGameState state, CModPage page, CCountryTag player)
	{
		_state = state;
		try
		{
			// What the mod's Lua posts as the page gathers - a data function of the mod's own setting a country's
			// variable with the original's CSetVariableCommand - joins the page's orders, and the screen posts it as
			// a player's order; it does not go into the game's outbox from here.
			if (_scripts.CallInGame(state, _posted, "__ohoi_window_collect", 0, page.Name, player.Value) is not null)
			{
				// Gathered afresh, a page whose drawing failed is tried again.
				_failed.Remove(page.Name);
			}
		}
		finally
		{
			_state = null;
		}
	}

	public void Draw(CModPage page, CCountryTag player, IModWindowCanvas canvas)
	{
		if (_failed.TryGetValue(page.Name, out string? why))
		{
			canvas.TextWrapped(why);
			return;
		}
		_widgets.Canvas = canvas;
		try
		{
			string? error = _scripts.CallOutsideGame("__ohoi_window_draw", page.Name, player.Value);
			// Whatever the page left open is ended for it, a failure half way among it; the library forgives neither.
			_widgets.CloseAll();
			if (error is not null)
			{
				_failed[page.Name] = error;
			}
			else if (_widgets.TakeUnmatched() > 0)
			{
				_failed[page.Name] = $"LUA Error: the page {page.Name} ends a table, a tab or a child it did not begin";
				_report(_failed[page.Name]);
			}
		}
		finally
		{
			_widgets.Canvas = null;
		}
	}

	public void Fill(CModPage page, CCountryTag player, INativeWindowCanvas canvas)
	{
		if (_failed.ContainsKey(page.Name))
		{
			return;
		}
		_gui.Canvas = canvas;
		try
		{
			if (_scripts.CallOutsideGame("__ohoi_window_fill", page.Name, player.Value) is { } error)
			{
				_failed[page.Name] = error;
			}
		}
		finally
		{
			_gui.Canvas = null;
		}
	}

	private string _userFolder = "";

	// ---- An enhanced game's playthrough record (playthrough.md, section 6) -------------------------------------------

	/// <summary>Each table: its name, then its columns apart by commas, a text column's after <c>$</c> - a line a table.</summary>
	private int PlaythroughTables(CLuaCall call)
	{
		if (_state is not { } state)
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
		if (_state is not { } state || call.TypeOf(1) != ELuaType.Number || call.Integer(1) is var n && (n < 1 || n > state.Wars.Count))
		{
			return call.Return(null);
		}
		Sim.Wars.CWar war = state.Wars[n - 1];
		return call.Return(war.MadeName?.Text(_localise) ?? war.Name);
	}

	/// <summary>The names the coded columns' numbers stand for: removal reasons, loss causes, battle kinds and settlements, a line each.</summary>
	private int PlaythroughNames(CLuaCall call)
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
	private int PlaythroughFind(CLuaCall call)
	{
		if (_state is not { } state || PlaythroughTable(state, call, 1) is not { } table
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
		(long from, long to, int most) = PlaythroughRange(call, 4);
		return call.Return(PlaythroughRows(state, table, table.Where(column, value, from, to), most));
	}

	/// <summary><c>Between(table, from, to, most)</c>: a table's rows recorded from one hour up to another, at most so many.</summary>
	private int PlaythroughBetween(CLuaCall call)
	{
		if (_state is not { } state || PlaythroughTable(state, call, 1) is not { } table)
		{
			return call.Return("");
		}
		(long from, long to, int most) = PlaythroughRange(call, 2);
		(int first, int end) = table.Between(from, to);
		return call.Return(PlaythroughRows(state, table, Enumerable.Range(first, end - first), most));
	}

	private static Sim.Playthrough.CPlaythroughTable? PlaythroughTable(CGameState state, CLuaCall call, int argument)
	{
		return call.TypeOf(argument) == ELuaType.String ? state.Playthrough.TableNamed(call.String(argument)) : null;
	}

	/// <summary>From, to and most from the arguments at <paramref name="first"/>: the whole game and every row where not given.</summary>
	private static (long From, long To, int Most) PlaythroughRange(CLuaCall call, int first)
	{
		long from = call.TypeOf(first) == ELuaType.Number ? (long)call.Number(first) : 0;
		long to = call.TypeOf(first + 1) == ELuaType.Number ? (long)call.Number(first + 1) : long.MaxValue;
		int most = call.TypeOf(first + 2) == ELuaType.Number ? Math.Max(0, call.Integer(first + 2)) : int.MaxValue;
		return (from, to, most);
	}

	private static string PlaythroughRows(CGameState state, Sim.Playthrough.CPlaythroughTable table, IEnumerable<int> rows, int most)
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

	/// <summary>
	/// One series of one country: the number of its first day and its values, a number a day in the series' own units,
	/// joined by spaces - a game's worth is more than a call hands back one by one. Nothing where it is not kept.
	/// </summary>
	private int StatisticsSeries(CLuaCall call)
	{
		if (_state is not { } state || state.Statistics.Read(state, new CCountryTag(call.String(1).ToUpperInvariant()), call.String(2)) is not { } kept)
		{
			return 0;
		}
		var text = new StringBuilder(kept.Values.Length * 6);
		foreach (long value in kept.Values)
		{
			text.Append(Content.Statistics.CStatisticsExport.Value(value)).Append(' ');
		}
		return call.ReturnMany((double)kept.FirstDayNumber, text.ToString());
	}

	/// <summary>
	/// The record written out as files under the player's folder, in the layout the mod's plotting tool reads: answers
	/// the folder and how many files, or nothing and why.
	/// </summary>
	private int StatisticsExport(CLuaCall call)
	{
		if (_state is not { } state || state.Statistics.Countries.Count == 0)
		{
			return call.ReturnMany(null, "nothing is kept");
		}
		string folder = Content.Statistics.CStatisticsExport.FolderFor(_userFolder, state);
		try
		{
			return call.ReturnMany(folder, (double)Content.Statistics.CStatisticsExport.Write(state, folder));
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException)
		{
			return call.ReturnMany(null, e.Message);
		}
	}

	/// <summary>The flags a country holds, sorted by name and joined by line breaks; empty for a tag that is no country's.</summary>
	private int CountryFlags(CLuaCall call)
	{
		string tag = call.String(1);
		CCountry? country = _state?.Countries.FirstOrDefault(c => string.Equals(c.Tag.Value, tag, StringComparison.OrdinalIgnoreCase));
		return call.Return(country is null ? "" : Joined(country.Flags.All.Where(flag => flag.Value).Select(flag => flag.Key)));
	}

	private int GlobalFlags(CLuaCall call)
	{
		return call.Return(_state is null ? "" : Joined(_state.Flags.All.Where(flag => flag.Value).Select(flag => flag.Key)));
	}

	/// <summary>
	/// A country's variables, a line each - the name, a tab, the value - sorted by name; empty for a tag that is no
	/// country's. A variable at nought is among them: what a page leaves out is the page's.
	/// </summary>
	private int CountryVariables(CLuaCall call)
	{
		string tag = call.String(1);
		CCountry? country = _state?.Countries.FirstOrDefault(c => string.Equals(c.Tag.Value, tag, StringComparison.OrdinalIgnoreCase));
		return call.Return(country is null ? "" : Joined(country.Variables.Select(variable =>
			variable.Key + "\t" + Number(variable.Value).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture))));
	}

	/// <summary>
	/// The modifiers a country was given for a time, a line each in the order they were given - the name, a tab, the
	/// hour it ends at as <c>year.month.day hour:00</c>, a tab, and 1 where it never ends, which the original keeps as
	/// a date in year one.
	/// </summary>
	private int CountryModifiers(CLuaCall call)
	{
		string tag = call.String(1);
		CCountry? country = _state?.Countries.FirstOrDefault(c => string.Equals(c.Tag.Value, tag, StringComparison.OrdinalIgnoreCase));
		if (country is null)
		{
			return call.Return("");
		}
		return call.Return(string.Join("\n", country.EventModifiers.Select(given =>
		{
			CDate date = CDate.FromDayNumber((int)(given.UntilHour / CGameState.HoursPerDay));
			long hour = given.UntilHour % CGameState.HoursPerDay;
			return $"{given.Modifier.Name}\t{date.Year}.{date.Month}.{date.Day} {hour}:00\t{(date.Year <= 1 ? 1 : 0)}";
		})));
	}

	/// <summary>The country of the tag a call's first argument gives, whatever its case, or none.</summary>
	private CCountry? Country(CLuaCall call)
	{
		string tag = call.String(1);
		return _state?.Countries.FirstOrDefault(c => string.Equals(c.Tag.Value, tag, StringComparison.OrdinalIgnoreCase));
	}

	/// <summary>
	/// A leader by his number: whether there is one, whether he is in service, and where he commands a unit its name
	/// and the province it stands in - neither where he commands none.
	/// </summary>
	private int LeaderDetails(CLuaCall call)
	{
		if (_state is not { } state || !state.Leaders.TryGetValue(call.Integer(1), out Sim.Leaders.CLeader? leader))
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
		if (_state is not { } state || id < 1 || id >= state.Provinces.Count)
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
		string tag = call.String(1);
		if (_state is not { } state
			|| state.Countries.FirstOrDefault(c => string.Equals(c.Tag.Value, tag, StringComparison.OrdinalIgnoreCase)) is not { } country)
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

	/// <summary>The game's date: year, month, day, hour and the number of its day; nothing where no game is asked.</summary>
	private int Today(CLuaCall call)
	{
		if (_state is not { } state)
		{
			return 0;
		}
		CDate date = state.Date;
		return call.ReturnMany((double)date.Year, (double)date.Month, (double)date.Day, (double)state.Hour, (double)date.DayNumber);
	}

	/// <summary>The number of a date's day, or nothing for what is no date. It asks no game.</summary>
	private static int DayNumber(CLuaCall call)
	{
		var date = new CDate(call.Integer(1), call.Integer(2), call.Integer(3));
		// A month's own length: the thirty-first of a month of thirty is no date.
		return date.IsValid && date.Year > 0 && CDate.FromDayNumber(date.DayNumber) == date ? call.Return((double)date.DayNumber) : 0;
	}

	/// <summary>A day's date by its number: year, month, day. It asks no game.</summary>
	private static int DateOf(CLuaCall call)
	{
		CDate date = CDate.FromDayNumber(Math.Max(0, call.Integer(1)));
		return call.ReturnMany((double)date.Year, (double)date.Month, (double)date.Day);
	}

	/// <summary>The kinds of battle as a page names them, in the order of <see cref="Sim.Combat.ECombatKind"/>.</summary>
	private static readonly string[] CombatKinds = { "land", "naval", "air", "ground_bombing", "land_bombing", "naval_bombing" };

	/// <summary>
	/// A country's finished battles from one day to another, both whole, counted for each kind - a line a kind: its
	/// name, how many, won, lost, as attacker, as defender, what the others lost and what it lost, in thousandths - and
	/// beside them how many battles the record holds in all.
	/// </summary>
	private int CombatTally(CLuaCall call)
	{
		string tag = call.String(1);
		if (_state is not { } state
			|| state.Countries.FirstOrDefault(c => string.Equals(c.Tag.Value, tag, StringComparison.OrdinalIgnoreCase)) is not { } country)
		{
			return call.ReturnMany("", 0.0);
		}
		long from = (long)call.Integer(2) * CGameState.HoursPerDay;
		long to = (long)call.Integer(3) * CGameState.HoursPerDay + CGameState.HoursPerDay - 1;
		var text = new StringBuilder();
		for (int kind = 0; kind < CombatKinds.Length; kind++)
		{
			Sim.Combat.CCombatTally tally = state.CombatReports.Tally(country.Tag, from, to, (Sim.Combat.ECombatKind)kind);
			text.Append(CombatKinds[kind]).Append('\t').Append(tally.Combats).Append('\t').Append(tally.Won).Append('\t').Append(tally.Lost)
				.Append('\t').Append(tally.AsAttacker).Append('\t').Append(tally.AsDefender).Append('\t').Append(tally.Kills)
				.Append('\t').Append(tally.Losses).Append('\n');
		}
		return call.ReturnMany(text.ToString(), (double)state.CombatReports.Entries.Count);
	}

	/// <summary>
	/// A country's last battles, the newest first, a line each: when it ended as <c>year.month.day hour:00</c>, its
	/// kind, <c>won</c>, <c>lost</c> or nothing, <c>attacker</c> or <c>defender</c>, the other side's tag, the other
	/// side's losses and men, its own losses and men, and the province.
	/// </summary>
	private int LastCombats(CLuaCall call)
	{
		string tag = call.String(1);
		if (_state is not { } state
			|| state.Countries.FirstOrDefault(c => string.Equals(c.Tag.Value, tag, StringComparison.OrdinalIgnoreCase)) is not { } country)
		{
			return call.Return("");
		}
		var text = new StringBuilder();
		foreach (Sim.Combat.CCombatReport report in state.CombatReports.Last(country.Tag, Math.Clamp(call.Integer(2), 1, 1000)))
		{
			bool attacked = report.Attacker == country.Tag;
			CDate date = CDate.FromDayNumber((int)(report.Hour / CGameState.HoursPerDay));
			text.Append(date.Year).Append('.').Append(date.Month).Append('.').Append(date.Day).Append(' ')
				.Append(report.Hour % CGameState.HoursPerDay).Append(":00").Append('\t')
				.Append(CombatKinds[(int)report.Kind]).Append('\t')
				.Append(report.Winner == Sim.Combat.ECombatWinner.Nobody ? "" : report.WonBy(country.Tag) ? "won" : "lost").Append('\t')
				.Append(attacked ? "attacker" : "defender").Append('\t')
				.Append((attacked ? report.Defender : report.Attacker)?.Value ?? "---").Append('\t')
				.Append(attacked ? report.DefenderLosses : report.AttackerLosses).Append('\t')
				.Append(attacked ? report.DefenderMen : report.AttackerMen).Append('\t')
				.Append(attacked ? report.AttackerLosses : report.DefenderLosses).Append('\t')
				.Append(attacked ? report.AttackerMen : report.DefenderMen).Append('\t')
				.Append(report.Province).Append('\n');
		}
		return call.Return(text.ToString());
	}

	/// <summary>The lines a page reads through <c>OpenHOI3.Logs</c>: the program's own unless a test gives others.</summary>
	public Content.Logs.CLogLines LogLines { get; set; } = Content.Logs.CLogLines.Instance;

	/// <summary>
	/// The program's log as a page reads it (<c>docs/mechanics/modwindows.md</c>, section 6.7): the oldest line still kept,
	/// the last logged, and the lines after the number given - at most as many as asked for, all where nought is - each a
	/// record of number, time, kind and text between separators no text holds. Asks no game, so it may be called as a page
	/// draws.
	/// </summary>
	private int Logs(CLuaCall call)
	{
		long after = (long)call.Number(1);
		int most = call.ArgumentCount >= 2 && call.Integer(2) > 0 ? call.Integer(2) : int.MaxValue;
		List<Content.Logs.CLogLine> lines = LogLines.After(after, most, out long first, out long last);
		var joined = new StringBuilder();
		foreach (Content.Logs.CLogLine line in lines)
		{
			joined.Append(line.Number).Append(FieldMark)
				.Append(line.Time.ToString("HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture)).Append(FieldMark)
				.Append((int)line.Kind).Append(FieldMark)
				.Append(line.Text.Replace(FieldMark, ' ').Replace(RecordMark, ' ')).Append(RecordMark);
		}
		return call.ReturnMany((double)first, (double)last, joined.ToString());
	}

	/// <summary>The marks between a log record's fields and between two records, as the glue splits them.</summary>
	private const char FieldMark = '\x1f';

	private const char RecordMark = '\x1e';

	/// <summary>
	/// The interface on screen, for a page that inspects it through <c>OpenHOI3.Interface</c>
	/// (<c>docs/mechanics/modwindows.md</c>, section 6.9): given by the screen, which holds the elements; none in a tool,
	/// where every read answers nothing.
	/// </summary>
	public IInterfaceInspector? Inspector { get; set; }

	/// <summary>An element as one record, its fields between marks no text holds, for the glue to split.</summary>
	private static void AppendElement(StringBuilder text, CInterfaceElement element)
	{
		static string Clean(string value) => value.Replace(FieldMark, ' ').Replace(RecordMark, ' ').Replace('\n', ' ');
		text.Append(element.Id).Append(FieldMark)
			.Append(Clean(element.Name)).Append(FieldMark)
			.Append(Clean(element.Kind)).Append(FieldMark)
			.Append(Clean(element.File)).Append(FieldMark)
			.Append(element.Line).Append(FieldMark)
			.Append(element.TakesMouse ? '1' : '0').Append(FieldMark)
			.Append(element.Shown ? '1' : '0').Append(FieldMark)
			.Append(element.HasFont ? '1' : '0').Append(FieldMark)
			.Append(Clean(element.Font)).Append(FieldMark)
			.Append(Clean(element.DeclaredFont)).Append(FieldMark)
			.Append(Clean(element.Text)).Append(RecordMark);
	}

	/// <summary>
	/// What is under the mouse, as a page reads it: whether it is held, and every element there from the furthest back,
	/// a record each. Nothing where no screen inspects. Asks no game.
	/// </summary>
	private int InterfaceUnderMouse(CLuaCall call)
	{
		if (Inspector is not { } inspector)
		{
			return 0;
		}
		CInterfaceUnderMouse under = inspector.UnderMouse();
		var text = new StringBuilder();
		foreach (CInterfaceElement element in under.Elements)
		{
			AppendElement(text, element);
		}
		return call.ReturnMany(under.Held, text.ToString());
	}

	/// <summary>One element by its number, as a record; nothing where it is gone or no screen inspects.</summary>
	private int InterfaceElement(CLuaCall call)
	{
		if (Inspector?.Element(call.Integer(1)) is not { } element)
		{
			return 0;
		}
		var text = new StringBuilder();
		AppendElement(text, element);
		return call.Return(text.ToString());
	}

	/// <summary>The fonts the interface files declare, a line each of name, whether it is a typeface's, and its file.</summary>
	private int InterfaceFonts(CLuaCall call)
	{
		var text = new StringBuilder();
		foreach (CInterfaceFont font in Inspector?.Fonts() ?? Array.Empty<CInterfaceFont>())
		{
			text.Append(font.Name).Append('\t').Append(font.TrueType ? '1' : '0').Append('\t').Append(font.File).Append('\n');
		}
		return call.Return(text.ToString());
	}

	/// <summary>An element's font changed - and every element of its name, where asked: how many, nil for no such font.</summary>
	private int InterfaceSetFont(CLuaCall call)
	{
		if (Inspector is not { } inspector)
		{
			return call.Return(0.0);
		}
		int changed = inspector.SetFont(call.Integer(1), call.String(2), call.Boolean(3));
		return changed < 0 ? 0 : call.Return((double)changed);
	}

	/// <summary>The four smaller calls of <c>OpenHOI3.Interface</c>, by a word: none of them asks the game.</summary>
	private int InterfaceDo(CLuaCall call)
	{
		if (Inspector is not { } inspector)
		{
			return 0;
		}
		switch (call.String(1))
		{
			case "restore":
				return call.Return((double)inspector.Restore());
			case "changed":
				return call.Return((double)inspector.Changed);
			case "pick":
				inspector.StartPick();
				return 0;
			case "cancel":
				inspector.CancelPick();
				return 0;
			case "picking":
				return call.Return(inspector.Picking);
			case "picked":
				return inspector.TakePicked() is { } picked ? call.Return((double)picked) : 0;
			default:
				return 0;
		}
	}

	/// <summary>
	/// What the program that shows the pages says of itself - frames a second, a frame's time, memory, what is drawn -
	/// each by a key a page words; given by the screen, which knows the engine this library does not.
	/// </summary>
	public Func<IReadOnlyList<(string Key, double Value)>>? EngineFigures { get; set; }

	/// <summary>
	/// The engine's own timing as a page reads it (<c>docs/mechanics/modwindows.md</c>, section 6.5): **asking starts
	/// it** - the game keeps a profile from the first asking on, which costs two readings of a clock a step - and
	/// answers the seconds since it began; the hours that turned no day, their milliseconds together and the longest;
	/// the same of the hours that turned a day; the last hours' milliseconds, the oldest first; every step, the longest
	/// first, a line each of name, milliseconds, runs, whether it is a part of another and of which; the program's own
	/// figures, a line each of key and value; and the decisions whose orders were drained, the longest in all first, a
	/// line each of name, orders, how many of them were taken, milliseconds, the milliseconds of asking whether it may
	/// be taken, and the longest order's. Nothing for no game. A profile is no part of a game: it is not saved, not in
	/// the hash, and a game plays the same with one.
	/// </summary>
	private int Profile(CLuaCall call)
	{
		if (_state is not { } state)
		{
			return 0;
		}
		CTickProfile profile = state.Profile ??= new CTickProfile();
		double perMs = System.Diagnostics.Stopwatch.Frequency / 1000.0;
		string Ms(long ticks) => (ticks / perMs).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
		CTickProfileHours hours = profile.Hours();
		var steps = new StringBuilder();
		foreach ((string name, long ticks, int calls, string parent) in profile.Snapshot())
		{
			steps.Append(CTickProfile.PartName(name)).Append('\t').Append(Ms(ticks)).Append('\t').Append(calls).Append('\t')
				.Append(CTickProfile.IsPart(name) ? '1' : '0').Append('\t').Append(parent).Append('\n');
		}
		var figures = new StringBuilder();
		void Figure(string key, double value) => figures.Append(key).Append('\t')
			.Append(value.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)).Append('\n');
		foreach ((string key, double value) in EngineFigures?.Invoke() ?? Array.Empty<(string, double)>())
		{
			Figure(key, value);
		}
		// The program's own heap, which this library can read for itself.
		Figure("managed_mb", GC.GetTotalMemory(false) / 1048576.0);
		Figure("collections", GC.CollectionCount(0));
		Figure("collections_full", GC.CollectionCount(2));
		Figure("threads", Environment.ProcessorCount);
		var decisions = new StringBuilder();
		foreach (CDecisionTiming decision in profile.Decisions())
		{
			decisions.Append(decision.Name).Append('\t').Append(decision.Orders).Append('\t').Append(decision.Taken).Append('\t')
				.Append(Ms(decision.Ticks)).Append('\t').Append(Ms(decision.AskTicks)).Append('\t').Append(Ms(decision.Most)).Append('\n');
		}
		return call.ReturnMany(
			(System.Diagnostics.Stopwatch.GetTimestamp() - profile.Started) / (double)System.Diagnostics.Stopwatch.Frequency,
			(double)hours.Plain, hours.PlainTicks / perMs, hours.PlainMost / perMs,
			(double)hours.Turning, hours.TurningTicks / perMs, hours.TurningMost / perMs,
			string.Join(" ", hours.Last.Select(Ms)), steps.ToString(), figures.ToString(), decisions.ToString());
	}

	/// <summary>Whether a page asked, as it drew, to gather again at once.</summary>
	private bool _refresh;

	private string? _wikiOpen;

	public string? TakeWikiOpen()
	{
		string? address = _wikiOpen;
		_wikiOpen = null;
		return address;
	}

	public bool TakeRefresh()
	{
		bool asked = _refresh;
		_refresh = false;
		return asked;
	}

	/// <summary>The orders the pages have given since they were last taken: the screen posts them to the game.</summary>
	private readonly List<Sim.Commands.CCommand> _posted = new();

	public IReadOnlyList<Sim.Commands.CCommand> TakePosted()
	{
		if (_posted.Count == 0)
		{
			return Array.Empty<Sim.Commands.CCommand>();
		}
		Sim.Commands.CCommand[] taken = _posted.ToArray();
		_posted.Clear();
		return taken;
	}

	/// <summary>
	/// A country's two conversions as sixteen figures, which the Lua's side makes a table of: whether a person plays it,
	/// the crude oil one energy makes, the most energy a day, the energy kept for industry, the most crude oil a day,
	/// the energy, crude oil and fuel it holds, and each setting's four. Nothing where no game is asked or the tag is
	/// no country's.
	/// </summary>
	private int Conversion(CLuaCall call)
	{
		string tag = call.String(1);
		if (_state is not { } state
			|| state.Countries.FirstOrDefault(c => string.Equals(c.Tag.Value, tag, StringComparison.OrdinalIgnoreCase)) is not { } country)
		{
			return 0;
		}
		Sim.Economy.CGoodsPool? pool = state.Stockpile(country);
		double Held(Sim.Economy.EGoods goods) => pool is null ? 0.0 : Number(pool[goods]);
		Sim.Economy.CConversionSetting energy = country.EnergyConversion;
		Sim.Economy.CConversionSetting crude = country.CrudeOilConversion;
		return call.ReturnMany(
			state.Played.Contains(country.Tag),
			Number(Sim.Economy.CConversions.OilRate(country)),
			Number(Sim.Economy.CConversions.EnergyCapacity(country)),
			Number(Sim.Economy.CConversions.EnergyFloor(country)),
			Number(Sim.Economy.CConversions.CrudeOilCapacity(country)),
			Held(Sim.Economy.EGoods.Energy), Held(Sim.Economy.EGoods.CrudeOil), Held(Sim.Economy.EGoods.Fuel),
			energy.Own, Number(energy.PerDay), Number(energy.Keep), Number(energy.Target),
			crude.Own, Number(crude.PerDay), Number(crude.Keep), Number(crude.Target));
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
		_posted.Add(new Sim.Commands.CSetConversionCommand(new CCountryTag(tag.ToUpperInvariant()), conversion, call.Boolean(3),
			Fixed(call.Number(4)), Fixed(call.Number(5)), Fixed(call.Number(6))));
		return call.Return(true);
	}

	/// <summary>
	/// Whether this machine may give an order that is the host's alone (<see cref="Sim.Commands.IHostOrder"/>): the
	/// host of a game between machines, and anybody in a game on one. The screen says which; a tool's game is its own.
	/// </summary>
	public Func<bool> MayGiveHostOrders { get; set; } = () => true;

	/// <summary>
	/// The game's rules, for a page: whether it is an enhanced game, whether this machine may switch a fix, and every
	/// fix by its name, a line each - the name, whether it is on, and whether it acts only as the files are read and so
	/// cannot be switched in a running game - in the names' order. Nothing with no game to ask.
	///
	/// A fix that acts as the files are read is on by the folders' rules, which decided it, whatever the game's own
	/// line says: a save made without it still plays with it where the folders have it.
	/// </summary>
	private int Rules(CLuaCall call)
	{
		if (_state is not { } state)
		{
			return 0;
		}
		var lines = new List<string>();
		foreach (Sim.Rules.EFix fix in Sim.Rules.CFixes.All)
		{
			bool atLoad = Sim.Rules.CFixes.IsReadWithTheFiles(fix);
			bool on = state.Rules.Enhanced && (atLoad ? _foldersRules.Has(fix) : state.Rules.Has(fix));
			lines.Add(Sim.Rules.CFixes.Name(fix) + "\t" + (on ? "1" : "0") + "\t" + (atLoad ? "1" : "0"));
		}
		return call.ReturnMany(state.Rules.Enhanced, state.Rules.Enhanced && MayGiveHostOrders(), string.Join("\n", lines));
	}

	/// <summary>
	/// An order to switch one fix on or off, kept for the screen to post. It asks no game, so a page may give it as it
	/// draws; the command itself refuses what may not be switched. Answers whether the order was taken: not for a name
	/// that is no fix, and not on a machine that is not the host's.
	/// </summary>
	private int SetFix(CLuaCall call)
	{
		string name = call.String(1);
		if (Sim.Rules.CFixes.Named(name) is null || !MayGiveHostOrders())
		{
			return call.Return(false);
		}
		_posted.Add(new Sim.Commands.CSetFixCommand(name, call.Boolean(2)));
		return call.Return(true);
	}

	private static double Number(CFixedPoint value) => value.Raw / (double)CFixedPoint.Scale;

	/// <summary>A figure of the Lua's as thousandths, to the nearest; one below nought is nought.</summary>
	private static CFixedPoint Fixed(double value)
	{
		return double.IsFinite(value) && value > 0 ? new CFixedPoint((long)Math.Round(Math.Min(value, 1e12) * CFixedPoint.Scale)) : CFixedPoint.Zero;
	}

	private static string Joined(IEnumerable<string> names)
	{
		return string.Join("\n", names.OrderBy(name => name, StringComparer.OrdinalIgnoreCase));
	}
}
