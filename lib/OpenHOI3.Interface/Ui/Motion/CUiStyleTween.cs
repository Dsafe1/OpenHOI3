using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Ui.Shapes;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Interface.Ui.Motion;

/// <summary>
/// A node's face easing between the faces its states give it (<c>docs/mechanics/uilanguage.md</c>, section 9.3): every
/// colour, length and figure that differs - each layer's colour, width, inset, offset, blur, spread, reach and alpha, the
/// words' colour and size, the shape's cuts, rounds and notches, the lift, opacity and scale - eased **from where it stands** by the transition of the face it
/// is going to, and each state's share nought to one beside it, for a shader's <c>hover</c>... (15.4). A layer the new
/// face takes away goes at once, and one it adds comes at once: what eases is what both have. Pure but for the aim kept:
/// <see cref="At"/> is a function of the time.
/// </summary>
public sealed class CUiStyleTween
{
	private readonly Dictionary<string, CUiTween> _figures = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, CUiTween> _colours = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, CUiTween> _states = new(StringComparer.OrdinalIgnoreCase);

	public CUiStyleTween(CUiComputedStyle rest, IReadOnlySet<string>? states = null)
	{
		Target = rest;
		Lay(rest, 0, CUiMotionSpec.Instant, jump: true);
		foreach (string state in states ?? new HashSet<string>())
		{
			_states[state] = CUiTween.Still(1);
		}
	}

	/// <summary>The face it is going to.</summary>
	public CUiComputedStyle Target { get; private set; }

	/// <summary>Sends it to another face from where it stands now, by that face's transition; the states it is in eased alike.</summary>
	public void Aim(CUiComputedStyle target, IReadOnlySet<string> states, double now)
	{
		Target = target;
		Lay(target, now, target.Transition, jump: false);
		foreach (string state in _states.Keys.Union(states, StringComparer.OrdinalIgnoreCase).ToList())
		{
			double to = states.Contains(state) ? 1 : 0;
			_states[state] = _states.TryGetValue(state, out CUiTween? tween)
				? tween.Retarget(to, now, target.Transition)
				: new CUiTween(0, to, CUiRgba.Clear, CUiRgba.Clear, now, target.Transition);
		}
	}

	private void Lay(CUiComputedStyle face, double now, CUiMotionSpec motion, bool jump)
	{
		void Figure(string key, double to)
		{
			_figures[key] = !jump && _figures.TryGetValue(key, out CUiTween? tween) ? tween.Retarget(to, now, motion) : CUiTween.Still(to);
		}
		void Colour(string key, CUiRgba to)
		{
			_colours[key] = !jump && _colours.TryGetValue(key, out CUiTween? tween) ? tween.RetargetColour(to, now, motion) : CUiTween.StillColour(to);
		}
		Figure("lift", face.Lift);
		Figure("raise", face.Raise);
		Figure("shift.x", face.Shift.X);
		Figure("shift.y", face.Shift.Y);
		Figure("opacity", face.Opacity);
		Figure("scale", face.Scale);
		Figure("text.size", face.Text.Size);
		CUiShape shape = face.Shape;
		Figure("cut.ul", shape.CutUpperLeft);
		Figure("cut.ur", shape.CutUpperRight);
		Figure("cut.lr", shape.CutLowerRight);
		Figure("cut.ll", shape.CutLowerLeft);
		Figure("round.ul", shape.RoundUpperLeft);
		Figure("round.ur", shape.RoundUpperRight);
		Figure("round.lr", shape.RoundLowerRight);
		Figure("round.ll", shape.RoundLowerLeft);
		Figure("notch.l", shape.NotchLeft);
		Figure("notch.r", shape.NotchRight);
		Colour("text.colour", face.Text.Colour);
		foreach (CUiComputedLayer layer in face.Layers)
		{
			CKeys at = KeysOf(layer.Name);
			Colour(at.Colour, layer.Colour);
			if (layer.Length is { } length)
			{
				Figure(at.Length, length);
			}
			if (layer.Gradient is { } gradient)
			{
				Colour(at.From, gradient.From);
				Colour(at.To, gradient.To);
			}
			if (layer.Tint is { } tint)
			{
				Colour(at.Tint, tint);
			}
			Figure(at.Width, layer.Width);
			Figure(at.Inset, layer.Inset);
			Figure(at.X, layer.Offset.X);
			Figure(at.Y, layer.Offset.Y);
			Figure(at.Blur, layer.Blur);
			Figure(at.Spread, layer.Spread);
			Figure(at.Reach, layer.Reach);
			Figure(at.Alpha, layer.Alpha);
		}
	}

