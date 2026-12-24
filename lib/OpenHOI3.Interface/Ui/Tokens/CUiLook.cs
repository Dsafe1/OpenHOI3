using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content;
using OpenHOI3.Content.Ui;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Motion;

namespace OpenHOI3.Interface.Ui.Tokens;

/// <summary>
/// The tokens resolved for one context of each axis (<c>docs/mechanics/uilanguage.md</c>, sections 8 and 18) - what the
/// specification calls <c>CUiTokens</c> in <c>Interface/Ui</c>; <c>Content</c>'s <c>CUiTokens</c> is a block of them as
/// written. **The order of resolution, the later standing before the earlier**, for each axis in the registry's order:
/// the chain of its chosen context from the root to the context; then that axis's contexts of the chosen name given
/// inside the contexts of every earlier axis's chain, root first. For theme and density that is section 8.3's order:
/// the theme's chain, the density's top-level block, the densities given inside the themes of the chain. Nothing here
/// knows there are two axes. A <c>text</c> token is merged key by key; any other is the last given. **A token may name a
/// token**, followed once every layer is merged, so an override of the named one reaches it; a circle is reported and
/// cut. **A token no layer gives** is reported where it is used, once, and a stand-in taken that is seen: magenta for a
/// colour, 16 for a length or a text's size, the engine's shipped typeface, nought for a number, no motion.
/// </summary>
public sealed class CUiLook
{
	/// <summary>A length's stand-in for a hole (section 8.2).</summary>
	public const double MissingLength = 16;

	private readonly Dictionary<string, string> _chosen = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<(string, string), List<(CUiValue Value, CUiAxisContext From)>> _tokens = new();
	private readonly Dictionary<string, List<CUiAxisContext>> _chains = new(StringComparer.OrdinalIgnoreCase);
	private readonly HashSet<string> _reported = new(StringComparer.Ordinal);
	private readonly Action<string> _problem;

	private CUiLook(CUiSet set, List<CUiAxisContexts> axes, Action<string> problem)
	{
		Set = set;
		Axes = axes;
		_problem = problem;
	}

	public CUiSet Set { get; }

	public IReadOnlyList<CUiAxisContexts> Axes { get; }

	/// <summary>Every block of tokens laid on, in the order of resolution: what the inspector lists.</summary>
	public List<CUiAxisContext> Layers { get; } = new();

	/// <summary>
	/// The look for what the player chose on each axis, by axis name: the one a narrow canvas has by itself, else the
	/// context of that name; the default for none or a name not declared, passed over (section 18).
	/// </summary>
	public static CUiLook Resolve(CUiSet set, IReadOnlyDictionary<string, string>? chosen = null, double canvasWidth = 1920,
		Action<string>? problem = null)
	{
		var look = new CUiLook(set, CUiAxisContexts.Of(set), problem ?? CDiagnostics.Problem);
		foreach (CUiAxisContexts axis in look.Axes)
		{
			string? wanted = chosen is not null && chosen.TryGetValue(axis.Name, out string? name) ? name : null;
			string taken = axis.Take(wanted, canvasWidth);
			look._chosen[axis.Name] = taken;
			look._chains[axis.Name] = axis.Chain(taken);
		}
		for (int j = 0; j < look.Axes.Count; j++)
		{
			string axisName = look.Axes[j].Name;
			foreach (CUiAxisContext context in look._chains[axisName])
			{
				look.Lay(context);
			}
			for (int i = 0; i < j; i++)
			{
				foreach (CUiAxisContext earlier in look._chains[look.Axes[i].Name])
				{
					foreach (CUiAxisContext taken in look._chains[axisName])
					{
						if (earlier.Nested.TryGetValue(axisName, out var byName) && byName.TryGetValue(taken.Name, out CUiAxisContext? nested))
						{
							look.Lay(nested);
						}
					}
				}
			}
		}
		return look;
	}

	private void Lay(CUiAxisContext context)
	{
		Layers.Add(context);
		foreach (string group in context.Tokens.Groups)
		{
			foreach ((string name, CUiValue value, _) in context.Tokens.In(group))
			{
				var key = (group.ToLowerInvariant(), name.ToLowerInvariant());
				if (!_tokens.TryGetValue(key, out var given))
				{
					given = new List<(CUiValue, CUiAxisContext)>();
					_tokens[key] = given;
				}
				given.Add((value, context));
			}
		}
	}

