using System;
using System.Collections.Generic;
using OpenHOI3.Content.Frontend;

namespace OpenHOI3.Interface.Frontend;

/// <summary>
/// The lightning over a mod's main menu (<c>docs/mechanics/frontendlook.md</c>, section 4.3): strikes at drawn intervals, each
/// of a drawn number of flashes; the flash, 0 to 1, at any time; and each strike's thunder, a sound drawn and a delay. The
/// draws are the caller's - the process's generator, never the game's.
/// </summary>
public sealed class CLightning
{
	private readonly CLightningLook _look;
	private readonly Func<double> _draw;
	private readonly List<(double Start, float Strength, bool Last)> _flashes = new();
	private readonly List<(double At, int Sound)> _thunders = new();
	private double _nextStrike = double.PositiveInfinity;

	/// <param name="draw">A figure from nought up to, not including, one.</param>
	public CLightning(CLightningLook look, Func<double> draw)
	{
		_look = look;
		_draw = draw;
	}

	/// <summary>When the next strike of its own comes; infinity until the first is struck.</summary>
	public double NextStrike => _nextStrike;

	private double Between(double low, double high) => low + (high - low) * _draw();

	/// <summary>
	/// A strike now - the entrance's, and each of the lightning's own - and the next drawn after it. The entrance's is the
	/// greatest the look allows: as many flashes as it gives a strike, each at its brightest.
	/// </summary>
	public void Strike(double now, bool full = false)
	{
		int most = Math.Max(_look.FlashesMax, _look.FlashesMin);
		int flashes = full ? most : (int)Math.Floor(Between(_look.FlashesMin, _look.FlashesMax + 1 - 1e-9));
		flashes = Math.Clamp(flashes, _look.FlashesMin, most);
		double at = now;
		for (int i = 0; i < flashes; i++)
		{
			_flashes.Add((at, full ? 1f : (float)Between(0.55, 1.0), i == flashes - 1));
			at += _look.Flash + _look.Gap;
		}
		if (_look.Sounds.Count > 0)
		{
			int sound = Math.Min((int)(_draw() * _look.Sounds.Count), _look.Sounds.Count - 1);
			_thunders.Add((now + Between(_look.SoundDelayMin, _look.SoundDelayMax), sound));
		}
		_nextStrike = now + Between(_look.EveryMin, _look.EveryMax);
	}

	/// <summary>The lightning brought to a time: a strike of its own where one is due, and the flashes over let go.</summary>
	public void Advance(double now)
	{
		if (now >= _nextStrike)
		{
			Strike(now);
		}
		_flashes.RemoveAll(flash => now > flash.Start + Length(flash.Last));
	}

	/// <summary>The thunders due by a time, by their sound's place in the look's list, each given once.</summary>
	public List<int> Thunders(double now)
	{
		var due = new List<int>();
		for (int i = _thunders.Count - 1; i >= 0; i--)
		{
			if (_thunders[i].At <= now)
			{
				due.Insert(0, _thunders[i].Sound);
				_thunders.RemoveAt(i);
			}
		}
		return due;
	}

	private double Rise => _look.Flash * 0.1;

	private double Length(bool last) => Rise + (last ? Math.Max(_look.Flash * 0.9, _look.Afterglow) : _look.Flash * 0.9);

	/// <summary>The flash at a time, 0 to 1: the brightest of the flashes then.</summary>
	public float Flash(double now)
	{
		float flash = 0f;
		foreach ((double start, float strength, bool last) in _flashes)
		{
			flash = Math.Max(flash, strength * Envelope(now - start, last));
		}
		return flash;
	}

	/// <summary>One flash's shape: up in a tenth of its length, then down, the last over the afterglow.</summary>
	private float Envelope(double into, bool last)
	{
		if (into < 0)
		{
			return 0f;
		}
		if (into < Rise)
		{
			return (float)(into / Rise);
		}
		double fall = last ? Math.Max(_look.Flash * 0.9, _look.Afterglow) : _look.Flash * 0.9;
		double s = (into - Rise) / fall;
		return s >= 1 ? 0f : (float)((1 - s) * (1 - s));
	}
}
