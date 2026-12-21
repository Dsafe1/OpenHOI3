using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Ui;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// The Video tab's rows for a declared interface's theme and density - <c>ui_theme</c> and <c>ui_density</c> in
/// <c>openhoi_settings.txt</c> (<c>docs/mechanics/uilanguage.md</c>, section 18). A mod's interface files declare them in a
/// window of their own, <see cref="WindowName"/>, as rows of the original's kind: a value the screen writes and two arrows.
/// A row with nothing to choose from is not shown. Element names are the contract here as everywhere.
/// </summary>
public static class CInterfaceLookRow
{
	public const string WindowName = "openhoi_interface_options";

	public const string ThemeLabel = "openhoi_theme_label";
	public const string ThemeValue = "openhoi_theme_value";
	public const string ThemePrevious = "openhoi_theme_prev";
	public const string ThemeNext = "openhoi_theme_next";

	public const string DensityLabel = "openhoi_density_label";
	public const string DensityValue = "openhoi_density_value";
	public const string DensityPrevious = "openhoi_density_prev";
	public const string DensityNext = "openhoi_density_next";

	/// <summary>The density taken by the canvas's width, what is had where nothing is chosen; and the one that changes nothing.</summary>
	public const string Auto = "auto";
	public const string Default = "default";

	/// <summary>The words of the two densities no file declares.</summary>
	public const string AutoKey = "OPENHOI_DENSITY_AUTO";
	public const string DefaultKey = "OPENHOI_DENSITY_DEFAULT";

	/// <summary>The themes there are to choose from, the default first.</summary>
	public static IReadOnlyList<string> Themes(CUiSet set) =>
		set.Themes.Values.OrderBy(theme => theme.IsDefault ? 0 : 1).Select(theme => theme.Name).ToList();

	/// <summary>The densities: by the canvas, the plain one, and those declared; none where none is declared.</summary>
	public static IReadOnlyList<string> Densities(CUiSet set)
	{
		List<string> declared = set.Densities.Keys.Where(name => !name.Equals(Default, StringComparison.OrdinalIgnoreCase)).ToList();
		return declared.Count == 0 ? Array.Empty<string>() : new[] { Auto, Default }.Concat(declared).ToList();
	}

	/// <summary>The choice as it is shown: itself where it is one of them, else the first - a name the mod does not declare is passed over.</summary>
	public static string Held(IReadOnlyList<string> names, string chosen) =>
		names.FirstOrDefault(name => name.Equals(chosen, StringComparison.OrdinalIgnoreCase)) ?? names.FirstOrDefault() ?? "";

	/// <summary>The next name up or down, wrapping at both ends, as the original's rows of arrows do.</summary>
	public static string Step(IReadOnlyList<string> names, string chosen, int by)
	{
		if (names.Count == 0)
		{
			return "";
		}
		int at = names.ToList().IndexOf(Held(names, chosen));
		return names[((at + by) % names.Count + names.Count) % names.Count];
	}

	/// <summary>A theme's or a density's words: its <c>title</c>'s, or its name where it gives none.</summary>
	public static string Title(CUiSet set, string name, bool density, Func<string, string> localise)
	{
		string title = density
			? set.Densities.TryGetValue(name, out CUiDensity? dense) ? dense.Title : name == Auto ? AutoKey : name == Default ? DefaultKey : ""
			: set.Themes.TryGetValue(name, out CUiTheme? theme) ? theme.Title : "";
		return title.Length > 0 ? localise(title) : name;
	}
}
