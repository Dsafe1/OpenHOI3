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
/// The articles a mod writes for the Wiki (<c>docs/mechanics/wiki.md</c>, section 6): each a file of
/// <c>script/openhoi/wiki/</c> or a folder below it, over every layer, run once in the screens' Lua state as a mod
/// window's page is, its answer kept. An article's <c>Build(player, id)</c> answers its content as a Lua table, read here
/// as lines - so no Lua value crosses into the engine - and asked only while the game runs no hours.
/// </summary>
public sealed class CLuaWiki : IModWiki
{
	public const string Folder = "script/openhoi/wiki";

	// The articles kept by name; an answer flattened to lines, a part a line, its fields by tabs, tabs, line breaks and
	// backslashes within a text escaped.
	private const string Glue = @"
local articles = {}
function __ohoi_wiki_register(name, a)
	if type(a) ~= 'table' then error('the article ' .. name .. ' does not return a table', 0) end
	if type(a.Build) ~= 'function' then error('the article ' .. name .. ' has no Build function', 0) end
	articles[name] = a
	return tostring(a.title or ''), tostring(a.category or ''), tonumber(a.order) or 0, tostring(a.extends or '')
end
local function esc(s)
	s = tostring(s or '')
	s = s:gsub('\\', '\\\\'):gsub('\t', '\\t'):gsub('\n', '\\n')
	return s
end
function __ohoi_wiki_build(name, player, id)
	local c = articles[name].Build(player, id)
	if type(c) ~= 'table' then return '' end
	local out = {}
	if c.lead then out[#out + 1] = 'L\t' .. esc(c.lead) end
	for _, row in ipairs(c.infobox or {}) do
		if type(row) == 'table' then out[#out + 1] = 'I\t' .. esc(row[1] or row.label) .. '\t' .. esc(row[2] or row.value or '')
		else out[#out + 1] = 'I\t' .. esc(row) .. '\t' end
	end
	if c.definition then out[#out + 1] = 'D\t' .. esc(c.definition) end
	for _, s in ipairs(c.stories or {}) do
		local text = type(s.text) == 'table' and table.concat(s.text, ' ') or s.text
		out[#out + 1] = 'S\t' .. esc(s.key) .. '\t' .. esc(s.title) .. '\t' .. esc(s.hook) .. '\t' .. esc(text) .. '\t' .. (s.open and '1' or '0')
			.. '\t' .. esc(s.subject) .. '\t' .. esc(s.developing)
	end
	for _, s in ipairs(c.sections or {}) do
		out[#out + 1] = 'H\t' .. esc(s.heading) .. '\t' .. (s.statistics and '1' or '0')
		if type(s.text) == 'table' then for _, p in ipairs(s.text) do out[#out + 1] = 'P\t' .. esc(p) end
		elseif s.text then out[#out + 1] = 'P\t' .. esc(s.text) end
		if type(s.table) == 'table' then
			local columns = {}
			for i, h in ipairs(s.table.columns or {}) do columns[i] = esc(h) end
			out[#out + 1] = 'C\t' .. table.concat(columns, '\t')
			for _, r in ipairs(s.table.rows or {}) do
				local cells = {}
				for i, v in ipairs(r) do cells[i] = esc(v) end
				out[#out + 1] = 'R\t' .. table.concat(cells, '\t')
			end
		end
	end
	return table.concat(out, '\n')
end";

	private readonly CAiScripts _scripts;
	private readonly Action<string> _report;

	/// <summary>Binds the game the engine's helpers read while an article is built, and unbinds it: the mod window's.</summary>
	private readonly Action<CGameState?>? _bind;
	private readonly List<CModWikiEntry> _entries = new();

	/// <summary>An article's file as Lua runs it: made the game's character set where its mod writes UTF-8 (<c>CModLuaSource</c>).</summary>
	private readonly Content.Charsets.CModLuaSource _source;

	/// <param name="bind">
	/// What binds the game for the engine's helpers - <c>OpenHOI3.CountryFlags</c>, <c>OpenHOI3.Playthrough</c> - while an
	/// article is built: the mod window's (<see cref="CLuaWindows.Bind"/>), whose helpers share this Lua state.
	/// </param>
	public CLuaWiki(CAiScripts scripts, CDirectorySettings directories, Action<string>? report = null, Action<CGameState?>? bind = null)
	{
		_scripts = scripts;
		_bind = bind;
		_report = report ?? CDiagnostics.Warn;
		_source = new Content.Charsets.CModLuaSource(directories, _report);
		if (!scripts.RunChunk(Encoding.Latin1.GetBytes(Glue), "=OpenHOI3.Wiki"))
		{
			return;
		}
		foreach (CDirectorySettings.LayeredFile file in directories.ListFilesRecursive(Folder, "*.lua"))
		{
			Register(file.RelativePath, file.AbsolutePath);
		}
		_entries.Sort((a, b) => string.CompareOrdinal(a.Category, b.Category) is var c && c != 0 ? c
			: a.Order != b.Order ? a.Order.CompareTo(b.Order) : string.CompareOrdinal(a.Name, b.Name));
	}

	public IReadOnlyList<CModWikiEntry> Entries => _entries;

	/// <summary>An article's file run and its table kept, as a mod window's page is; a file that fails is reported and is none.</summary>
	private void Register(string relative, string file)
	{
		string name = relative[..^Path.GetExtension(relative).Length];
		if (name.Any(c => !(char.IsLetterOrDigit(c) || c is '_' or '-' or '/') || c > 127))
		{
			_report($"{file}: an article's file and its folders may be named with letters, digits, - and _ only; it is not loaded");
			return;
		}
		byte[] body;
		try
		{
			body = _source.Read(file);
		}
		catch (IOException e)
		{
			_report($"{file}: could not be read: {e.Message}");
			return;
		}
		byte[] head = Encoding.Latin1.GetBytes("__ohoi_wiki_article = (function() ");
		byte[] tail = Encoding.Latin1.GetBytes("\nend)()");
		if (!_scripts.RunChunk(head.Concat(body).Concat(tail).ToArray(), Folder + "/" + relative)
			|| !_scripts.RunChunk(Encoding.Latin1.GetBytes($@"
function __ohoi_wiki_reg()
	local a = __ohoi_wiki_article
	__ohoi_wiki_article = nil
	return __ohoi_wiki_register('{name}', a)
end"), "=OpenHOI3.Wiki"))
		{
			return;
		}
		try
		{
			if (_scripts.Lua.Call("__ohoi_wiki_reg", 4) is [string title, string category, double order, string extends])
			{
				_entries.Add(new CModWikiEntry(name, title, category, (int)order, extends.ToLowerInvariant()));
			}
		}
		catch (CLuaException e)
		{
			_report("LUA Error: " + e.Message);
		}
	}

	public CModWikiContent? Build(CGameState state, CModWikiEntry entry, string player, string id)
	{
		// What an article's Lua posts is let fall: an article reads the game and changes nothing.
		var posted = new List<Sim.Commands.CCommand>();
		object?[]? answer;
		_bind?.Invoke(state);
		try
		{
			answer = _scripts.CallInGame(state, posted, new CCountryTag(player), "__ohoi_wiki_build", 1, entry.Name, player, id);
		}
		finally
		{
			_bind?.Invoke(null);
		}
		if (answer is not [string text])
		{
			return null;
		}
		var content = new CModWikiContent();
		CModWikiSection? section = null;
		foreach (string line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries))
		{
			string[] parts = line.Split('\t').Select(Unescape).ToArray();
			switch (parts[0])
			{
				case "L":
					content.Lead = parts.ElementAtOrDefault(1) ?? "";
					break;
				case "I":
					content.Infobox.Add((parts.ElementAtOrDefault(1) ?? "", parts.ElementAtOrDefault(2) ?? ""));
					break;
				case "H":
					section = new CModWikiSection { Heading = parts.ElementAtOrDefault(1) ?? "", Statistics = parts.ElementAtOrDefault(2) == "1" };
					content.Sections.Add(section);
					break;
				case "P" when section is not null:
					section.Paragraphs.Add(parts.ElementAtOrDefault(1) ?? "");
					break;
				case "C" when section is not null:
					section.Columns.AddRange(parts.Skip(1));
					break;
				case "R" when section is not null:
					section.Rows.Add(parts.Skip(1).ToList());
					break;
				case "D":
					content.Definition = parts.ElementAtOrDefault(1) ?? "";
					break;
				case "S":
					content.Stories.Add(new CModWikiStory
					{
						Key = parts.ElementAtOrDefault(1) ?? "", Title = parts.ElementAtOrDefault(2) ?? "", Hook = parts.ElementAtOrDefault(3) ?? "",
						Text = parts.ElementAtOrDefault(4) ?? "", Open = parts.ElementAtOrDefault(5) == "1", Subject = parts.ElementAtOrDefault(6) ?? "",
						Developing = parts.ElementAtOrDefault(7) ?? "",
					});
					break;
			}
		}
		return content;
	}

	/// <summary>A text as the Lua wrote it, its escapes undone: \t a tab, \n a line break, \\ a backslash.</summary>
	private static string Unescape(string text)
	{
		if (!text.Contains('\\'))
		{
			return text;
		}
		var plain = new StringBuilder(text.Length);
		for (int i = 0; i < text.Length; i++)
		{
			if (text[i] == '\\' && i + 1 < text.Length)
			{
				char next = text[++i];
				plain.Append(next switch { 't' => '\t', 'n' => '\n', _ => next });
			}
			else
			{
				plain.Append(text[i]);
			}
		}
		return plain.ToString();
	}
}
