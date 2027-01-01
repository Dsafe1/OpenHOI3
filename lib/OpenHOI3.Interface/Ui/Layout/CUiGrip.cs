using System;

namespace OpenHOI3.Interface.Ui.Layout;

/// <summary>
/// A button of the mouse held on something that is dragged and clicked with it too (<c>docs/mechanics/uilanguage.md</c>, section 16): it is a
/// drag from the moment the pointer has gone <see cref="Threshold"/> pixels from where the button went down, and stays one should it come
/// back; let go before that, it was a click.
/// </summary>
public sealed class CUiGrip
{
	/// <summary>How far the pointer goes, in the screen's pixels, before a press becomes a drag.</summary>
	public const double Threshold = 6;

	private int _button;
	private double _x, _y;

	/// <summary>Whether a button that went down on it is held.</summary>
	public bool Held { get; private set; }

	public bool Dragging { get; private set; }

	/// <param name="atOnce">Whether the button only drags, and so from the first pixel.</param>
	public void Press(int button, double x, double y, bool atOnce = false) => (_button, _x, _y, Held, Dragging) = (button, x, y, true, atOnce);

	/// <summary>The pointer moved. Answers whether it became a drag by this.</summary>
	public bool Move(double x, double y)
	{
		if (!Held || Dragging || Math.Sqrt((x - _x) * (x - _x) + (y - _y) * (y - _y)) < Threshold)
		{
			return false;
		}
		return Dragging = true;
	}

	/// <summary>A button let go, whichever: nothing is held after it. Answers whether that was a click of it.</summary>
	public bool Release(int button, double x, double y)
	{
		Move(x, y);                                         // a pointer that jumped there without a word
		bool clicked = Held && !Dragging && button == _button;
		LetGo();
		return clicked;
	}

	public void LetGo() => Held = Dragging = false;
}
