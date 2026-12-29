using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace OpenHOI3.Content;

/// <summary>
/// The game's string table. Every file in <c>localisation/</c> is a semicolon separated table whose first field is the
/// key and whose later fields are one language each, read as the original reads them
/// (<c>reversing/findings/FINDINGS-localisation.md</c>; <c>docs/mechanics/localisation.md</c>).
/// </summary>
public sealed class CLocalisation
{
	/// <summary>
	/// The languages, each its field's number on a line - the key's is nought - and the number of the settings'
	/// <c>gui</c> <c>language</c>, <c>l_english</c> to <c>l_finnish</c>.
	/// </summary>
	public enum Language
	{
		English = 1,
		French = 2,
		German = 3,
		Polish = 4,
		Spanish = 5,
		Italian = 6,
		Swedish = 7,
		Czech = 8,
		Hungarian = 9,
		Dutch = 10,
		Portugese = 11,
		Russian = 12,
		Finnish = 13,
	}

	/// <summary>
	/// The language a settings file's <c>gui</c> <c>language</c> names - <c>l_</c> and the language in small letters,
	/// <c>l_portugese</c> spelled so - and English for any other word, which the original's reader leaves at its default.
	/// </summary>
	public static Language LanguageOf(string setting)
	{
		foreach (Language language in Enum.GetValues<Language>())
		{
			if (setting == "l_" + language.ToString().ToLowerInvariant())
			{
				return language;
			}
		}
		return Language.English;
	}

	private readonly Dictionary<string, string> _entries = new(StringComparer.Ordinal);

	public int Count => _entries.Count;

	/// <summary>Where each key's text came from, <c>file:line</c>, for the report of a later line of it.</summary>
	private readonly Dictionary<string, string> _firstAt = new(StringComparer.Ordinal);

	/// <summary>How many lines gave a key that already had text, and were dropped as the original drops them.</summary>
	public int Duplicates { get; private set; }

	/// <summary>How many lines gave a key no text in the language read, which the original logs as an empty key.</summary>
	public int Empties { get; private set; }

	/// <summary>
	/// How many lines broke the pairing of keys and texts - a line with no semicolon on it, or one ending before its
	/// language's field - so that every key after it takes the text of a line before (<c>localisation.md</c>, section 2).
	/// </summary>
	public int Shifts { get; private set; }

	/// <summary>The language the tables were read in.</summary>
	public Language Read { get; private init; } = Language.English;

	public static CLocalisation Load(CDirectorySettings directories,
		Language language = Language.English, Action<string>? warn = null)
	{
		warn ??= CDiagnostics.Problem;
		var localisation = new CLocalisation { Read = language };
		var buffer = new CTableBuffer();
		// The original reads its tables in the order PhysFS lists them, which ListFiles gives: every name over all the
		// layers once, each its frontmost copy, sorted by byte with case (reversing/findings/FINDINGS-localisation.md,
		// section 3).
		foreach (string file in directories.ListFiles("localisation", "*.csv"))
		{
			buffer.Append(file, warn);
		}
		// An enhanced game's own tables after them, from a folder of their own, which the original never reads - its
		// listing takes one folder and no subfolder (reversing/findings/FINDINGS-guifolders.md, section 3).
		if (Rules.CRulesReader.IsEnhanced(directories))
		{
			foreach (string file in directories.ListFiles(EnhancedDirectory, "*.csv"))
			{
				buffer.Append(file, warn);
			}
		}
		localisation.Fill(buffer, (int)language, warn);
		return localisation;
	}

	/// <summary>
	/// Where a mod keeps the tables it has for an enhanced game alone: read after the others and only in an enhanced
	/// game, in the same form (<c>docs/mechanics/gameoptions.md</c>, section 5).
	/// </summary>
	public const string EnhancedDirectory = "localisation/openhoi";

