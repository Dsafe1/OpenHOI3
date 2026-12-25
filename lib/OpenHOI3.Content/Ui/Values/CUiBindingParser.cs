using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Ui.Registry;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Values;

/// <summary>
/// Finds and checks the bindings of a quoted text (<c>docs/mechanics/uilanguage.md</c>, section 13.3): every square
/// bracket's content, those nested in a path too, each source and format one of the registry's, an element's field one
/// it gives. A path that leads nowhere is the running engine's to report; here only what is wrong as written.
/// </summary>
public static class CUiBindingParser
{
	/// <summary>How deep bindings may stand in each other's paths: a text past it is reported, where the stack would run out.</summary>
	public const int MostNested = 50;

	/// <summary>Whether a text is one binding and nothing more: <c>"[element:threat.plain|ramp:threat]"</c>.</summary>
	public static bool IsWhole(string text)
	{
		if (text.Length < 3 || text[0] != '[' || text[^1] != ']')
		{
			return false;
		}
		int depth = 0;
		for (int i = 0; i < text.Length; i++)
		{
			depth += text[i] == '[' ? 1 : text[i] == ']' ? -1 : 0;
			if (depth == 0 && i < text.Length - 1)
			{
				return false;
			}
		}
		return depth == 0;
	}

	/// <summary>Every binding in a text, outermost first, with the faults found in each.</summary>
	public static List<CUiBinding> Parse(string text, CUiRegistry registry, List<string> faults)
	{
		var bindings = new List<CUiBinding>();
		Scan(text, registry, faults, bindings, 0);
		return bindings;
	}

	private static void Scan(string text, CUiRegistry registry, List<string> faults, List<CUiBinding> bindings, int nested)
	{
		if (nested > MostNested)
		{
			faults.Add($"bindings nested more than {MostNested} deep");
			return;
		}
		int i = 0;
		while (i < text.Length)
		{
			if (text[i] == ']')
			{
				faults.Add($"a ']' with no '[' in \"{text}\"");
				i++;
				continue;
			}
			if (text[i] != '[')
			{
				i++;
				continue;
			}
			int depth = 0;
			int end = -1;
			for (int j = i; j < text.Length; j++)
			{
				depth += text[j] == '[' ? 1 : text[j] == ']' ? -1 : 0;
				if (depth == 0)
				{
					end = j;
					break;
				}
			}
			if (end < 0)
			{
				faults.Add($"a '[' with no ']' in \"{text}\"");
				return;
			}
			string inner = text[(i + 1)..end];
			bindings.Add(One(inner, registry, faults));
			Scan(PathOf(inner), registry, faults, bindings, nested + 1);
			i = end + 1;
		}
	}

	/// <summary>A binding's path with its formats cut off, the bars inside nested bindings kept.</summary>
	private static string PathOf(string inner)
	{
		int bar = TopLevelIndex(inner, '|');
		return bar < 0 ? inner : inner[..bar];
	}

	private static CUiBinding One(string inner, CUiRegistry registry, List<string> faults)
	{
		string head = PathOf(inner);
		int colon = TopLevelIndex(head, ':');
		int dot = TopLevelIndex(head, '.');
		int split = colon >= 0 && (dot < 0 || colon < dot) ? colon : dot;
		string source = split < 0 ? head : head[..split];
		string path = split < 0 ? "" : head[(split + 1)..];
		if (!registry.Sources.TryGetValue(source, out CUiSource? known))
		{
			faults.Add($"'[{inner}]': no source is called '{source}'" + CUiNearest.Suggest(source, registry.Sources.Keys));
		}
		else if (known.Fields.Count > 0 && path.Length > 0)
		{
			string field = known.Name == "element" ? (path.Contains('.') ? path[(path.LastIndexOf('.') + 1)..] : "") : path;
			if (field.Length > 0 && !field.Contains('[') && !known.Fields.Contains(field.ToLowerInvariant()))
			{
				faults.Add($"'[{inner}]': {known.Name} gives no '{field}'; it gives {string.Join(", ", known.Fields)}");
			}
		}
		var formats = new List<(string, string)>();
		if (head.Length < inner.Length)
		{
			foreach (string written in inner[(head.Length + 1)..].Split('|'))
			{
				int formatColon = written.IndexOf(':');
				string name = formatColon < 0 ? written : written[..formatColon];
				string argument = formatColon < 0 ? "" : written[(formatColon + 1)..];
				if (!registry.Formats.TryGetValue(name, out CUiFormat? format))
				{
					faults.Add($"'[{inner}]': no format is called '{name}'" + CUiNearest.Suggest(name, registry.Formats.Keys));
				}
				else if (format.TakesName != (argument.Length > 0))
				{
					faults.Add(format.TakesName
						? $"'[{inner}]': {name} takes a name, as 'ramp:threat'"
						: $"'[{inner}]': {name} takes nothing after a colon");
				}
				formats.Add((name.ToLowerInvariant(), argument));
			}
		}
		return new CUiBinding(source.ToLowerInvariant(), path, formats.Count == 0 ? CUiBinding.NoFormats : formats);
	}

	private static int TopLevelIndex(string text, char wanted)
	{
		int depth = 0;
		for (int i = 0; i < text.Length; i++)
		{
			char c = text[i];
			if (c == '[')
			{
				depth++;
			}
			else if (c == ']')
			{
				depth--;
			}
			else if (c == wanted && depth == 0)
			{
				return i;
			}
		}
		return -1;
	}

	/// <summary>The ramps a text's bindings name, for the check that some theme gives each.</summary>
	public static IEnumerable<string> Ramps(IEnumerable<CUiBinding> bindings) =>
		bindings.SelectMany(binding => binding.Formats).Where(format => format.Format == "ramp").Select(format => format.Name);
}
