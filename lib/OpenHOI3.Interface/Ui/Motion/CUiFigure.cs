namespace OpenHOI3.Interface.Ui.Motion;

/// <summary>
/// A number in a text, as the text writes it (<c>docs/mechanics/uilanguage.md</c>, section 14.1): where it stands among
/// the text's characters (<see cref="Start"/> to before <see cref="End"/>, its suffix with it), its value - times a
/// thousand or a million for a <c>k</c> or an <c>M</c> - and its form: its decimals, its separator between thousands,
/// whether it carries a plus, its suffix. A <c>count</c> writes the figures between in this form.
/// </summary>
public sealed record CUiFigure(int Start, int End, double Value)
{
	public int Decimals { get; init; }

	/// <summary>The character between thousands, or nought for none.</summary>
	public char Group { get; init; }

	public bool Plus { get; init; }

	/// <summary><c>k</c>, <c>K</c>, <c>M</c>, or empty.</summary>
	public string Suffix { get; init; } = "";

	public double Multiplier => Suffix switch { "k" or "K" => 1000, "M" => 1_000_000, _ => 1 };
}
