using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Interface.Ui.Effects;

/// <summary>What an effect of the atmosphere's lights are drawn on (<c>docs/mechanics/uilanguage.md</c>, section 15.1): soft shapes, none of which shows its edge.</summary>
public interface IUiLights
{
	/// <summary>A round glow that falls off from its middle.</summary>
	void Glow(double x, double y, double radius, CUiRgba colour);

	/// <summary>A streak from one point to another, so far to either side of its line, soft across it, its colour going from one to the other.</summary>
	void Streak(double fromX, double fromY, double toX, double toY, double half, CUiRgba from, CUiRgba to);
}
