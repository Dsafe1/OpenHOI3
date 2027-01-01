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
	/// context of that name; the default for none or a name not declared, passed over (section 18). While a nation is played,
	/// the theme the one taken has for it stands in its place (<see cref="CUiTheme.ByNation"/>, section 8.2).
	/// </summary>
	/// <param name="nation">The tag of who plays; empty where nobody does, in the front end.</param>
	/// <param name="still">Whether the player wants nothing to move (<see cref="Still"/>).</param>
	/// <param name="scale">How many of the screen's pixels a unit is: a density may be only for a scale at which its small words can be read (section 8.3).</param>
	public static CUiLook Resolve(CUiSet set, IReadOnlyDictionary<string, string>? chosen = null, double canvasWidth = 1920,
		Action<string>? problem = null, string nation = "", bool still = false, double scale = 1)
	{
		var look = new CUiLook(set, CUiAxisContexts.Of(set), problem ?? CDiagnostics.Problem) { Still = still };
		look._plain = look;
		foreach (CUiAxisContexts axis in look.Axes)
		{
			string? wanted = chosen is not null && chosen.TryGetValue(axis.Name, out string? name) ? name : null;
			string taken = axis.Take(wanted, canvasWidth, context => look.Given(axis.Name, context, density => density.Below?.Number));
			if (nation.Length > 0 && axis.Contexts.GetValueOrDefault(taken)?.Declaration is CUiTheme theme
				&& theme.ByNation.TryGetValue(nation, out string? theirs) && axis.Contexts.ContainsKey(theirs))
			{
				taken = theirs;
			}
			if (taken != axis.Default && look.LeastScale(axis.Name, taken) > scale + 1e-6)
			{
				taken = axis.Default;
			}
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

	/// <summary>Whether another density would be had at one scale than at another: some density's least lies between them.</summary>
	public bool TurnsAt(double before, double now) => Set.Themes.Values.SelectMany(theme => theme.Densities).Concat(Set.Densities.Values)
		.Any(density => density.LeastScale > 0 && density.LeastScale > before + 1e-6 != density.LeastScale > now + 1e-6);

	/// <summary>The least scale a context is for: its own, or the one the nearest theme that has it inside gives it.</summary>
	private double LeastScale(string axisName, string context) =>
		Given(axisName, context, density => density.LeastScale > 0 ? density.LeastScale : null) ?? 0;

	/// <summary>What a density says of when it is had: as the nearest theme taken that has it inside says it, else as its own block does.</summary>
	private double? Given(string axisName, string context, Func<CUiDensity, double?> says)
	{
		foreach (CUiAxisContext earlier in _chains.Values.SelectMany(chain => chain.Reverse<CUiAxisContext>()))
		{
			if (earlier.Nested.TryGetValue(axisName, out var byName) && byName.TryGetValue(context, out CUiAxisContext? nested)
				&& nested.Declaration is CUiDensity within && says(within) is { } given)
			{
				return given;
			}
		}
		return Axes.FirstOrDefault(axis => axis.Name == axisName)?.Contexts.GetValueOrDefault(context)?.Declaration is CUiDensity own ? says(own) : null;
	}

	/// <summary>The look the grounds of this one are laid over: itself, but for a ground's.</summary>
	private CUiLook _plain = null!;

	private Dictionary<string, CUiLook>? _grounds;
	private bool? _hasGrounds;

	/// <summary>
	/// Whether nothing moves under it: the player's <c>interface_animation_speed = 0</c> (section 14.2). The one switch every declared
	/// motion asks - a time is nought, an animation is at its end as it begins (<see cref="CUiAnimationPlay.Stilled"/>), one
	/// without an end is not played, and a value stands as it is written.
	/// </summary>
	public bool Still { get; private init; }

	/// <summary>The ground this look is of; empty for the theme's own.</summary>
	public string Ground { get; private init; } = "";

	/// <summary>Whether the theme has any ground: with none, nothing asks what stands on what.</summary>
	public bool HasGrounds => _hasGrounds ??= Chain("theme").Any(context => context.Declaration is CUiTheme { Grounds.Count: > 0 });

	/// <summary>
	/// The look on a ground of the theme's (section 8.6): its tokens laid over this look's, the root theme's first, every alias
	/// followed anew, so that a token that names <c>rest</c> has the ground's. This look for no ground, the theme's own for <c>none</c>.
	/// </summary>
	public CUiLook On(string ground)
	{
		if (ground.Length == 0 || ground.Equals(Ground, StringComparison.OrdinalIgnoreCase))
		{
			return this;
		}
		if (!ReferenceEquals(_plain, this))
		{
			return ground == CUiGround.None ? _plain : _plain.On(ground);
		}
		if (ground == CUiGround.None)
		{
			return this;
		}
		_grounds ??= new Dictionary<string, CUiLook>(StringComparer.OrdinalIgnoreCase);
		return _grounds.TryGetValue(ground, out CUiLook? known) ? known : _grounds[ground] = Laid(ground);
	}

	/// <summary>The look of a ground laid for the first time; this one where the theme has none of the name.</summary>
	private CUiLook Laid(string ground)
	{
		List<CUiGround> laid = Chain("theme").Select(context => context.Declaration).OfType<CUiTheme>().SelectMany(theme => theme.Grounds)
			.Where(own => own.Name.Equals(ground, StringComparison.OrdinalIgnoreCase)).ToList();
		if (laid.Count == 0)
		{
			// A window may name one some other theme has: this one's plate there is as the rest of it.
			return this;
		}
		var look = new CUiLook(Set, Axes.ToList(), _problem) { Ground = ground, _plain = this, Still = Still };
		foreach ((string axis, string taken) in _chosen)
		{
			look._chosen[axis] = taken;
			look._chains[axis] = _chains[axis];
		}
		foreach (((string, string) key, List<(CUiValue, CUiAxisContext)> given) in _tokens)
		{
			look._tokens[key] = new List<(CUiValue, CUiAxisContext)>(given);
		}
		look.Layers.AddRange(Layers);
		foreach (CUiGround own in laid)
		{
			look.Lay(new CUiAxisContext("ground", own.Name, own.Tokens, own));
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

	/// <summary>The theme chosen and those it inherits from, nearest first.</summary>
	public IEnumerable<string> Themes => Chain("theme").Reverse().Select(context => context.Name);

	/// <summary>The pictures the theme and those it descends from have read while a game loads (<c>prepare</c>, section 8.2).</summary>
	public IEnumerable<string> Prepared => Chain("theme").Select(context => context.Declaration).OfType<CUiTheme>().SelectMany(theme => theme.Prepare);

	/// <summary>The chosen context's chain on an axis, its root first.</summary>
	public IReadOnlyList<CUiAxisContext> Chain(string axis) => _chains.GetValueOrDefault(axis) ?? new List<CUiAxisContext>();

	private bool? _dayFirst;

	/// <summary>Whether the theme has every date written with the day first (<c>dates</c>, section 8.2): the nearest of its chain that says.</summary>
	public bool DayFirst => _dayFirst ??= Chain("theme").Reverse().Select(context => (context.Declaration as CUiTheme)?.Props.Text("dates"))
		.FirstOrDefault(written => !string.IsNullOrEmpty(written)) == "day_first";

	private bool? _manpowerAsWritten;

	/// <summary>Whether the theme keeps the original's figures of manpower outside the top bar (<c>manpower</c>, section 8.2): the nearest of its chain that says.</summary>
	public bool ManpowerAsWritten => _manpowerAsWritten ??= Chain("theme").Reverse().Select(context => (context.Declaration as CUiTheme)?.Props.Text("manpower"))
		.FirstOrDefault(written => !string.IsNullOrEmpty(written)) == "as_written";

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

	// What a token comes to is asked in every frame a face eases or a figure rolls over, and a look is as it was resolved.
	private readonly Dictionary<string, CUiRgba> _colours = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, double> _sizes = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, double> _numbers = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<char, CUiRgba?> _codes = new();
	private readonly Dictionary<char, double> _codeLines = new();

	public CUiRgba Colour(string name)
	{
		if (!_colours.TryGetValue(name, out CUiRgba colour))
		{
			CUiValue? value = Follow("colour", name, out _);
			_colours[name] = colour = value is null ? CUiRgba.Magenta : ColourOf(value);
		}
		return colour;
	}

	/// <summary>How thick a line the theme rules under a figure in a letter's colour, <c>number.code_line_X</c>; nought for none.</summary>
	public double CodeLine(char letter)
	{
		if (!_codeLines.TryGetValue(letter, out double thick))
		{
			_codeLines[letter] = thick = Number("code_line_" + letter, 0);
		}
		return thick;
	}

	/// <summary>The colour the theme gives a colour escape's letter, <c>colour.code_X</c>; null where it gives it none.</summary>
	public CUiRgba? Code(char letter)
	{
		if (!_codes.TryGetValue(letter, out CUiRgba? colour))
		{
			string token = "code_" + letter;
			_codes[letter] = colour = Has("colour", token) ? Colour(token) : null;
		}
		return colour;
	}

	/// <summary>A <c>size</c> token, in canvas units; 16 for a hole.</summary>
	public double Size(string name)
	{
		if (!_sizes.TryGetValue(name, out double size))
		{
			CUiValue? value = Follow("size", name, out _);
			_sizes[name] = size = value is null ? MissingLength : NumberOf(value);
		}
		return size;
	}

	/// <summary>A <c>number</c> token; the fallback where none is given, and then nothing is reported.</summary>
	public double Number(string name, double fallback)
	{
		return Has("number", name) ? Number(name) : fallback;
	}

	/// <summary>A <c>number</c> token; nought for a hole.</summary>
	public double Number(string name)
	{
		if (!_numbers.TryGetValue(name, out double number))
		{
			CUiValue? value = Follow("number", name, out _);
			_numbers[name] = number = value is null ? 0 : NumberOf(value);
		}
		return number;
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

	private readonly Dictionary<string, CUiMaterial?> _materials = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>
	/// A material of a name: the chosen theme's, nearest it first along its chain, before the top level's (section 8.2). **One
	/// that names no shader is the next of its name behind it with its own parameters and fallback over that one's**, as far
	/// as the one that names the shader - the engine's own of that name where none does. Null where no file declares it.
	/// </summary>
	public CUiMaterial? Material(string name)
	{
		if (_materials.TryGetValue(name, out CUiMaterial? known))
		{
			return known;
		}
		var behind = Chain("theme").Reverse().Select(context => context.Declaration).OfType<CUiTheme>().SelectMany(theme => theme.Materials)
			.Where(material => material.Name.Equals(name, StringComparison.OrdinalIgnoreCase)).ToList();
		if (Set.Materials.TryGetValue(name, out CUiMaterial? top))
		{
			behind.Add(top);
		}
		int last = behind.FindIndex(material => material.Shader.Length > 0);
		behind = last >= 0 ? behind.Take(last + 1).ToList() : behind;
		return _materials[name] = behind.Count <= 1 ? behind.FirstOrDefault() : Joined(behind);
	}

	/// <summary>Materials of one name as one, the nearest's keys first, their parameters by their names.</summary>
	private static CUiMaterial Joined(List<CUiMaterial> behind)
	{
		var keys = new List<CUiProp>();
		var parameters = new List<CUiProp>();
		foreach (CUiMaterial material in behind)
		{
			keys.AddRange(material.Props.All.Where(prop => prop.Key != "params" && keys.All(known => known.Key != prop.Key)));
			parameters.AddRange(material.Parameters.All.Where(prop => parameters.All(known => !known.Key.Equals(prop.Key, StringComparison.OrdinalIgnoreCase))));
		}
		keys.Add(new CUiProp("params", new CUiValue { Form = EUiValueForm.Block, Block = new CUiProps(parameters) }, behind[0].Line));
		return new CUiMaterial(behind[0].Name, new CUiProps(keys), behind[0].File, behind[0].Line, behind[0].Layer);
	}

	/// <summary>A named effect, the chosen theme's before the top level's.</summary>
	public CUiEffect? Effect(string name) => Own(name, theme => theme.Effects) ?? Set.Effects.GetValueOrDefault(name);

	/// <summary>A named animation, the chosen theme's before the top level's.</summary>
	public CUiAnimation? Animation(string name) => Own(name, theme => theme.Animations) ?? Set.Animations.GetValueOrDefault(name);

	private T? Own<T>(string name, Func<CUiTheme, IReadOnlyList<T>> declared) where T : CUiDeclaration
	{
		foreach (CUiAxisContext context in Chain("theme").Reverse())
		{
			if (context.Declaration is CUiTheme theme
				&& declared(theme).FirstOrDefault(declaration => declaration.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) is { } found)
			{
				return found;
			}
		}
		return null;
	}

	/// <summary>The sprite or the file drawn where the windows name one: what the theme has in its place, or itself.</summary>
	public string Picture(string name) => name.Length > 0 ? InPlace(ref _pictures, theme => theme.Pictures).GetValueOrDefault(name, name) : name;

	/// <summary>The sound played where one is named: what the theme has in its place, or itself.</summary>
	public string Heard(string name) => name.Length > 0 ? InPlace(ref _sounds, theme => theme.Sounds).GetValueOrDefault(name, name) : name;

	/// <summary>The mouse cursors the theme names, or its nearest parent that names any; empty for the mod's own (<c>docs/mechanics/cursors.md</c>, section 5).</summary>
	public string Cursors => Chain("theme").Select(context => context.Declaration).OfType<CUiTheme>().LastOrDefault(theme => theme.Cursors.Length > 0)?.Cursors ?? "";

	private Dictionary<string, string>? _pictures, _sounds;

	private Dictionary<string, string> InPlace(ref Dictionary<string, string>? kept, Func<CUiTheme, IReadOnlyDictionary<string, string>> given)
	{
		if (kept is null)
		{
			kept = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			foreach (CUiTheme theme in Chain("theme").Select(context => context.Declaration).OfType<CUiTheme>())
			{
				foreach ((string name, string file) in given(theme))
				{
					kept[name] = file;
				}
			}
		}
		return kept;
	}

	private bool? _themesCodes;

	/// <summary>
	/// Whether a text that keeps the original's colour escapes has each letter in the theme's colour instead (a theme's
	/// <c>codes</c>, section 8.2): for one whose ground the original's yellow cannot be read on. The nearest of its chain that says.
	/// </summary>
	public bool ThemesCodes => _themesCodes ??= Chain("theme").Reverse().Select(context => (context.Declaration as CUiTheme)?.Props.Text("codes"))
		.FirstOrDefault(written => !string.IsNullOrEmpty(written)) == "theme";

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

	/// <summary>
	/// The height a window's declaration gives it as a figure of the look alone (<see cref="SettledNumberOf"/>): a row's, before it is laid
	/// out. The declaration is this look's own, asked for by name: a theme may have the window whole for itself (section 8.4), and one theme's
	/// `23 * @size.u` in the figures of another, which has no `u`, made a row out of sight 368 high as the theme was switched. Null for a
	/// window that has a place of its own, or whose height hangs on more than the look.
	/// </summary>
	public double? OwnHeightOf(string window, string? within) => Set.FindWindow(window, within, Themes) is { } declared ? OwnHeightOf(declared) : null;

	/// <summary>The same of a declaration at hand: a marker's, which no theme has for itself.</summary>
	public double? OwnHeightOf(CUiWindow declared) => declared.Props.Get("place") is null && declared.Props.Get("height") is { } height
		&& !declared.Props.Every("when").Any(when => when.Block?.Has("height") == true) ? SettledNumberOf(height) : null;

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

	private double? _pace;

	/// <summary>How long every motion takes beside what is written of it: the theme's <c>number.motion_pace</c>, one where it gives none.</summary>
	public double Pace => _pace ??= Still ? 0 : Has("number", "motion_pace") ? Math.Max(0, Number("motion_pace")) : 1;

	/// <summary>A time of a motion's or its delay as it is had: what is written, at the theme's <see cref="Pace"/>.</summary>
	public double Seconds(CUiValue written) => NumberOf(written) * Pace;

	/// <summary>A motion as written: a token, or a block of a time, an ease and a delay, or an approach.</summary>
	public CUiMotionSpec MotionOf(CUiValue value)
	{
		if (Still)
		{
			return CUiMotionSpec.Instant;
		}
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
		return new CUiMotionSpec(block.Get("time") is { } time ? Seconds(time) : 0, CUiEaseSpec.Of(block.Get("ease")))
		{
			Delay = block.Get("delay") is { } delay ? Seconds(delay) : 0,
			Approach = spring ? approach ?? 12 : approach,
			Spring = spring,
		};
	}

	/// <summary>A sound as written: a token's, or the name itself.</summary>
	public string SoundOf(CUiValue value) =>
		Heard(value.Form == EUiValueForm.Token && value.Token is { Group: "sound" } token ? Sound(token.Name) : value.Text);

	/// <summary>A problem of the look's, reported once for its key.</summary>
	public void Report(string key, string message)
	{
		if (_reported.Add(key))
		{
			_problem(message);
		}
	}
}
