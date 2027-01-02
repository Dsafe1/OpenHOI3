using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Ui;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Interface.Ui.Motion;

/// <summary>
/// A window's coming and going and a node's own animation (<c>docs/mechanics/uilanguage.md</c>, section 14), as a pure
/// function of the animation as written, the seconds since it began by the wall's clock, and the place it plays in.
/// <list type="bullet">
/// <item><c>fade</c>: opacity <c>from</c> and <c>to</c> - coming, nought to one, going, one to nought, where not said.</item>
/// <item><c>slide</c>, <c>drop</c>, <c>rise</c>: moved from an offset or an edge to the place, or from it to one going; an
/// edge is wholly past that side of the place (<c>from = top</c>: its height above). Where nothing is said a drop comes
/// from the top, a rise from the bottom and a slide from the left - ours. A bare figure is so many units that way.</item>
/// <item><c>scale</c>, <c>turn</c>: about its middle, <c>from</c> and <c>to</c>; <c>reveal</c>: uncovered from a side;
/// <c>sweep</c>: the rules drawn out; <c>flash</c>: a colour laid over at once and let go; <c>pulse</c>: a key's value
/// from one to the other and back each <c>time</c>, looping.</item>
/// <item><c>sequence</c> and <c>together</c>: their parts, each written under its kind's name, one after another or at
/// once; <c>stagger</c>: the window's children one after another, <c>step</c> apart, each playing <c>each</c>;
/// <c>shade</c>: darkened; <c>shut</c>: closed onto a line across it;
/// <c>then</c>: another after it; <c>loop</c>: again, forever or so many times; <c>use</c>: a named animation.</item>
/// </list>
/// Before its <c>delay</c> an animation holds where it starts.
/// </summary>
public static class CUiAnimationPlay
{
	private static readonly HashSet<string> Kinds = new(StringComparer.OrdinalIgnoreCase)
		{ "fade", "slide", "drop", "rise", "scale", "turn", "lean", "reveal", "sweep", "stagger", "pulse", "flash", "shade", "shut", "sequence", "together", "grow" };

	/// <summary>An animation as read: its kind, motion, keys, parts, what plays after it, and its loops (-1 forever).</summary>
	public sealed record Spec(string Kind, CUiMotionSpec Motion, CUiProps Props, IReadOnlyList<Spec> Parts, Spec? Then, int Loop);

	/// <summary>
	/// An animation's value - a block, or the name of a top-level <c>animation</c> - read; null for none, and under a look that is
	/// <see cref="CUiLook.Still"/> for a loop without end.
	/// </summary>
	public static Spec? Read(CUiValue? value, CUiLook look, string implied = "") =>
		Written(value, look, implied) is { } spec ? look.Still ? Stilled(spec) : spec : null;

	/// <summary>
	/// An animation for who wants nothing to move (section 14.2): at its end as it begins, with no time and no delay, a window's
	/// children all at once; null for a loop without end, which leaves its node as it is declared. A light that swells is kept and
	/// stands lit (<see cref="CUiPulse.Of"/>), since what it says is to be seen; so is what an animation is besides a motion - a
	/// sound, that what it ended at stays.
	/// </summary>
	public static Spec? Stilled(Spec spec)
	{
		if (spec.Loop < 0 && spec.Kind != "pulse")
		{
			return null;
		}
		return new Spec(spec.Kind == "stagger" ? "together" : spec.Kind, spec.Motion with { Time = 0, Delay = 0, Approach = null, Spring = false }, spec.Props,
			spec.Parts.Select(Stilled).OfType<Spec>().ToList(), spec.Then is null ? null : Stilled(spec.Then), 0);
	}

