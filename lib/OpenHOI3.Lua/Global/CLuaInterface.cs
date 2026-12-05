using System;
using System.Collections.Generic;
using System.Text;
using OpenHOI3.Content.Windows;
using OpenHOI3.Lua.Native;

namespace OpenHOI3.Lua.Global;

/// <summary>
/// <c>OpenHOI3.Interface</c>: the interface on screen, for a page that inspects it - what is under the mouse, an
/// element by its number, the fonts, and an element's font changed (<c>docs/mechanics/modwindows.md</c>, section 6.9).
/// The screen's own and not the game's, so a page asks as it draws.
/// </summary>
public sealed class CLuaInterface : ILuaGlobalPart
{
	/// <summary>
	/// What answers: given by the screen, which holds the elements; none in a tool, where every read answers nothing.
	/// </summary>
	public IInterfaceInspector? Inspector { get; set; }

	public IReadOnlyList<string> Members { get; } = new[] { "Interface" };

	public IReadOnlyDictionary<string, CLuaFunction> Natives => new Dictionary<string, CLuaFunction>
	{
		["ui_under"] = UnderMouse,
		["ui_element"] = Element,
		["ui_fonts"] = Fonts,
		["ui_setfont"] = SetFont,
		["ui_do"] = Do,
	};

	public string Glue =>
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
		"TakePicked = function() local picked = ui_do('picked') return picked end }";

	/// <summary>An element as one record, its fields between marks no text holds, for the glue to split.</summary>
	private static void AppendElement(StringBuilder text, CInterfaceElement element)
	{
		static string Clean(string value) => value.Replace(CLuaGlobal.FieldMark, ' ').Replace(CLuaGlobal.RecordMark, ' ').Replace('\n', ' ');
		text.Append(element.Id).Append(CLuaGlobal.FieldMark)
			.Append(Clean(element.Name)).Append(CLuaGlobal.FieldMark)
			.Append(Clean(element.Kind)).Append(CLuaGlobal.FieldMark)
			.Append(Clean(element.File)).Append(CLuaGlobal.FieldMark)
			.Append(element.Line).Append(CLuaGlobal.FieldMark)
			.Append(element.TakesMouse ? '1' : '0').Append(CLuaGlobal.FieldMark)
			.Append(element.Shown ? '1' : '0').Append(CLuaGlobal.FieldMark)
			.Append(element.HasFont ? '1' : '0').Append(CLuaGlobal.FieldMark)
			.Append(Clean(element.Font)).Append(CLuaGlobal.FieldMark)
			.Append(Clean(element.DeclaredFont)).Append(CLuaGlobal.FieldMark)
			.Append(Clean(element.Text)).Append(CLuaGlobal.RecordMark);
	}

	/// <summary>
	/// What is under the mouse, as a page reads it: whether it is held, and every element there from the furthest back,
	/// a record each. Nothing where no screen inspects.
	/// </summary>
	private int UnderMouse(CLuaCall call)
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
	private int Element(CLuaCall call)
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
	private int Fonts(CLuaCall call)
	{
		var text = new StringBuilder();
		foreach (CInterfaceFont font in Inspector?.Fonts() ?? Array.Empty<CInterfaceFont>())
		{
			text.Append(font.Name).Append('\t').Append(font.TrueType ? '1' : '0').Append('\t').Append(font.File).Append('\n');
		}
		return call.Return(text.ToString());
	}

	/// <summary>An element's font changed - and every element of its name, where asked: how many, nil for no such font.</summary>
	private int SetFont(CLuaCall call)
	{
		if (Inspector is not { } inspector)
		{
			return call.Return(0.0);
		}
		int changed = inspector.SetFont(call.Integer(1), call.String(2), call.Boolean(3));
		return changed < 0 ? 0 : call.Return((double)changed);
	}

	/// <summary>The smaller calls, by a word: none of them asks the game.</summary>
	private int Do(CLuaCall call)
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
}
