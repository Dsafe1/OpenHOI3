using System;

namespace OpenHOI3.Interface.Ui.Motion;

/// <summary>
/// The clock of a motion that is played out and played back (<c>docs/mechanics/uilanguage.md</c>, section 14, <c>back = yes</c>):
/// how far into it one is, in its own seconds, going on towards its end while it is <see cref="Out"/> and back towards its
/// beginning while it is not. Turned in the middle it goes the other way **from where it stands**, so what it moves never jumps;
/// at either end it rests.
/// </summary>
public sealed class CUiToAndFro
{
	private double _from;
	private double _since;
	private double _rate = 1;

	/// <param name="length">How long it is, in seconds.</param>
	/// <param name="isOut">Whether it rests at its end, and not at its beginning.</param>
	public CUiToAndFro(double length, bool isOut = false)
	{
		Length = Math.Max(0, length);
		Out = isOut;
		_from = isOut ? Length : 0;
		_since = double.NegativeInfinity;
	}

	public double Length { get; }

	/// <summary>Whether it goes, or has gone, to its end.</summary>
	public bool Out { get; private set; }

	/// <summary>Sent the one way or the other from where it stands now; nothing where it goes that way already.</summary>
	/// <param name="rate">How many of its own seconds go by in one.</param>
	public void Turn(bool isOut, double now, double rate = 1)
	{
		if (isOut == Out)
		{
			return;
		}
		_from = At(now);
		_since = now;
		_rate = rate;
		Out = isOut;
	}

	/// <summary>Put at one of its ends at once.</summary>
	public void Rest(bool isOut)
	{
		Out = isOut;
		_from = isOut ? Length : 0;
		_since = double.NegativeInfinity;
	}

	/// <summary>How far into the motion it is, nought to its length.</summary>
	public double At(double now)
	{
		if (double.IsNegativeInfinity(_since))
		{
			return _from;
		}
		double gone = Math.Max(0, now - _since) * _rate;
		return Math.Clamp(Out ? _from + gone : _from - gone, 0, Length);
	}

	/// <summary>Whether it has yet to come to the end it goes to.</summary>
	public bool Moving(double now) => At(now) is var at && (Out ? at < Length : at > 0);
}