	private static Spec? Written(CUiValue? value, CUiLook look, string implied)
	{
		if (value is null)
		{
			return null;
		}
		if (value.Block is null)
		{
			return value.Text.Length > 0 && look.Animation(value.Text) is { } named
				? Written(new CUiValue { Form = EUiValueForm.Block, Block = named.Props }, look, "") : null;
		}
		CUiProps props = value.Block;
		if (props.Text("use") is { Length: > 0 } use && look.Animation(use) is { } used)
		{
			var merged = used.Props.All.Where(prop => !props.Has(prop.Key)).Concat(props.All.Where(prop => prop.Key != "use")).ToList();
			props = new CUiProps(merged);
		}
		var parts = props.All.Where(prop => Kinds.Contains(prop.Key) && prop.Value.Block is not null)
			.Select(prop => Written(prop.Value, look, prop.Key)!).ToList();
		string kind = props.Text("kind", implied);
		if (kind.Length == 0)
		{
			kind = parts.Count > 0 ? "together" : "fade";
		}
		CUiMotionSpec basis = props.Get("as") is { } motion ? look.MotionOf(motion) : CUiMotionSpec.Instant;
		var spec = new CUiMotionSpec(props.Get("time") is { } time ? look.Seconds(time) : basis.Time,
			props.Get("ease") is { } ease ? CUiEaseSpec.Of(ease) : basis.Ease)
		{
			Delay = props.Get("delay") is { } delay ? look.Seconds(delay) : basis.Delay,
		};
		int loop = props.Get("loop") is { } loops ? loops.Form == EUiValueForm.Bool ? (loops.IsTrue ? -1 : 0) : (int)loops.Number : 0;
		if (kind == "pulse" && loop == 0)
		{
			loop = -1;                                      // a pulse loops
		}
		if (kind == "stagger" && Written(props.Get("each"), look, "") is { } each)
		{
			parts = new List<Spec> { each };
		}
		Spec? then = props.Get("then") is { } after ? Written(after, look, "") : null;
		return new Spec(kind, spec, props, parts, then, loop);
	}

	/// <summary>Whether what it ends at stays (<c>stay = yes</c>) until another of the node's plays.</summary>
	public static bool Stays(Spec spec) => spec.Props.Get("stay")?.IsTrue == true;

	/// <summary>Whether it is played out while what it is <c>on</c> holds and back as that holds no longer (<c>back = yes</c>, <see cref="CUiHeldPlay"/>).</summary>
	public static bool GoesBack(Spec spec) => spec.Props.Get("back")?.IsTrue == true;

	/// <summary>Whether it starts the clock the materials read as <c>woken_for</c> as it begins (<c>wakes = yes</c>).</summary>
	public static bool Wakes(Spec spec) => spec.Props.Get("wakes")?.IsTrue == true;

	/// <summary>How long it plays, its <c>then</c> with it; infinity where it loops forever; for a stagger, over so many children.</summary>
	public static double Length(Spec spec, int children = 1)
	{
		double own = spec.Motion.Delay + Body(spec, children);
		if (spec.Loop < 0)
		{
			return double.PositiveInfinity;
		}
		own *= Math.Max(1, spec.Loop);
		return own + (spec.Then is null ? 0 : Length(spec.Then, children));
	}

	private static double Body(Spec spec, int children) => spec.Kind switch
	{
		"sequence" => spec.Parts.Sum(part => Length(part, children)),
		"together" => spec.Parts.Count == 0 ? 0 : spec.Parts.Max(part => Length(part, children)),
		"stagger" => Step(spec) * Math.Max(0, children - 1) + (Each(spec) is { } each ? Length(each, 1) : 0),
		_ => spec.Motion.Time,
	};

	private static double Step(Spec spec) => spec.Props.Get("step") is { Form: EUiValueForm.Number } step ? step.Number : 0;

	private static Spec? Each(Spec spec) => spec.Parts.FirstOrDefault();

