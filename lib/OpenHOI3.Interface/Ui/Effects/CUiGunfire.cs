using System;
using System.Collections.Generic;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Interface.Ui.Effects;

/// <summary>
/// The guns over a city (<c>docs/mechanics/uilanguage.md</c>, section 15.1), with no engine: <c>flak</c>, now and then a burst or
/// three somewhere in the rectangle, a flash and a few sparks that leave a dark puff spreading and thinning; <c>tracers</c>,
/// guns along the rectangle's foot firing short streams that climb and fade; <c>horizon_flashes</c>, a light swelling up in it and
/// gone. What is there now is worked out by <see cref="Advance"/> and laid on <see cref="IUiLights"/> by <see cref="Draw"/>; at its
/// steady pace nothing is made.
/// </summary>
public sealed class CUiGunfire
{
	private struct Spark
	{
		public double X, Y, Vx, Vy, Age, Size, Lasts, Next;
	}

	private const double BurstLasts = 3, FlashLasts = 0.5, RoundLasts = 1.1;

	/// <summary>How far a round climbs in its time at the pace the figures here are of.</summary>
	private const double Climbs = 880;

	private readonly string _kind;
	private readonly Random _dice;
	private readonly List<Spark> _sources = new(16);     // bursts, flashes, or the guns firing
	private readonly List<Spark> _rounds = new(64);
	private double _wait;
	private bool _begun;

	public CUiGunfire(string kind, Random dice)
	{
		_kind = kind;
		_dice = dice;
	}

	/// <summary>How many a second, on the whole.</summary>
	public double Rate { get; set; } = 0.5;

	public double Speed { get; set; } = 1;

	public double Size { get; set; } = 1;

	/// <summary>How far a stream climbs, or how far a flash's light reaches, in units.</summary>
	public double Reach { get; set; } = Climbs;

	/// <summary>How strong the light is.</summary>
	public double Amount { get; set; } = 1;

	public CUiRgba Tint { get; set; } = CUiRgba.White;

	/// <summary>Already going as it begins.</summary>
	public bool Opens { get; set; }

	/// <summary>How many lights there are now, for a test.</summary>
	public int Count => _sources.Count + _rounds.Count;

	private double Between(double least, double most) => least + _dice.NextDouble() * (most - least);

	private double Wait() => Rate <= 0 ? double.PositiveInfinity : Between(0.4, 1.6) / Rate;

	/// <summary>So many seconds on, in a rectangle.</summary>
	public void Advance(double seconds, CUiRect rect)
	{
		double dt = Math.Clamp(seconds, 0, 0.1) * Speed;
		if (!_begun)
		{
			_begun = true;
			_wait = Wait();
			if (Opens)
			{
				Open(rect);
			}
		}
		_wait -= dt;
		if (_wait <= 0)
		{
			_wait = Wait();
			Fire(rect);
		}
		Age(_sources, dt, _kind == "flak" ? BurstLasts : _kind == "tracers" ? 0 : FlashLasts);
		if (_kind == "tracers")
		{
			Guns(dt);
		}
	}

	private void Fire(CUiRect rect)
	{
		switch (_kind)
		{
			case "flak":
				int count = _dice.NextDouble() < 0.6 ? 1 : 3;
				double x = Between(rect.Left, rect.Right), y = Between(rect.Top, rect.Bottom);
				for (int i = 0; i < count; i++)
				{
					Burst(x + Between(-60, 60), y + Between(-30, 30), -i * 0.18, Between(0.7, 1.2));
				}
				break;
			case "tracers":
				Gun(Between(rect.Left, rect.Right), rect.Bottom - Between(0, 24), Between(-112, -68), 0, Between(0.5, 1.3));
				break;
			default:
				_sources.Add(new Spark { X = Between(rect.Left, rect.Right), Y = Between(rect.Top, rect.Bottom), Size = Between(0.6, 1.4) });
				break;
		}
	}

	/// <summary>The barrage it opens with: a cluster of bursts and one apart, two streams climbing across each other, three flashes.</summary>
	private void Open(CUiRect rect)
	{
		switch (_kind)
		{
			case "flak":
				for (int i = 0; i < 3; i++)
				{
					Burst(rect.Left + rect.W * 0.65 + Between(-80, 80), rect.Top + rect.H * 0.4 + Between(-40, 40), -i * 0.16, Between(0.85, 1.2));
				}
				Burst(rect.Left + rect.W * 0.25, rect.Top + rect.H * 0.75, -0.55, 1);
				break;
			case "tracers":
				Gun(rect.Left + rect.W * 0.36, rect.Bottom - 4, -79, 0, 1.7);
				Gun(rect.Left + rect.W * 0.74, rect.Bottom - 8, -102, -0.3, 1.5);
				break;
			default:
				for (int i = 0; i < 3; i++)
				{
					_sources.Add(new Spark { X = Between(rect.Left, rect.Right), Y = Between(rect.Top, rect.Bottom), Age = -i * 0.22, Size = Between(0.9, 1.4) });
				}
				break;
		}
	}

	private void Burst(double x, double y, double age, double size) => _sources.Add(new Spark { X = x, Y = y, Age = age, Size = size * Size });

	/// <summary>A gun that fires so many degrees from the right for so long: its way kept in <c>Vx</c>.</summary>
	private void Gun(double x, double y, double degrees, double age, double lasts) =>
		_sources.Add(new Spark { X = x, Y = y, Vx = degrees * Math.PI / 180, Age = age, Lasts = lasts });