	/// <summary>
	/// The original's reading of the joined text (reversing/findings/FINDINGS-localisation.md, section 2): a key for every
	/// line, and a text for every line that reaches its language's field, the two lists then paired by their places.
	/// </summary>
	private void Fill(CTableBuffer buffer, int language, Action<string> warn)
	{
		string text = buffer.Seal();
		string name = ((Language)language).ToString();
		var keys = new List<(string Key, int At)>();
		var texts = new List<string>();
		int start = 0;
		while (true)
		{
			int end = text.IndexOf('\n', start);
			int semicolon = text.IndexOf(';', start);
			// No semicolon left in the text: the reading stops - after the last line that has one, the original's search
			// for its next having found none. *Ours*: a text with no semicolon at all gives nothing.
			if (semicolon < 0)
			{
				break;
			}
			// The key is all before the line's first semicolon - or before the next one, on a later line, where the line
			// has none: that line then gives no text, and every key after it is paired with the text of a line before.
			keys.Add((text[start..semicolon], start));
			int last = semicolon;
			if (end >= 0 && semicolon < end)
			{
				int field = semicolon + 1;
				for (int number = 1; ; number++)
				{
					int next = text.IndexOf(';', field);
					last = next;
					if (number == language)
					{
						// The language's field runs to the next semicolon wherever it is: on a line that ends without
						// one, into the next line, its line break and its key with it; with none left, it is empty.
						texts.Add(next < 0 ? "" : text[field..next]);
						if (next > end)
						{
							warn(buffer.Located(start,
								$"its {name} text has no semicolon after it on its line and runs on into the next, as the original reads it"));
						}
					}
					if (next < 0 || next >= end)
					{
						if (number < language)
						{
							Shift(buffer, start, warn, $"ends before its {name} field");
						}
						break;
					}
					field = next + 1;
				}
			}
			else
			{
				Shift(buffer, start, warn, "has no semicolon");
			}
			if (end < 0 || last < 0)
			{
				break;
			}
			start = end + 1;
		}
		// A table filled in English alone is the ordinary case in any other language: one line says how many keys are
		// without text, where in English each is named.
		int unnamed = 0;
		for (int i = 0; i < keys.Count; i++)
		{
			string key = keys[i].Key;
			// A comment line gives no key; nor does a line beginning with its semicolon, the original's key of nothing.
			if (key.Length == 0 || key[0] == '#')
			{
				continue;
			}
			if (_entries.ContainsKey(key))
			{
				// The first text a key is given stands: a later line of a key that already has text is dropped and
				// logged as a duplicate, its own text never looked at.
				Duplicates++;
				warn(buffer.Located(keys[i].At, $"'{key}' is given again and dropped; its first text, at {_firstAt[key]}, stands"));
				continue;
			}
			// A table writes a line break as a backslash and an n, and the original turns it into one as it copies the
			// text: RES_CHANGE ends in one, and its lines stack.
			string value = (i < texts.Count ? texts[i] : "").Replace("\\n", "\n");
			if (value.Length == 0)
			{
				// The original logs it as an empty key; the key shows as itself unless a later line gives it text.
				Empties++;
				if (language == (int)Language.English)
				{
					warn(buffer.Located(keys[i].At, $"'{key}' has no {name} text"));
				}
				else
				{
					unnamed++;
				}
				continue;
			}
			_entries[key] = value;
			_firstAt[key] = buffer.Place(keys[i].At);
		}
		if (unnamed > 0)
		{
			warn($"{unnamed} lines of the localisation give their key no {name} text; those keys show as themselves unless another line gives them one");
		}
	}

	private void Shift(CTableBuffer buffer, int at, Action<string> warn, string why)
	{
		Shifts++;
		warn(buffer.Located(at,
			$"the line {why}, so it gives no text and every key after it takes the text of a line before, as the original reads it"));
	}

	/// <summary>
	/// Resolves a key, returning it unchanged when absent so unlocalised UI still
	/// renders something identifiable rather than going blank.
	/// </summary>
	public string Localise(string key)
	{
		if (string.IsNullOrEmpty(key))
		{
			return string.Empty;
		}
		return _entries.TryGetValue(key, out string? value) ? value : key;
	}

	/// <summary>Every key that begins with these letters, and its text, in the keys' own order.</summary>
	public IEnumerable<KeyValuePair<string, string>> StartingWith(string prefix)
	{
		return _entries.Where(entry => entry.Key.StartsWith(prefix, StringComparison.Ordinal))
			.OrderBy(entry => entry.Key, StringComparer.Ordinal);
	}

	/// <summary>The text of a key, or null when no table has it - for a caller with something else to try.</summary>
	public string? Find(string key)
	{
		return _entries.TryGetValue(key, out string? value) ? value : null;
	}
}
