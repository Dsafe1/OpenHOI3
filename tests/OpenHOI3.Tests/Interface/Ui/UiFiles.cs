using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Ui;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>
/// Interface files written in the tests, read by every step the client's (each argument a layer, the frontmost first),
/// and the look resolved over them; every report gathered.
/// </summary>
internal sealed class UiFiles
{
	public UiFiles(params string[] layers) : this(CUiRegistry.Standard, layers)
	{
	}

	/// <summary>Read by another engine's registry: <see cref="Later"/> for keys specified and not yet built.</summary>
	public UiFiles(CUiRegistry registry, params string[] layers)
	{
		var texts = layers.Select((text, index) => (IReadOnlyList<(string, string)>)new[] { ($"layer{index}.ui", text) }).ToList();
		Set = CUiLoader.FromTexts(texts, Problems.Add, null, registry);
	}

	/// <summary>The engine every row of the registry is had in.</summary>
	public static CUiRegistry Later { get; } = CUiRegistry.Standard.WithVersion(OpenHOI3.Content.Ui.Schema.CUiVersion.Later);

	public List<string> Problems { get; } = new();

	public CUiSet Set { get; }

	public CUiLook Look(string? theme = null, string? density = null, double canvasWidth = 1920, bool still = false)
	{
		var chosen = new Dictionary<string, string>();
		if (theme is not null)
		{
			chosen["theme"] = theme;
		}
		if (density is not null)
		{
			chosen["density"] = density;
		}
		return CUiLook.Resolve(Set, chosen, canvasWidth, Problems.Add, still: still);
	}

	/// <summary>The one report that contains a text, failing where there is none or several.</summary>
	public string Single(string containing)
	{
		List<string> found = Problems.Where(problem => problem.Contains(containing)).ToList();
		Assert.True(found.Count == 1, $"wanted one report containing \"{containing}\", found {found.Count}:\n" + string.Join("\n", Problems));
		return found[0];
	}

	public void NoProblems() => Assert.True(Problems.Count == 0, "reports:\n" + string.Join("\n", Problems));
}
