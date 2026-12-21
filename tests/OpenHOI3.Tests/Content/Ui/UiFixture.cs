using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Gui;
using OpenHOI3.Content.Ui;

namespace OpenHOI3.Tests.Content.Ui;

/// <summary>
/// Loads interface files written in the tests, by every step the client's: each argument a layer, the frontmost first,
/// its file called <c>layerN.ui</c>; the reports gathered as <c>file:line: message</c>.
/// </summary>
internal sealed class UiFixture
{
	public List<string> Problems { get; } = new();

	public CUiSet Load(params string[] layers) => Load(null, null, layers);

	public CUiSet Load(CGuiTypes? gui, CUiRegistry? registry, params string[] layers)
	{
		var texts = layers.Select((text, index) => (IReadOnlyList<(string, string)>)new[] { ($"layer{index}.ui", text) }).ToList();
		return CUiLoader.FromTexts(texts, Problems.Add, gui, registry);
	}

	/// <summary>One file read alone, not merged.</summary>
	public CUiFile Read(string text, CUiRegistry? registry = null) =>
		CUiReader.Read(text, "test.ui", 0, registry ?? CUiRegistry.Standard, Problems.Add);

	/// <summary>The one report that contains a text, failing where there is none or several.</summary>
	public string Single(string containing)
	{
		List<string> found = Problems.Where(problem => problem.Contains(containing)).ToList();
		Assert.True(found.Count == 1, $"wanted one report containing \"{containing}\", found {found.Count}:\n" + string.Join("\n", Problems));
		return found[0];
	}

	/// <summary>Fails with every report where there is any.</summary>
	public void NoProblems() => Assert.True(Problems.Count == 0, "reports:\n" + string.Join("\n", Problems));
}