	/// <summary>Each older, and those past their time gone; the order they came in kept.</summary>
	private static void Age(List<Spark> sparks, double dt, double lasts)
	{
		int kept = 0;
		for (int i = 0; i < sparks.Count; i++)
		{
			Spark spark = sparks[i];
			spark.Age += dt;
			if (spark.Age < (lasts > 0 ? lasts : spark.Lasts + 0.2))
			{
				sparks[kept++] = spark;
			}
		}
		sparks.RemoveRange(kept, sparks.Count - kept);
	}

	private void Guns(double dt)
	{
		double pace = Reach / Climbs;
		for (int i = 0; i < _sources.Count; i++)
		{
			Spark gun = _sources[i];
			gun.Next -= dt;
			if (gun.Age >= 0 && gun.Age < gun.Lasts && gun.Next <= 0)
			{
				gun.Next = Between(0.05, 0.09);
				double way = gun.Vx + Between(-0.04, 0.04), speed = Between(780, 980) * pace;
				_rounds.Add(new Spark { X = gun.X, Y = gun.Y, Vx = Math.Cos(way) * speed, Vy = Math.Sin(way) * speed });
			}
			_sources[i] = gun;
		}
		for (int i = 0; i < _rounds.Count; i++)
		{
			Spark round = _rounds[i];
			round.Vy += 140 * pace * dt;
			round.X += round.Vx * dt;
			round.Y += round.Vy * dt;
			_rounds[i] = round;
		}
		Age(_rounds, dt, RoundLasts);
	}

	private CUiRgba Light(double r, double g, double b, double alpha) =>
		new(r * Tint.R, g * Tint.G, b * Tint.B, Math.Clamp(alpha * Tint.A * Amount, 0, 1));

	public void Draw(IUiLights into)
	{
		switch (_kind)
		{
			case "flak":
				Bursts(into);
				break;
			case "tracers":
				Streams(into);
				break;
			default:
				Flashes(into);
				break;
		}
	}

	private void Flashes(IUiLights into)
	{
		foreach (Spark flash in _sources)
		{
			if (flash.Age < 0)
			{
				continue;
			}
			double k = (1 - flash.Age / FlashLasts) * Math.Min(1, flash.Age / 0.04);
			into.Glow(flash.X, flash.Y, Reach * flash.Size, Light(1, 0.5, 0.2, 0.08 * k));
			into.Glow(flash.X, flash.Y, Reach * 0.467 * flash.Size, Light(1, 0.62, 0.32, 0.14 * k));
		}
	}

	private void Streams(IUiLights into)
	{
		foreach (Spark gun in _sources)
		{
			if (gun.Age >= 0 && gun.Age < gun.Lasts && gun.Next > 0.03)
			{
				into.Glow(gun.X, gun.Y, 16, Light(1, 0.78, 0.45, 0.6));
			}
		}
		foreach (Spark round in _rounds)
		{
			double speed = Math.Max(1e-6, Math.Sqrt(round.Vx * round.Vx + round.Vy * round.Vy));
			double dx = round.Vx / speed, dy = round.Vy / speed, k = 1 - round.Age / RoundLasts;
			into.Streak(round.X - dx * 42, round.Y - dy * 42, round.X - dx * 12, round.Y - dy * 12, 2.6, Light(1, 0.42, 0.18, 0), Light(1, 0.5, 0.22, 0.35 * k));
			into.Streak(round.X - dx * 14, round.Y - dy * 14, round.X, round.Y, 2.2, Light(1, 0.7, 0.35, 0.5 * k), Light(1, 0.86, 0.56, 0.95 * k));
			into.Glow(round.X, round.Y, 9, Light(1, 0.7, 0.4, 0.22 * k));
		}
	}

	private void Bursts(IUiLights into)
	{
		foreach (Spark burst in _sources)
		{
			double age = burst.Age, size = burst.Size;
			if (age < 0)
			{
				continue;
			}
			// The puff: a few soft dark rounds, spreading and thinning.
			double puff = Math.Clamp(age / 0.25, 0, 1) * (1 - age / BurstLasts);
			for (int i = 0; i < 4; i++)
			{
				into.Glow(burst.X + Math.Cos(i * 1.7) * 7 * (1 + age), burst.Y + Math.Sin(i * 2.3) * 5 * (1 + age), (10 + 15 * age) * size,
					new CUiRgba(0.07, 0.07, 0.08, 0.34 * puff));
			}
			if (age >= 0.16)
			{
				continue;
			}
			// The flash and its sparks, in the first tenths of a second.
			double flash = 1 - age / 0.16;
			into.Glow(burst.X, burst.Y, (10 + 16 * (1 - flash)) * size, Light(1, 0.84, 0.58, 0.95 * flash));
			into.Glow(burst.X, burst.Y, 40 * size, Light(1, 0.55, 0.25, 0.2 * flash));
			for (int i = 0; i < 6; i++)
			{
				double way = i * 1.05 + size * 9, dx = Math.Cos(way), dy = Math.Sin(way), far = (10 + 28 * (1 - flash)) * size;
				into.Streak(burst.X + dx * 4, burst.Y + dy * 4, burst.X + dx * far, burst.Y + dy * far, 1.3, Light(1, 0.72, 0.42, 0.85 * flash), Light(1, 0.6, 0.3, 0));
			}
		}
	}
}