	/// <summary>What a layer's values are kept under, by its name: put together once, and not a dozen texts a layer in every frame of a fade.</summary>
	private sealed class CKeys(string at)
	{
		public string Colour { get; } = at + "colour";
		public string Tint { get; } = at + "tint";
		public string From { get; } = at + "from";
		public string To { get; } = at + "to";
		public string Length { get; } = at + "length";
		public string Width { get; } = at + "width";
		public string Inset { get; } = at + "inset";
		public string X { get; } = at + "x";
		public string Y { get; } = at + "y";
		public string Blur { get; } = at + "blur";
		public string Spread { get; } = at + "spread";
		public string Reach { get; } = at + "reach";
		public string Alpha { get; } = at + "alpha";
	}

	private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, CKeys> Keys = new(StringComparer.OrdinalIgnoreCase);

	private static CKeys KeysOf(string layer) => Keys.GetOrAdd(layer, static name => new CKeys("layer." + name + "."));

	/// <summary>The face as it stands at a time: the target's, every value that eases where it has got to.</summary>
	public CUiComputedStyle At(double now)
	{
		if (Done(now))
		{
			return Target;
		}
		double F(string key) => _figures[key].At(now);
		CUiRgba C(string key) => _colours[key].ColourAt(now);
		CUiComputedStyle target = Target;
		return new CUiComputedStyle
		{
			Name = target.Name,
			Shape = new CUiShape
			{
				CutUpperLeft = F("cut.ul"), CutUpperRight = F("cut.ur"), CutLowerRight = F("cut.lr"), CutLowerLeft = F("cut.ll"),
				RoundUpperLeft = F("round.ul"), RoundUpperRight = F("round.ur"), RoundLowerRight = F("round.lr"), RoundLowerLeft = F("round.ll"),
				NotchLeft = F("notch.l"), NotchRight = F("notch.r"),
			},
			Pad = target.Pad, Transition = target.Transition, Sounds = target.Sounds,
			Change = target.Change, Snap = target.Snap, MovingSnapped = target.MovingSnapped, From = target.From,
			Lift = F("lift"), Raise = F("raise"), Shift = (F("shift.x"), F("shift.y")), Opacity = F("opacity"), Scale = F("scale"),
			Text = target.Text with { Size = F("text.size"), Colour = C("text.colour") },
			Layers = target.Layers.Select(layer =>
			{
				CKeys at = KeysOf(layer.Name);
				return layer with
				{
					Colour = C(at.Colour), Tint = layer.Tint is null ? null : C(at.Tint),
					Length = layer.Length is null ? null : F(at.Length),
					Gradient = layer.Gradient is { } gradient ? (C(at.From), C(at.To), gradient.Angle) : null, Width = F(at.Width), Inset = F(at.Inset), Offset = (F(at.X), F(at.Y)),
					Blur = F(at.Blur), Spread = F(at.Spread), Reach = F(at.Reach), Alpha = F(at.Alpha),
				};
			}).ToList(),
		};
	}

	/// <summary>A state's share at a time, nought to one as eased: what a shader reads as <c>hover</c>.</summary>
	public double State(string state, double now) => _states.TryGetValue(state, out CUiTween? tween) ? tween.At(now) : 0;

	/// <summary>Whether everything has come to rest: then the node leaves the animator's list.</summary>
	public bool Done(double now) => Done(_figures, now) && Done(_colours, now) && Done(_states, now);

	private static bool Done(Dictionary<string, CUiTween> tweens, double now)
	{
		foreach (CUiTween tween in tweens.Values)
		{
			if (!tween.Done(now))
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>Whether its edges move at a time - a lift or a scale easing - for <c>snap</c>: a node drawn where its motion puts it.</summary>
	public bool Moving(double now) =>
		!(_figures["lift"].Done(now) && _figures["shift.x"].Done(now) && _figures["shift.y"].Done(now) && _figures["scale"].Done(now));
}