	/// <summary>The files of every typeface the look names.</summary>
	public IEnumerable<string> FontFiles() => _tokens.Keys.Where(key => key.Item1 == "font").Select(key => Font(key.Item2).File)
		.Where(file => file.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase);

	/// <summary>The context taken on an axis.</summary>
	public string Chosen(string axis) => _chosen.GetValueOrDefault(axis, "");

	public string Theme => Chosen("theme");

	public string Density => Chosen("density");

	/// <summary>The chosen context's chain on an axis, its root first.</summary>
	public IReadOnlyList<CUiAxisContext> Chain(string axis) => _chains.GetValueOrDefault(axis) ?? new List<CUiAxisContext>();

	private bool? _dayFirst;

	/// <summary>Whether the theme has every date written with the day first (<c>dates</c>, section 8.2): the nearest of its chain that says.</summary>
	public bool DayFirst => _dayFirst ??= Chain("theme").Reverse().Select(context => (context.Declaration as CUiTheme)?.Props.Text("dates"))
		.FirstOrDefault(written => !string.IsNullOrEmpty(written)) == "day_first";

	/// <summary>Whether a context is chosen on an axis, a child counting as its parent (section 13.2).</summary>
	public bool Is(string axis, string name) => Chain(axis).Any(context => context.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

	/// <summary>A token as last given, its alias not followed; null where no layer gives it.</summary>
	public CUiValue? Raw(string group, string name) =>
		_tokens.TryGetValue((group.ToLowerInvariant(), name.ToLowerInvariant()), out var given) ? given[^1].Value : null;

	/// <summary>Where the token's value came from, for the inspector: <c>theme black_ice</c>; null where nowhere.</summary>
	public string? Source(string group, string name) =>
		_tokens.TryGetValue((group.ToLowerInvariant(), name.ToLowerInvariant()), out var given) ? given[^1].From.Label : null;

	public bool Has(string group, string name) => Raw(group, name) is not null;

	/// <summary>
	/// A token's value with every alias followed, and the group it was found in; null where it is given nowhere or closes a
	/// circle, each reported once.
	/// </summary>
	public CUiValue? Value(string group, string name) => Follow(group, name, out _);

	private CUiValue? Follow(string group, string name, out string foundGroup)
	{
		var path = new List<string>();
		foundGroup = group;
		while (true)
		{
			string here = $"@{group}.{name}";
			if (path.Contains(here, StringComparer.OrdinalIgnoreCase))
			{
				path.Add(here);
				Report($"circle:{path[0]}", $"the tokens {string.Join(" -> ", path)} make a circle; it is cut and a stand-in drawn");
				return null;
			}
			path.Add(here);
			CUiValue? value = Raw(group, name);
			if (value is null)
			{
				Report($"missing:{here}", path.Count == 1
					? $"no theme or density of the look gives the token {here}; a stand-in is drawn"
					: $"the token {path[0]} names {here}, which no theme or density of the look gives; a stand-in is drawn");
				return null;
			}
			if (value.Form != EUiValueForm.Token || value.Token is null)
			{
				foundGroup = group;
				return value;
			}
			group = value.Token.Group;
			name = value.Token.Name;
		}
	}

	public CUiRgba Colour(string name)
	{
		CUiValue? value = Follow("colour", name, out _);
		return value is null ? CUiRgba.Magenta : ColourOf(value);
	}

	/// <summary>A <c>size</c> token, in canvas units; 16 for a hole.</summary>
	public double Size(string name)
	{
		CUiValue? value = Follow("size", name, out _);
		return value is null ? MissingLength : NumberOf(value);
	}

	/// <summary>A <c>number</c> token; the fallback where none is given, and then nothing is reported.</summary>
	public double Number(string name, double fallback)
	{
		return Has("number", name) ? Number(name) : fallback;
	}

	/// <summary>A <c>number</c> token; nought for a hole.</summary>
	public double Number(string name)
	{
		CUiValue? value = Follow("number", name, out _);
		return value is null ? 0 : NumberOf(value);
	}

	public CUiFontToken Font(string name)
	{
		CUiValue? value = Follow("font", name, out _);
		if (value?.Block is not { } block)
		{
			return CUiFontToken.Shipped;
		}
		return new CUiFontToken(name, block.Text("file"), block.Text("gui"));
	}

	public CUiMotionSpec Motion(string name)
	{
		CUiValue? value = Follow("motion", name, out _);
		return value is null ? CUiMotionSpec.Instant : MotionOf(value);
	}

	public string Sound(string name)
	{
		CUiValue? value = Follow("sound", name, out _);
		return value?.Text ?? "";
	}

	/// <summary>
	/// A <c>text</c> token, merged key by key over every layer that gives it (section 8.3) - compact may change
	/// <c>body</c>'s size and keep its typeface. Its keys as written; a token among them followed where it is used.
	/// </summary>
	public IReadOnlyDictionary<string, CUiValue> Text(string name)
	{
		var merged = new Dictionary<string, CUiValue>(StringComparer.OrdinalIgnoreCase);
		if (!_tokens.TryGetValue(("text", name.ToLowerInvariant()), out var given))
		{
			Report($"missing:@text.{name}", $"no theme or density of the look gives the token @text.{name}; a stand-in is drawn");
			return merged;
		}
		foreach ((CUiValue value, _) in given)
		{
			foreach (CUiProp prop in value.Block?.All ?? CUiProps.Empty.All)
			{
				merged[prop.Key] = prop.Value;
			}
		}
		return merged;
	}

	/// <summary>A ramp by its name, from the chosen theme's chain, nearest the chosen theme first (section 13.3).</summary>
	public CUiRamp? Ramp(string name)
	{
		foreach (CUiAxisContext context in Chain("theme").Reverse())
		{
			if (context.Declaration is CUiTheme theme
				&& theme.Ramps.FirstOrDefault(ramp => ramp.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) is { } ramp)
			{
				return ramp;
			}
		}
		Report($"ramp:{name}", $"no theme of the look gives the ramp {name}; its colour is magenta");
		return null;
	}

	/// <summary>A colour as written: its own figures, a token, an expression, or three or four whole numbers.</summary>
	public CUiRgba ColourOf(CUiValue value, CUiEvalScope? scope = null)
	{
		switch (value.Form)
		{
			case EUiValueForm.Colour:
				return CUiRgba.From(value.Colour);
			case EUiValueForm.Token when value.Token is { } token:
				if (token.Group == "colour")
				{
					return Colour(token.Name);
				}
				Report($"group:{token}", $"{token} is a {token.Group} token where a colour is wanted; magenta is drawn");
				return CUiRgba.Magenta;
			case EUiValueForm.Expression when value.Expression is { } expr:
				return CUiExprEval.Colour(expr, this, scope);
			case EUiValueForm.List when value.Items.Count is 3 or 4:
				return new CUiRgba(value.Items[0].Number / 255, value.Items[1].Number / 255, value.Items[2].Number / 255,
					value.Items.Count == 4 ? value.Items[3].Number / 255 : 1);
			case EUiValueForm.Text or EUiValueForm.Word when CUiColour.TryParseHex(value.Text, out CUiColour hex):
				return CUiRgba.From(hex);
			default:
				Report($"colourof:{value}", $"`{value}` is no colour; magenta is drawn");
				return CUiRgba.Magenta;
		}
	}

	/// <summary>A figure as written: itself, a <c>number</c> or <c>size</c> token, an expression, a share of the scope's base.</summary>
	public double NumberOf(CUiValue value, CUiEvalScope? scope = null)
	{
		switch (value.Form)
		{
			case EUiValueForm.Number:
			case EUiValueForm.Bool:
				return value.Number;
			case EUiValueForm.Percent:
				return value.Number / 100 * (scope?.PercentBase ?? 0);
			case EUiValueForm.Token when value.Token is { } token:
				return token.Group switch
				{
					"size" => Size(token.Name),
					"number" => Number(token.Name),
					_ => NotAFigure(value),
				};
			case EUiValueForm.Expression when value.Expression is { } expr:
				return CUiExprEval.Number(expr, this, scope);
			default:
				return NotAFigure(value);
		}
	}

	/// <summary>
	/// A figure the look alone says, whatever the canvas, the parent or the game holds: a number, a <c>number</c> or <c>size</c>
	/// token, or an expression of nothing else - a row's height before the row is laid out. Null for any other.
	/// </summary>
	public double? SettledNumberOf(CUiValue value) => value.Form switch
	{
		EUiValueForm.Number or EUiValueForm.Token => NumberOf(value),
		EUiValueForm.Expression when value.Expression is { } expr && IsSettled(expr) => NumberOf(value),
		_ => null,
	};

	private static bool IsSettled(CUiExpr expr) =>
		expr.Kind is not (EUiExprKind.Percent or EUiExprKind.Colour or EUiExprKind.Anchor or EUiExprKind.Param) && expr.Operands.All(IsSettled);

	private double NotAFigure(CUiValue value)
	{
		Report($"figure:{value}", $"`{value}` is no figure; nought is taken");
		return 0;
	}

	/// <summary>
	/// A length as layout takes it: <c>fill</c>, <c>fit</c>, a share, or a figure - an expression that holds a share or
	/// measures from <c>parent</c> kept to be worked out from the parent's inner size, with <paramref name="anchors"/>.
	/// </summary>
	public CUiLength LengthOf(CUiValue value, IUiAnchors? anchors = null)
	{
		switch (value.Form)
		{
			case EUiValueForm.Fill:
				return CUiLength.Fill;
			case EUiValueForm.Fit:
				return CUiLength.Fit;
			case EUiValueForm.Percent:
				return CUiLength.Percent(value.Number);
			case EUiValueForm.Expression when value.Expression is { } among && Beside(among):
				return CUiLength.Computed(inner => CUiExprEval.Number(among, this, new CUiEvalScope(inner, anchors))) with { Beside = true };
			case EUiValueForm.Expression when value.Expression is { } expr && FromParent(expr):
				return CUiLength.Computed(inner => CUiExprEval.Number(expr, this, new CUiEvalScope(inner, anchors)));
			default:
				return CUiLength.Units(NumberOf(value, new CUiEvalScope(0, anchors)));
		}
	}

	/// <summary>Whether a length is measured from a child of the same <c>free</c> (<c>sibling:first.bottom</c>).</summary>
	public static bool IsBeside(CUiValue value) => value is { Form: EUiValueForm.Expression, Expression: { } expr } && Beside(expr);

	private static bool Beside(CUiExpr expr) =>
		(expr.Kind == EUiExprKind.Anchor && expr.Name.StartsWith(SiblingPrefix, StringComparison.OrdinalIgnoreCase)) || expr.Operands.Any(Beside);

	/// <summary>How an anchor that is a child of the same <c>free</c> is written, before its name.</summary>
	public const string SiblingPrefix = "sibling:";

	private static bool FromParent(CUiExpr expr) =>
		expr.Kind == EUiExprKind.Percent || (expr.Kind == EUiExprKind.Anchor && expr.Name.Equals("parent", StringComparison.OrdinalIgnoreCase))
		|| expr.Operands.Any(FromParent);

	/// <summary>A motion as written: a token, or a block of a time, an ease and a delay, or an approach.</summary>
	public CUiMotionSpec MotionOf(CUiValue value)
	{
		if (value.Form == EUiValueForm.Token && value.Token is { Group: "motion" } token)
		{
			return Motion(token.Name);
		}
		if (value.Block is not { } block)
		{
			return CUiMotionSpec.Instant;
		}
		double? approach = block.Get("approach") is { } rate ? NumberOf(rate) : null;
		bool spring = block.Has("spring");
		return new CUiMotionSpec(block.Get("time") is { } time ? NumberOf(time) : 0, CUiEaseSpec.Of(block.Get("ease")))
		{
			Delay = block.Get("delay") is { } delay ? NumberOf(delay) : 0,
			Approach = spring ? approach ?? 12 : approach,
			Spring = spring,
		};
	}

	/// <summary>A sound as written: a token's, or the name itself.</summary>
	public string SoundOf(CUiValue value) =>
		value.Form == EUiValueForm.Token && value.Token is { Group: "sound" } token ? Sound(token.Name) : value.Text;

	/// <summary>A problem of the look's, reported once for its key.</summary>
	public void Report(string key, string message)
	{
		if (_reported.Add(key))
		{
			_problem(message);
		}
	}
}
