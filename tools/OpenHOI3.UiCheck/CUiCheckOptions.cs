using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using OpenHOI3.Content;

namespace OpenHOI3.UiCheck;

/// <summary>The tool's arguments (<c>docs/uicheck.md</c>, section 1), each <c>key=value</c> but the install's folder.</summary>
internal sealed class CUiCheckOptions
{
	public const string Usage =
		"OpenHOI3.UiCheck [<install>] [mod=<name>|<A|B>] [userdir=<folder>] [window=<a,b>] [theme=<a,b>] [density=<a,b>]\n" +
		"                 [shapes=<1920x1080,1366x768@0.75>] [scales=<1,0.5>] [languages=<english,german|all>]\n" +
		"                 [fonts=<folder>] [json=<file>] [accepted=<file>] [accept=<file>]\n" +
		"                 [faces=<file>] [contrast=<3>] [every]";

	public string? Install { get; private set; }

	public string? Mod { get; private set; }

	public string? UserDir { get; private set; }

	public HashSet<string> Windows { get; } = new(StringComparer.OrdinalIgnoreCase);

	public HashSet<string> Themes { get; } = new(StringComparer.OrdinalIgnoreCase);

	public HashSet<string> Densities { get; } = new(StringComparer.OrdinalIgnoreCase);

	public List<CUiCheckShape> Shapes { get; private set; } = Default();

	/// <summary>Null for every language the mod's own tables give words in.</summary>
	public List<CLocalisation.Language>? Languages { get; private set; }

	public string? Fonts { get; private set; }

	public string? Json { get; private set; }

	/// <summary>The file of the findings accepted, which gate nothing (<see cref="CUiCheckAccepted"/>).</summary>
	public string? Accepted { get; private set; }

	/// <summary>The file this run's findings are written into as accepted.</summary>
	public string? Accept { get; private set; }

	/// <summary>A file every window's face is written into, every token followed (<see cref="CUiCheckFaces"/>).</summary>
	public string? Faces { get; private set; }

	/// <summary>Words whose contrast with what lies under them is less are told; nought for none (<see cref="OpenHOI3.Interface.Ui.Check.CUiContrast"/>).</summary>
	public double Contrast { get; private set; }

	/// <summary>Every look of each finding listed, not the first three.</summary>
	public bool Every { get; private set; }

	public static List<CUiCheckShape> Default() =>
		CUiCheckShape.DefaultScreens.SelectMany(screen => CUiCheckShape.DefaultScales.Select(scale => new CUiCheckShape(screen.Width, screen.Height, scale)))
			.Append(CUiCheckShape.Large).ToList();

	/// <summary>The arguments read; null with the fault written where one is not understood.</summary>
	public static CUiCheckOptions? Parse(IReadOnlyList<string> args, TextWriter error)
	{
		var options = new CUiCheckOptions();
		string? shapes = null;
		bool scaled = false;
		List<double> scales = CUiCheckShape.DefaultScales.ToList();
		foreach (string argument in args)
		{
			int equals = argument.IndexOf('=');
			string key = equals > 0 ? argument[..equals] : "";
			string value = equals > 0 ? argument[(equals + 1)..] : argument;
			IEnumerable<string> List() => value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
			switch (key)
			{
				case "" when argument == "every":
					options.Every = true;
					break;
				case "" when options.Install is null && !argument.StartsWith('-'):
					options.Install = argument;
					break;
				case "mod":
					options.Mod = value;
					break;
				case "userdir":
					options.UserDir = value;
					break;
				case "window":
					options.Windows.UnionWith(List());
					break;
				case "theme":
					options.Themes.UnionWith(List());
					break;
				case "density":
					options.Densities.UnionWith(List());
					break;
				case "shapes":
					shapes = value;
					break;
				case "scales":
					scaled = true;
					scales = new List<double>();
					foreach (string figure in List())
					{
						if (!double.TryParse(figure, NumberStyles.Float, CultureInfo.InvariantCulture, out double scale) || scale <= 0)
						{
							error.WriteLine($"scales: '{figure}' is not a figure above nought");
							return null;
						}
						scales.Add(scale);
					}
					break;
				case "languages":
					if (value.Equals("all", StringComparison.OrdinalIgnoreCase))
					{
						options.Languages = Enum.GetValues<CLocalisation.Language>().ToList();
						break;
					}
					options.Languages = new List<CLocalisation.Language>();
					foreach (string name in List())
					{
						if (!Enum.TryParse(name, ignoreCase: true, out CLocalisation.Language language))
						{
							error.WriteLine($"languages: '{name}' is none of {string.Join(", ", Enum.GetNames<CLocalisation.Language>()).ToLowerInvariant()}");
							return null;
						}
						options.Languages.Add(language);
					}
					break;
				case "fonts":
					options.Fonts = value;
					break;
				case "contrast":
					if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double contrast))
					{
						error.WriteLine($"contrast: '{value}' is no figure");
						return null;
					}
					options.Contrast = contrast;
					break;
				case "faces":
					options.Faces = value;
					break;
				case "json":
					options.Json = value;
					break;
				case "accepted":
					options.Accepted = value;
					break;
				case "accept":
					options.Accept = value;
					break;
				default:
					error.WriteLine($"'{argument}' is not understood\n{Usage}");
					return null;
			}
		}
		if (shapes is not null || scaled)
		{
			string screens = shapes ?? string.Join(",", CUiCheckShape.DefaultScreens.Select(screen => $"{screen.Width}x{screen.Height}"));
			List<CUiCheckShape>? parsed = CUiCheckShape.Parse(screens, scales, out string fault);
			if (parsed is null || parsed.Count == 0)
			{
				error.WriteLine("shapes: " + (fault.Length > 0 ? fault : "none given"));
				return null;
			}
			options.Shapes = parsed;
		}
		return options;
	}

	/// <summary>The options for a run with no arguments but these, for the tests.</summary>
	public static CUiCheckOptions For(IEnumerable<CUiCheckShape> shapes) => new() { Shapes = shapes.ToList() };
}
