using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Text;
using OpenHOI3.Content.Ui;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Interface.Ui.Conditions;
using OpenHOI3.Interface.Ui.Draw;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tokens;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.UiCheck;

/// <summary>
/// Every window's face written out (<c>faces=</c>, <c>docs/uicheck.md</c>): what it draws, node by node, in each look, its style in
/// every state, its materials' parameters, and its motions, sounds and ramps - **every token followed to its figure**. Two such
/// files are the same where the looks are: how a token given a new name, or a figure made one, is shown to change nothing.
/// </summary>
internal sealed class CUiCheckFaces : IDisposable
{
	private readonly StreamWriter _to;
	private readonly HashSet<string> _looks = new(StringComparer.Ordinal);

	public CUiCheckFaces(string path)
	{
		_to = new StreamWriter(path, append: false, new UTF8Encoding(false));
	}

	public void Dispose() => _to.Dispose();

	/// <summary>A window laid out under a look.</summary>
	public void Write(string look, CUiTree tree, CUiBox root, IReadOnlyDictionary<int, CUiComputedStyle> styles, CUiLook of,
		CUiConditionSet conditions, IUiPictures? pictures)
	{
		if (_looks.Add(look))
		{
			Shared(look, of);
		}
		_to.WriteLine($"== {look} {tree.Window}");
		_to.WriteLine("window " + Keys(tree.Root.Props, of, ""));
		var builder = new CUiDrawListBuilder(tree, root, styles, of) { Pictures = pictures, Conditions = conditions };
		CUiDrawList list = builder.Build();
		foreach (CUiTreeNode node in tree.Nodes)
		{
			_to.WriteLine($"{node.Id} {node.Kind.Name} {node.Name}: {Keys(node.Props, of, "")}");
		}
		foreach (CUiDrawCommand command in list.Commands)
		{
			_to.WriteLine("  " + Say(command, of));
			if (command is CUiDrawMaterial material)
			{
				_to.WriteLine("    material " + Material(material.Material, of));
			}
		}
		var sheet = new CUiStyleSheet(of);
		foreach (CUiTreeNode node in tree.Nodes.Where(node => node.Props.Text("style").Length > 0))
		{
			string style = node.Props.Text("style");
			string before = "";
			foreach (string state in of.Set.Registry.States.Keys.Prepend(""))
			{
				var states = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
				if (state.Length > 0)
				{
					states.Add(state);
				}
				string said = Say(sheet.Compute(style, states, conditions, node), of);
				if (state.Length == 0)
				{
					before = said;
				}
				else if (said != before)
				{
					_to.WriteLine($"  {node.Id} {state}: {said}");
				}
			}
		}
	}

	/// <summary>What a look has that no window's drawing says: its ramps, its named motions, every style by its name.</summary>
	private void Shared(string look, CUiLook of)
	{
		_to.WriteLine($"== {look}");
		foreach (string ramp in of.Set.Themes.Values.SelectMany(theme => theme.Ramps).Select(ramp => ramp.Name).Distinct().OrderBy(name => name, StringComparer.Ordinal))
		{
			_to.WriteLine($"ramp {ramp}: " + string.Join(" ", of.Ramp(ramp)!.Stops.Select(stop => $"{Value(stop.At, of)} {Value(stop.Colour, of)}")));
		}
		foreach (CUiAnimation animation in of.Set.Animations.Values.OrderBy(animation => animation.Name, StringComparer.Ordinal))
		{
			_to.WriteLine($"animation {animation.Name}: " + Keys(animation.Props, of, ""));
		}
	}

	private static string Material(string name, CUiLook look) =>
		look.Set.Materials.TryGetValue(name, out CUiMaterial? declared) ? $"{name} {declared.Shader} {Keys(declared.Parameters, look, "")}" : name;

