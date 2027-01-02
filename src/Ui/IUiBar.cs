using System;
using OpenHOI3.Gui;

namespace OpenHOI3.Ui;

/// <summary>
/// A bar a <see cref="CUiSliderFace"/> draws part by part: a <c>.gui</c> file's scrollbar (<see cref="CGuiScrollbar"/>), or a
/// <c>slider</c> of a mod's own (<see cref="CUiBar"/>).
/// </summary>
public interface IUiBar
{
	/// <summary>Something of it changed: its value, what the pointer is on, whether it is held, locked or greyed.</summary>
	event Action? Changed;

	/// <summary>Whether it runs across, not down.</summary>
	bool Across { get; }

	/// <summary>Whether there is anything to move between.</summary>
	bool HasRange { get; }

	float LessButtonLength { get; }

	float MoreButtonLength { get; }

	float ThumbLength { get; }

	/// <summary>How far the thumb's near edge is from the least value's end.</summary>
	float ThumbStart { get; }

	/// <summary>How far into the thumb's room a value its screen marks stands; null where it marks none.</summary>
	float? MarkOffset { get; }

	/// <summary>The part the pointer is on.</summary>
	EScrollbarPart Pointed { get; }

	/// <summary>The part a button of the mouse is held on.</summary>
	EScrollbarPart HeldPart { get; }

	/// <summary>Whether it can be moved by nobody now: locked, or greyed.</summary>
	bool IsOff { get; }

	/// <summary>How long its parts are along it, as they are drawn.</summary>
	void DrawnByStyle(float less, float thumb, float more);
}
