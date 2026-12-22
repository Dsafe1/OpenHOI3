using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Interface.Ui.Motion;

/// <summary>
/// A <c>change</c> block read for one direction (<c>docs/mechanics/uilanguage.md</c>, section 14.1): the <c>up</c>,
/// <c>down</c> or <c>same</c> block's keys laid over the change's own, a kind written under its name a part of it
/// (<c>flash = { ... }</c>, <c>together = { ... }</c>, <c>flash = @colour.x</c> a colour alone), a kind with parts played
/// together with them. Its time is its <c>time</c>, or its <c>as</c> motion's, or a quarter of a second - ours, where
/// neither is given.
/// </summary>
public sealed record CUiChangeSpec(string Kind, CUiMotionSpec Motion)
{
	public const double DefaultTime = 0.25;

	private static readonly HashSet<string> Kinds = new(StringComparer.OrdinalIgnoreCase)
		{ "none", "roll", "count", "fade", "slide", "type", "pulse", "lift", "flash", "sequence", "together" };

	public double Stagger { get; init; }

	/// <summary>A roll's side the characters start from, a slide's side the new words come from.</summary>
	public string From { get; init; } = "";

	/// <summary>A pulse's or a lift's <c>words</c> or <c>node</c>; a flash's layer.</summary>
	public string Of { get; init; } = "";

	public double Scale { get; init; } = 1.1;

	public double By { get; init; } = 2;

	/// <summary>How far a slide goes, as a share of a line or of the words' width; and whether what leaves and comes fades.</summary>
	public double Far { get; init; } = 1;

	public bool Fades { get; init; }

	/// <summary>A <c>type</c>'s letters a second, its cursor, and what ticks after the words, so many letters a second.</summary>
	public double Rate { get; init; } = 60;

	public CUiRgba Cursor { get; init; } = CUiRgba.Clear;

	public string Wait { get; init; } = "";

	public double WaitRate { get; init; } = 2.6;

	public CUiRgba Colour { get; init; } = CUiRgba.White;

	/// <summary>What a roll's new characters are lit towards as they land; clear for not at all.</summary>
	public CUiRgba Light { get; init; } = CUiRgba.Clear;

	public IReadOnlyList<CUiChangeSpec> Parts { get; init; } = Array.Empty<CUiChangeSpec>();

	/// <summary>The change as it plays for a direction.</summary>
	public static CUiChangeSpec For(CUiProps change, EUiDirection direction, CUiLook look)
	{
		string name = direction switch { EUiDirection.Up => "up", EUiDirection.Down => "down", _ => "same" };
		var keys = change.All.Where(prop => prop.Key is not ("up" or "down" or "same")).ToList();
		if (change.Get(name)?.Block is { } over)
		{
			foreach (CUiProp prop in over.All)
			{
				if (!Kinds.Contains(prop.Key))
				{
					keys.RemoveAll(key => key.Key.Equals(prop.Key, StringComparison.OrdinalIgnoreCase));
				}
				keys.Add(prop);
			}
		}
		return Read(new CUiProps(keys), "", look);
	}

	private static CUiChangeSpec Read(CUiProps props, string implied, CUiLook look)
	{
		var parts = new List<CUiChangeSpec>();
		foreach (CUiProp prop in props.All.Where(prop => Kinds.Contains(prop.Key)))
		{
			if (prop.Value.Block is { } block)
			{
				parts.Add(Read(block, prop.Key, look));
			}
			else if (prop.Key == "flash")
			{
				parts.Add(new CUiChangeSpec("flash", new CUiMotionSpec(DefaultTime, CUiEaseSpec.Linear)) { Colour = look.ColourOf(prop.Value) });
			}
		}
		string kind = props.Text("kind", implied).ToLowerInvariant();
		CUiMotionSpec basis = props.Get("as") is { } motion ? look.MotionOf(motion) : new CUiMotionSpec(DefaultTime, CUiEaseSpec.Linear);
		var spec = new CUiChangeSpec(kind.Length == 0 ? (parts.Count > 0 ? "together" : "none") : kind,
			new CUiMotionSpec(props.Get("time") is { } time ? look.NumberOf(time) : basis.Time,
				props.Get("ease") is { } ease ? CUiEaseSpec.Of(ease) : basis.Ease)
			{
				Delay = props.Get("delay") is { } delay ? look.NumberOf(delay) : basis.Delay,
			})
		{
			Stagger = props.Get("stagger") is { } stagger ? look.NumberOf(stagger) : 0,
			From = props.Text("from"),
			Of = props.Text("of"),
			Scale = props.Get("scale") is { } scale ? look.NumberOf(scale) : 1.1,
			By = props.Get("by") is { } by ? look.NumberOf(by) : 2,
			Far = kind.Equals("slide", StringComparison.OrdinalIgnoreCase) && props.Get("by") is { } far ? look.NumberOf(far) : 1,
			Fades = props.Get("fading")?.IsTrue == true,
			Rate = props.Get("rate") is { } rate ? look.NumberOf(rate) : 60,
			Cursor = props.Get("cursor") is { } cursor ? look.ColourOf(cursor) : CUiRgba.Clear,
			Wait = props.Text("wait"),
			WaitRate = props.Get("wait_rate") is { } waits ? look.NumberOf(waits) : 2.6,
			Colour = props.Get("colour") is { } colour ? look.ColourOf(colour) : CUiRgba.White,
			Light = props.Get("light") is { } light ? look.ColourOf(light) : CUiRgba.Clear,
		};
		if (spec.Kind is "sequence" or "together")
		{
			return spec with { Parts = parts };
		}
		return parts.Count == 0 ? spec : new CUiChangeSpec("together", spec.Motion) { Parts = parts.Prepend(spec).ToList() };
	}

	/// <summary>How long it plays, given how many characters a roll turns.</summary>
	public double Length(int changed) => Kind switch
	{
		"type" => Wait.Length > 0 ? double.PositiveInfinity : Motion.Delay + changed / Rate,
		"sequence" => Parts.Sum(part => part.Length(changed)),
		"together" => Parts.Count == 0 ? 0 : Parts.Max(part => part.Length(changed)),
		"none" => 0,
		"roll" => Motion.Delay + Motion.Time + Stagger * Math.Max(0, changed - 1),
		_ => Motion.Delay + Motion.Time,
	};

	/// <summary>Whether it types its words in: every one of them comes, whatever stood there.</summary>
	public bool Types => Kind == "type" || Parts.Any(part => part.Types);

	/// <summary>Its flash, the first found: what a calm node holds lit.</summary>
	public CUiChangeSpec? Flash => Kind == "flash" ? this : Parts.Select(part => part.Flash).FirstOrDefault(found => found is not null);
}
