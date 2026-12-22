using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Interface.Ui.Motion;

/// <summary>
/// A text or a figure showing that it changed (<c>docs/mechanics/uilanguage.md</c>, section 14.1). Its screen writes the
/// element as ever; where what is written differs from what it held, the element hands both texts here, and what is drawn
/// at each moment is <see cref="Frame"/>, a pure function of what was written, when, and the clock on the wall:
/// <list type="bullet">
/// <item>**The new value always wins, at once**: <see cref="Text"/> is the newest, whatever is still playing.</item>
/// <item>**A change during a change restarts from what is on screen**: a roll keeps the characters already landed and
/// rolls the rest to the newest; a count goes on from the figure showing; a flash is lit again, not stacked.</item>
/// <item>**<c>calm</c>** (half a second where not given): a node whose changes come closer together than that shows each
/// at once, its direction's flash held lit, until it has stood unchanged for <c>calm</c>, when the flash is let go;
/// <c>calm = 0</c> plays every change.</item>
/// <item>**Nothing is queued**; **the first value, and one written while hidden or coming in, is shown at once**.</item>
/// </list>
/// The kinds: <c>roll</c> (each changed character turns as a counter's wheel, <c>stagger</c> apart, <c>from</c> the right
/// or the left, the texts set against each other from their ends), <c>count</c> (the number runs through the figures
/// between, written in the new text's form, ending on the screen's text to the character), <c>fade</c>, <c>slide</c>,
/// <c>pulse</c> (grown by <c>scale</c> and settled), <c>lift</c> (raised by <c>by</c> and settled), <c>flash</c> (lit at
/// once and let go), <c>sequence</c>, <c>together</c>.
/// </summary>
public sealed class CUiValueChange
{
	public const double DefaultCalm = 0.5;

	private readonly CUiProps? _change;
	private readonly CUiLook _look;
	private readonly Dictionary<EUiDirection, CUiChangeSpec> _specs = new();
	private bool _has;
	private string _to = "";
	private List<CUiTextUnit> _fromUnits = new();
	private string _from = "";
	private double _start = double.NegativeInfinity;
	private double _last = double.NegativeInfinity;
	private bool _calm;

	public CUiValueChange(CUiProps? change, CUiLook look)
	{
		_change = change;
		_look = look;
		Calm = change?.Get("calm") is { } calm ? look.NumberOf(calm) : DefaultCalm;
		Number = change?.Get("number") is { } number ? (int)look.NumberOf(number) : 1;
	}

	public double Calm { get; }

	/// <summary>Which figure of the text directs the change, from one.</summary>
	public int Number { get; }

	/// <summary>The newest value, which anything reading the element sees.</summary>
	public string Text => _to;

	public EUiDirection Direction { get; private set; }

	private CUiChangeSpec Spec(EUiDirection direction)
	{
		if (!_specs.TryGetValue(direction, out CUiChangeSpec? spec))
		{
			spec = _change is null ? new CUiChangeSpec("none", CUiMotionSpec.Instant) : CUiChangeSpec.For(_change, direction, _look);
			_specs[direction] = spec;
		}
		return spec;
	}

	/// <summary>What the screen wrote, at a time; <paramref name="atOnce"/> where the window is hidden or coming in.</summary>
	public void Write(string text, double now, bool atOnce = false)
	{
		if (_has && text == _to)
		{
			return;
		}
		if (!_has || atOnce || _change is null)
		{
			_has = true;
			_to = _from = text;
			_fromUnits = CUiValueText.Split(text);
			_start = double.NegativeInfinity;
			_calm = false;
			_last = now;
			return;
		}
		Direction = CUiValueText.Direction(_to, text, Number);
		if (Calm > 0 && now - _last < Calm)
		{
			_calm = true;
			_from = _to = text;
			_fromUnits = CUiValueText.Split(text);
			_last = now;
			return;
		}
		string onScreen = OnScreen(now);
		_calm = false;
		_from = onScreen;
		_fromUnits = CUiValueText.Split(onScreen);
		_to = text;
		_start = now;
		_last = now;
	}

	/// <summary>The text on screen now, for a change that restarts from it.</summary>
	private string OnScreen(double now)
	{
		CUiChangeFrame frame = Frame(now);
		if (frame.Ended)
		{
			return _to;
		}
		if (frame.Roll is { } roll)
		{
			return CUiValueText.Join(roll.Select(cell => cell.Turned >= 0.5 ? cell.New : cell.Old).Where(unit => unit.Text.Length > 0).ToList());
		}
		return frame.Shown;
	}

