using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Ui;
using OpenHOI3.Content.Ui.Registry;

namespace OpenHOI3.Interface.Ui.Tokens;

/// <summary>
/// An axis of the look and its contexts (<c>docs/mechanics/uilanguage.md</c>, sections 8.3 and 21.1): theme and density
/// are two instances of this one mechanism, and nothing that resolves a token knows there are two. <see cref="Of"/> is the
/// one place that turns a set's themes and densities into axes; a third axis is a row of the registry and a case there.
/// </summary>
public sealed class CUiAxisContexts
{
	/// <summary>The word a player's setting gives for a density chosen by the canvas's width (section 18).</summary>
	public const string Auto = "auto";

	public CUiAxisContexts(CUiAxis axis, IEnumerable<CUiAxisContext> contexts, string defaultName)
	{
		Axis = axis;
		foreach (CUiAxisContext context in contexts)
		{
			Contexts[context.Name] = context;
		}
		Default = defaultName;
	}

	public CUiAxis Axis { get; }

	public string Name => Axis.Name;

	public Dictionary<string, CUiAxisContext> Contexts { get; } = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>The context taken where none is chosen, or the one chosen is not declared.</summary>
	public string Default { get; }

	/// <summary>A context's chain, its root first and itself last; a circle cut where the context says so, or where met.</summary>
	public List<CUiAxisContext> Chain(string name)
	{
		var chain = new List<CUiAxisContext>();
		var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		for (CUiAxisContext? at = Contexts.GetValueOrDefault(name); at is not null && seen.Add(at.Name);
			at = at.ParentCut || at.Parent.Length == 0 ? null : Contexts.GetValueOrDefault(at.Parent))
		{
			chain.Add(at);
		}
		chain.Reverse();
		return chain;
	}

	/// <summary>
	/// The context taken for what the player chose: the one of that name; for <see cref="Auto"/>, the context whose
	/// <c>below</c> the canvas is narrower than - the least such <c>below</c> where several are - else the default; and
	/// the default for a name not declared, which is passed over (section 18).
	/// </summary>
	public string Take(string? chosen, double canvasWidth)
	{
		// Nothing written is `auto`: for an axis whose contexts give no `below`, that is its default.
		if (chosen is null || string.Equals(chosen, Auto, StringComparison.OrdinalIgnoreCase))
		{
			CUiAxisContext? narrow = Contexts.Values
				.Where(context => context.Below is { } below && canvasWidth < below.Number)
				.OrderBy(context => context.Below!.Number)
				.FirstOrDefault();
			return narrow?.Name ?? Default;
		}
		return chosen is not null && Contexts.ContainsKey(chosen) ? Contexts[chosen].Name : Default;
	}

	/// <summary>
	/// The registry's axes as a set declares them, in the registry's order: the themes, each with the densities given
	/// inside it; the densities of the top level and the implicit <c>default</c>.
	/// </summary>
	public static List<CUiAxisContexts> Of(CUiSet set)
	{
		var axes = new List<CUiAxisContexts>();
		foreach (CUiAxis axis in set.Registry.Axes.Values)
		{
			switch (axis.Name)
			{
				case "theme":
				{
					var themes = new List<CUiAxisContext>();
					foreach (CUiTheme theme in set.Themes.Values)
					{
						var context = new CUiAxisContext(axis.Name, theme.Name, theme.Tokens, theme)
						{
							Parent = theme.Parent, ParentCut = theme.ParentCut, IsDefault = set.DefaultTheme == theme,
						};
						foreach (CUiDensity density in theme.Densities)
						{
							Nest(context, "density", new CUiAxisContext("density", density.Name, density.Tokens, density));
						}
						themes.Add(context);
					}
					axes.Add(new CUiAxisContexts(axis, themes, set.DefaultTheme?.Name ?? ""));
					break;
				}
				case "density":
				{
					var densities = set.Densities.Values
						.Select(density => new CUiAxisContext(axis.Name, density.Name, density.Tokens, density) { Below = density.Below })
						.ToList();
					if (!densities.Any(density => density.Name.Equals(CUiDensity.DefaultName, StringComparison.OrdinalIgnoreCase)))
					{
						densities.Add(new CUiAxisContext(axis.Name, CUiDensity.DefaultName, CUiTokens.Empty, null) { IsDefault = true });
					}
					axes.Add(new CUiAxisContexts(axis, densities, CUiDensity.DefaultName));
					break;
				}
				default:
					axes.Add(new CUiAxisContexts(axis, Array.Empty<CUiAxisContext>(), axis.DefaultContext));
					break;
			}
		}
		return axes;
	}

	private static void Nest(CUiAxisContext owner, string axis, CUiAxisContext nested)
	{
		if (!owner.Nested.TryGetValue(axis, out var byName))
		{
			byName = new Dictionary<string, CUiAxisContext>(StringComparer.OrdinalIgnoreCase);
			owner.Nested[axis] = byName;
		}
		byName.TryAdd(nested.Name, nested);
	}
}
