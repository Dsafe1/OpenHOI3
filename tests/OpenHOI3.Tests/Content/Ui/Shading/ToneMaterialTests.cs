using System.Linq;
using OpenHOI3.Content.Ui;
using OpenHOI3.Content.Ui.Shading;
using OpenHOI3.Tests.Docs;

namespace OpenHOI3.Tests.Content.Ui.Shading;

/// <summary>The engine's <c>tone</c>, a picture brought to one colour's range, as shipped (<c>ui/shaders/tone.shade</c>; <c>docs/mechanics/uilanguage.md</c>, section 15.2).</summary>
public class ToneMaterialTests
{
	private const string File = "ui/shaders/tone.shade";

	[Fact]
	public void Tone_checks_without_a_report_reads_its_picture_and_is_had()
	{
		CShadeChecked result = CShadeChecker.Check(CRepositoryFiles.Read(File), File, System.Array.Empty<string>());
		Assert.Empty(result.Problems);
		Assert.Equal(new[] { "dark", "light", "lit", "low", "high" }, result.File.Items.OfType<CShadeParam>().Select(p => p.Name));
		Assert.True(CShadeGodotWriter.Write(result).ReadsPicture);
		Assert.True(CUiRegistry.Standard.Materials["tone"].Since <= CUiRegistry.Standard.Version);
	}
}