	/// <summary>What is drawn at a time.</summary>
	public CUiChangeFrame Frame(double now)
	{
		if (_calm)
		{
			CUiChangeSpec? flash = Spec(Direction).Flash;
			if (flash is null)
			{
				return new CUiChangeFrame(_to) { Ended = now - _last >= Calm, Direction = Direction };
			}
			double released = now - _last - Calm;
			double strength = released < 0 ? 1 : 1 - CUiMotion.Share(flash.Motion with { Delay = 0 }, released);
			return new CUiChangeFrame(_to)
			{
				Flash = flash.Colour, FlashStrength = Math.Max(0, strength), FlashOf = flash.Of, Direction = Direction,
				Ended = released >= flash.Motion.Time,
			};
		}
		if (double.IsNegativeInfinity(_start))
		{
			return new CUiChangeFrame(_to) { Ended = true };
		}
		CUiChangeSpec spec = Spec(Direction);
		List<CUiTextUnit> toUnits = CUiValueText.Split(_to);
		List<CUiRollChar> cells = Cells(_fromUnits, toUnits);
		int changed = cells.Count(cell => cell.Changed);
		double seconds = now - _start;
		var frame = new CUiChangeFrame(_to) { Direction = Direction };
		frame = Apply(spec, seconds, frame, cells, toUnits);
		return frame with { Ended = seconds >= spec.Length(changed) - 1e-9 };
	}

	/// <summary>The old and new characters set against each other from their ends, as a counter's wheels are.</summary>
	private static List<CUiRollChar> Cells(List<CUiTextUnit> old, List<CUiTextUnit> @new)
	{
		int count = Math.Max(old.Count, @new.Count);
		var cells = new CUiRollChar[count];
		for (int k = 0; k < count; k++)
		{
			CUiTextUnit o = k < old.Count ? old[old.Count - 1 - k] : default;
			CUiTextUnit n = k < @new.Count ? @new[@new.Count - 1 - k] : default;
			o = o.Text is null ? new CUiTextUnit("", '\0') : o;
			n = n.Text is null ? new CUiTextUnit("", '\0') : n;
			cells[count - 1 - k] = new CUiRollChar(n, o, 0, n != o);
		}
		return cells.ToList();
	}

	private CUiChangeFrame Apply(CUiChangeSpec spec, double seconds, CUiChangeFrame frame, List<CUiRollChar> cells, List<CUiTextUnit> toUnits)
	{
		int changed = cells.Count(cell => cell.Changed);
		switch (spec.Kind)
		{
			case "sequence":
			{
				double start = 0;
				foreach (CUiChangeSpec part in spec.Parts)
				{
					if (seconds >= start)
					{
						frame = Apply(part, seconds - start, frame, cells, toUnits);
					}
					start += part.Length(changed);
				}
				return frame;
			}
			case "together":
				foreach (CUiChangeSpec part in spec.Parts)
				{
					frame = Apply(part, seconds, frame, cells, toUnits);
				}
				return frame;
		}
		double at = seconds - spec.Motion.Delay;
		double share = spec.Motion.Time <= 0 ? (at >= 0 ? 1 : 0) : CUiEase.Apply(spec.Motion.Ease, at / spec.Motion.Time);
		double bell = Math.Sin(Math.PI * Math.Clamp(spec.Motion.Time <= 0 ? 1 : at / spec.Motion.Time, 0, 1));
		switch (spec.Kind)
		{
			case "roll":
			{
				bool fromLeft = spec.From == "left";
				var order = Enumerable.Range(0, cells.Count).Where(i => cells[i].Changed).ToList();
				if (!fromLeft)
				{
					order.Reverse();
				}
				var rolled = cells.ToList();
				for (int k = 0; k < order.Count; k++)
				{
					int i = order[k];
					double local = at - spec.Stagger * k;
					double turned = spec.Motion.Time <= 0 ? (local >= 0 ? 1 : 0) : CUiEase.Apply(spec.Motion.Ease, local / spec.Motion.Time);
					rolled[i] = rolled[i] with { Turned = local < 0 ? 0 : turned };
				}
				return frame with { Roll = rolled, RollLight = spec.Light };
			}
			case "count":
			{
				CUiFigure? before = CUiValueText.Figure(_fromUnits, Number), after = CUiValueText.Figure(toUnits, Number);
				if (before is null || after is null || share >= 1)
				{
					return frame with { Shown = _to };
				}
				double value = CUiMotion.Between(before.Value, after.Value, Math.Max(0, share));
				return frame with { Shown = CUiValueText.WriteLike(value, toUnits, after) };
			}
			case "fade":
				return frame with { Leaving = _from, LeavingAlpha = 1 - Math.Clamp(share, 0, 1), ShownAlpha = Math.Clamp(share, 0, 1) };
			case "slide":
			{
				(double X, double Y) side = spec.From switch
				{
					"left" => (-1, 0),
					"right" => (1, 0),
					"bottom" => (0, 1),
					_ => (0, -1),
				};
				double p = Math.Clamp(share, 0, 1);
				return frame with
				{
					Leaving = _from, LeavingAlpha = 1,
					LeavingOffset = (-side.X * p, -side.Y * p),
					ShownOffset = (side.X * (1 - p), side.Y * (1 - p)),
				};
			}
			case "pulse":
				return frame with { Scale = 1 + (spec.Scale - 1) * bell, ScaleOf = spec.Of.Length > 0 ? spec.Of : "words" };
			case "lift":
				return frame with { Lift = spec.By * bell, ScaleOf = spec.Of.Length > 0 ? spec.Of : "node" };
			case "flash":
				return frame with
				{
					Flash = spec.Colour, FlashOf = spec.Of,
					FlashStrength = at < 0 ? frame.FlashStrength : 1 - Math.Clamp(share, 0, 1),
				};
			default:
				return frame;
		}
	}
}
