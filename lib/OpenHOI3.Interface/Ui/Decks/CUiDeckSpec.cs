using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Interface.Ui.Decks;

/// <summary>
/// The deck a declared window is a card of, resolved under a look (<c>docs/mechanics/uilanguage.md</c>, section 11.7): its
/// name - every window up that names it is a card of the one deck, whatever its type - and how the cards under the top one
/// stand: each <see cref="Step"/> higher and <see cref="Narrow"/> further in at either side than the one over it,
/// <see cref="Shade"/> darker, no more than <see cref="Shown"/> of them seen.
/// </summary>
public sealed record CUiDeckSpec(string Name)
{
	public double Step { get; init; } = 28;

	public double Narrow { get; init; } = 8;

	public double Shade { get; init; } = 0.18;

	public int Shown { get; init; } = 3;

	/// <summary>The deck a window declares; null where it declares none, or gives it no name.</summary>
	public static CUiDeckSpec? Of(CUiProps window, CUiLook look)
	{
		if (window.Get("deck")?.Block is not { } deck || deck.Text("name") is not { Length: > 0 } name)
		{
			return null;
		}
		var plain = new CUiDeckSpec(name);
		double Figure(string key, double fallback) => deck.Get(key) is { } value ? look.NumberOf(value) : fallback;
		return plain with
		{
			Step = Figure("step", plain.Step), Narrow = Figure("narrow", plain.Narrow), Shade = Figure("shade", plain.Shade),
			Shown = (int)Figure("shown", plain.Shown),
		};
	}

	/// <summary>The room the strips take over the top card, for so many cards in the deck.</summary>
	public double Reserve(int cards) => Step * System.Math.Clamp(cards - 1, 0, Shown);

	/// <summary>
	/// Where a card stands that has <paramref name="depth"/> cards over it - part of the way between two places while it moves
	/// from one to the other - behind the top card: as high as that one, so its foot is hidden, its top showing over it.
	/// </summary>
	public CUiRect At(CUiRect top, double depth)
	{
		double deep = System.Math.Clamp(depth, 0, Shown);
		return new CUiRect(top.X + Narrow * deep, top.Y - Step * deep, System.Math.Max(0, top.W - 2 * Narrow * deep), top.H);
	}

	/// <summary>How bright a card is drawn: one at the top, <see cref="Shade"/> less for each card over it.</summary>
	public double Light(double depth) => System.Math.Clamp(1 - Shade * System.Math.Max(0, depth), 0.1, 1);

	/// <summary>Whether a card is so deep that nothing of it is drawn.</summary>
	public bool Hides(int depth) => depth > Shown;
}
