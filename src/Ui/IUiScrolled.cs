using System;

namespace OpenHOI3.Ui;

/// <summary>
/// What a rail stands beside (<c>docs/mechanics/uilanguage.md</c>, section 16): something longer than it shows, moved by the
/// unit - a gliding list, or a declared <c>scroll</c>.
/// </summary>
public interface IUiScrolled
{
	/// <summary>Whether there is more than shows.</summary>
	bool Scrolls { get; }

	/// <summary>How far down it is, nought at its top and one at its foot.</summary>
	float ScrollShare { get; }

	/// <summary>The share of it in view.</summary>
	float ViewShare { get; }

	/// <summary>It moved, or is longer or shorter than it was.</summary>
	event Action? Glided;

	void GlideTo(float share, bool eased);

	void GlideNotches(int notches);
}