	/// <summary>A thing's properties by their names, what they hold said the same way.</summary>
	private static string Say(object? thing, CUiLook look)
	{
		switch (thing)
		{
			case null:
				return "-";
			case string text:
				return "'" + text.Replace("\n", "\\n") + "'";
			case double figure:
				return figure.ToString("0.#####", CultureInfo.InvariantCulture);
			case float figure:
				return ((double)figure).ToString("0.####", CultureInfo.InvariantCulture);
			case bool or int or Enum:
				return thing.ToString()!;
			case CUiRgba colour:
				return $"({Say(colour.R, look)} {Say(colour.G, look)} {Say(colour.B, look)} {Say(colour.A, look)})";
			case Vector2 at:
				return $"{Say(at.X, look)},{Say(at.Y, look)}";
			case CUiProps props:
				return Keys(props, look, "");
			case CUiValue value:
				return Value(value, look);
			case System.Runtime.CompilerServices.ITuple tuple:
				return "(" + string.Join(" ", Enumerable.Range(0, tuple.Length).Select(i => Say(tuple[i], look))) + ")";
			case IDictionary table:
				return "{" + string.Join(" ", table.Keys.Cast<object>().Select(key => $"{key}={Say(table[key], look)}").OrderBy(line => line, StringComparer.Ordinal)) + "}";
			case IEnumerable many:
				return "[" + string.Join(" ", many.Cast<object?>().Select(one => Say(one, look))) + "]";
			default:
				IEnumerable<PropertyInfo> held = thing.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance)
					.Where(property => property.GetIndexParameters().Length == 0 && property.Name is not ("From" or "EqualityContract")
						&& !(property.Name == "Ground" && property.GetValue(thing) is ""));
				return thing.GetType().Name + "{" + string.Join(" ", held.Select(property => $"{property.Name}={Say(property.GetValue(thing), look)}")) + "}";
		}
	}

	private static string Keys(CUiProps props, CUiLook look, string within)
	{
		// A motion by its token and the same written out are one: `as = @motion.x` is its time and its ease where neither is given.
		var said = new List<string>();
		foreach (CUiProp prop in props.All)
		{
			if (prop.Key == "as" && prop.Value.Token is { Group: "motion" })
			{
				continue;
			}
			said.Add($"{prop.Key}={Value(prop.Value, look, prop.Key)}");
		}
		if (props.Get("as") is { Token.Group: "motion" } motion)
		{
			said.AddRange(MotionKeys(look.MotionOf(motion)).Where(key => !props.Has(key[..key.IndexOf('=')])));
		}
		return string.Join(" ", said.OrderBy(key => key, StringComparer.Ordinal));
	}

	private static IEnumerable<string> MotionKeys(OpenHOI3.Interface.Ui.Motion.CUiMotionSpec motion)
	{
		if (motion.Approach is { } rate)
		{
			yield return "approach=" + rate.ToString(CultureInfo.InvariantCulture);
			yield break;
		}
		yield return "time=" + motion.Time.ToString(CultureInfo.InvariantCulture);
		if (motion.Delay != 0)
		{
			yield return "delay=" + motion.Delay.ToString(CultureInfo.InvariantCulture);
		}
		string ease = motion.Ease.ToString()!;
		if (ease is not ("linear" or ""))
		{
			yield return "ease=" + ease;
		}
	}

	/// <summary>A value as it comes out: a token followed, a sum of settled figures worked out, a block's keys in turn.</summary>
	private static string Value(CUiValue value, CUiLook look, string key = "")
	{
		switch (value.Form)
		{
			case EUiValueForm.Colour:
				return Say(CUiRgba.From(value.Colour), look);
			case EUiValueForm.Token when value.Token is { } token:
				return token.Group switch
				{
					"colour" => Say(look.Colour(token.Name), look),
					"size" => look.Size(token.Name).ToString(CultureInfo.InvariantCulture),
					"number" => look.Number(token.Name).ToString(CultureInfo.InvariantCulture),
					"motion" => "{" + string.Join(" ", MotionKeys(look.Motion(token.Name)).OrderBy(line => line, StringComparer.Ordinal)) + "}",
					"sound" => look.Sound(token.Name),
					"text" => "{" + string.Join(" ", look.Text(token.Name).Select(pair => $"{pair.Key}={Value(pair.Value, look)}").OrderBy(line => line, StringComparer.Ordinal)) + "}",
					_ => token.ToString(),
				};
			case EUiValueForm.Expression when value.Expression is { } written && IsColour(written):
				return Say(look.ColourOf(value), look);
			case EUiValueForm.Expression:
				return look.SettledNumberOf(value) is { } figure ? figure.ToString(CultureInfo.InvariantCulture) : value.Text;
			case EUiValueForm.List:
				return "{ " + string.Join(" ", value.Items.Select(item => Value(item, look))) + " }";
			case EUiValueForm.Block:
				return "{" + Keys(value.Block ?? CUiProps.Empty, look, key) + "}";
			default:
				return value.ToString();
		}
	}

	private static bool IsColour(CUiExpr written) => written.Kind == EUiExprKind.Call && written.Name is "mix" or "alpha" or "lighten" or "darken";
}