	/// <summary>What it does at a time since it began, to a node or a window in its place; <paramref name="leaving"/> for a <c>leave</c>.</summary>
	/// <param name="over">What else is done to it at the moment, which this is added to.</param>
	public static CUiAnimFrame Sample(Spec spec, double seconds, CUiRect place, CUiLook look, bool leaving = false, int child = 0, int children = 1,
		CUiAnimFrame? over = null)
	{
		CUiAnimFrame frame = over ?? new CUiAnimFrame();
		if (seconds < 0 && Length(spec, children) <= 0)
		{
			seconds = 0;                                    // it takes no time, so it is over, begun a moment after the frame's clock was read or not
		}
		frame = Apply(spec, seconds, place, look, leaving, child, children, frame);
		return frame with { Ended = seconds >= Length(spec, children) - 1e-9 };
	}

	private static CUiAnimFrame Apply(Spec spec, double seconds, CUiRect place, CUiLook look, bool leaving, int child, int children, CUiAnimFrame frame)
	{
		double body = Body(spec, children);
		double one = spec.Motion.Delay + body;
		double local = seconds;
		if (spec.Loop != 0 && one > 0 && local > 0)
		{
			double count = spec.Loop < 0 ? double.PositiveInfinity : spec.Loop;
			double played = Math.Floor(local / one);
			local = played < count ? local - played * one : one;
		}
		if (spec.Then is not null && local >= one && spec.Loop >= 0)
		{
			frame = Apply(spec with { Then = null }, one, place, look, leaving, child, children, frame);
			return Apply(spec.Then, local - one, place, look, leaving, child, children, frame);
		}
		double at = local - spec.Motion.Delay;
		switch (spec.Kind)
		{
			case "sequence":
			{
				double start = 0;
				foreach (Spec part in spec.Parts)
				{
					// A part not yet begun holds where it starts, as one before its delay does - but a layer's alpha is one figure, and
					// is the last begun part's: a flash that flickers.
					if (part.Kind == "fade" && part.Props.Text("layer").Length > 0 && start > 0 && at < start)
					{
						continue;
					}
					frame = Apply(part, at - start, place, look, leaving, child, children, frame);
					start += Length(part, children);
				}
				return frame;
			}
			case "together":
				foreach (Spec part in spec.Parts)
				{
					frame = Apply(part, at, place, look, leaving, child, children, frame);
				}
				return frame;
			case "stagger":
				return Each(spec) is { } each ? Apply(each, at - Step(spec) * child, place, look, leaving, child, children, frame) : frame;
		}
		double share = spec.Motion.Time <= 0 ? (at >= 0 ? 1 : 0) : CUiEase.Apply(spec.Motion.Ease, at / spec.Motion.Time);
		double Figure(string key, double fallback) => spec.Props.Get(key) is { } value && value.Form != EUiValueForm.Word ? look.NumberOf(value) : fallback;
		string About() => spec.Props.Text("about") is { Length: > 0 } level ? level : frame.About;
		switch (spec.Kind)
		{
			case "fade":
			{
				double from = Figure("from", leaving ? 1 : 0), to = Figure("to", leaving ? 0 : 1);
				if (spec.Props.Text("layer") is { Length: > 0 } faded)
				{
					return frame with { LayerOf = faded, LayerAlpha = CUiMotion.Between(from, to, share) };
				}
				return frame with { Opacity = frame.Opacity * CUiMotion.Between(from, to, share) };
			}
			case "slide":
			case "drop":
			case "rise":
			{
				string side = spec.Kind switch { "drop" => "top", "rise" => "bottom", _ => "left" };
				(double X, double Y) away = Offset(spec.Props.Get(leaving ? "to" : "from"), side, side, place, look);
				(double X, double Y) still = Offset(spec.Props.Get(leaving ? "from" : "to"), side, "", place, look);
				(double X, double Y) start = leaving ? still : away, end = leaving ? away : still;
				return frame with
				{
					Dx = frame.Dx + CUiMotion.Between(start.X, end.X, share),
					Dy = frame.Dy + CUiMotion.Between(start.Y, end.Y, share),
				};
			}
			case "scale":
				return frame with
				{
					Scale = frame.Scale * CUiMotion.Between(Figure("from", leaving ? 1 : 0), Figure("to", leaving ? 0 : 1), share),
					About = About(),
				};
			case "shade":
				return frame with { Shade = Math.Clamp(frame.Shade + CUiMotion.Between(Figure("from", 0), Figure("to", 0), share), 0, 1) };
			case "shut":
			{
				CUiRgba line = spec.Props.Get("colour") is { } lineColour ? look.ColourOf(lineColour) : CUiRgba.White;
				CUiRgba light = spec.Props.Get("light") is { } lightColour ? look.ColourOf(lightColour) : line.TimesAlpha(0.2);
				// Shut first, and then the line drawn together, each by the animation's own ease.
				if (Math.Clamp(Figure("to_point", 0), 0, 1) is > 0 and var point && spec.Motion.Time > 0)
				{
					double gone = at / spec.Motion.Time;
					share = point >= 1 ? 1 : CUiEase.Apply(spec.Motion.Ease, gone / (1 - point));
					frame = frame with { ShutPoint = CUiEase.Apply(spec.Motion.Ease, (gone - (1 - point)) / point) };
				}
				return frame with { Shut = share, ShutLine = (Figure("width", 3), line, Figure("glow", 0), light), About = About() };
			}
			case "turn":
				return frame with { Turn = frame.Turn + CUiMotion.Between(Figure("from", 0), Figure("to", 0), share) };
			case "lean":
				return frame with { Lean = frame.Lean + CUiMotion.Between(Figure("from", 0), Figure("to", 0), share) };
			case "reveal":
				return frame with { Reveal = leaving ? 1 - share : share, RevealFrom = spec.Props.Text("from", "top"),
					RevealColour = spec.Props.Get("colour") is { } over ? look.ColourOf(over) : CUiRgba.Clear };
			case "sweep":
				return frame with { Sweep = share, SweepOf = spec.Props.Text("layer") };
			case "flash":
				return frame with
				{
					Flash = spec.Props.Get("colour") is { } colour ? look.ColourOf(colour) : CUiRgba.White,
					FlashStrength = at < 0 ? 0 : 1 - share,
				};
			case "pulse":
			{
				double period = Math.Max(spec.Motion.Time, 1e-6);
				double phase = Math.Max(0, at) / period;
				return frame with { PulseKey = spec.Props.Text("layer", "opacity"), Pulse = 0.5 - 0.5 * Math.Cos(2 * Math.PI * phase) };
			}
			default:
				return frame;
		}
	}

	/// <summary>
	/// An offset as written: a side, wholly past the place; a pair; or a figure - across for a <c>slide</c>, down for a <c>rise</c> or a
	/// <c>drop</c>, so many units, the other way below nought.
	/// </summary>
	/// <param name="along">The kind's own side, which says the way a figure goes.</param>
	/// <param name="side">Where nothing is written: that side, or none for the place itself.</param>
	private static (double X, double Y) Offset(CUiValue? value, string along, string side, CUiRect place, CUiLook look)
	{
		if (value is { Form: EUiValueForm.List, Items.Count: 2 } pair)
		{
			return (look.NumberOf(pair.Items[0]), look.NumberOf(pair.Items[1]));
		}
		if (value is { Form: EUiValueForm.Word } word)
		{
			side = word.Text;
		}
		if (value is { Form: EUiValueForm.Number or EUiValueForm.Token or EUiValueForm.Expression } figure)
		{
			double by = look.NumberOf(figure);
			return along is "left" or "right" ? (by, 0) : (0, by);
		}
		return side switch
		{
			"top" => (0, -place.H),
			"bottom" => (0, place.H),
			"left" => (-place.W, 0),
			"right" => (place.W, 0),
			_ => (0, 0),
		};
	}
}
