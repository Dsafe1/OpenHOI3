using System;
using System.Linq;
using OpenHOI3.Content.Ui.Registry;

namespace OpenHOI3.Content.Ui.Schema;

/// <summary>Short ways of writing a schema's keys, one for each value type; the rest is said with <c>with { ... }</c>.</summary>
public static class CUiKeys
{
	public static CUiKey Number(string name, double? least = null, double? most = null) =>
		new(name) { Types = new[] { CUiValueTypes.Number }, Least = least, Most = most };

	public static CUiKey Integer(string name, double? least = null, double? most = null) =>
		new(name) { Types = new[] { CUiValueTypes.Integer }, Least = least, Most = most };

	public static CUiKey Time(string name) => new(name) { Types = new[] { CUiValueTypes.Time }, Least = 0 };

	public static CUiKey Length(string name) => new(name) { Types = new[] { CUiValueTypes.Length } };

	public static CUiKey Colour(string name) => new(name) { Types = new[] { CUiValueTypes.Colour } };

	public static CUiKey Bool(string name) => new(name) { Types = new[] { CUiValueTypes.Bool } };

	public static CUiKey Word(string name, params string[] words) =>
		new(name) { Types = new[] { CUiValueTypes.Word }, Words = words };

	public static CUiKey Name(string name) => new(name) { Types = new[] { CUiValueTypes.Name } };

	public static CUiKey Text(string name) => new(name) { Types = new[] { CUiValueTypes.Text } };

	public static CUiKey Sound(string name) => new(name) { Types = new[] { CUiValueTypes.Sound } };

	public static CUiKey TextStyle(string name) => new(name) { Types = new[] { CUiValueTypes.TextStyle } };

	public static CUiKey Motion(string name) => new(name) { Types = new[] { CUiValueTypes.Motion } };

	public static CUiKey Ease(string name) => new(name) { Types = new[] { CUiValueTypes.Ease } };

	public static CUiKey Edges(string name) =>
		new(name) { Types = new[] { CUiValueTypes.Edges }, Item = CUiValueTypes.Length };

	public static CUiKey Pair(string name) =>
		new(name) { Types = new[] { CUiValueTypes.Pair }, Item = CUiValueTypes.Number };

	/// <summary>Two lengths, each a figure, a token or an expression: a place, a size.</summary>
	public static CUiKey Point(string name) =>
		new(name) { Types = new[] { CUiValueTypes.Pair }, Item = CUiValueTypes.Length };

	public static CUiKey List(string name, CUiValueType item) =>
		new(name) { Types = new[] { CUiValueTypes.List }, Item = item };

	public static CUiKey Block(string name, Func<CUiRegistry, CUiSchema> schema) =>
		new(name) { Types = new[] { CUiValueTypes.Block }, Block = schema };

	public static CUiKey Nodes(string name) => new(name) { Types = new[] { CUiValueTypes.Nodes } };

	public static CUiKey Any(string name) => new(name) { Types = new[] { CUiValueTypes.Any }, Bindable = true };

	/// <summary>A key that may be written in several types, tried in the order given.</summary>
	public static CUiKey Either(CUiKey first, params CUiKey[] others) =>
		first with
		{
			Types = first.Types.Concat(others.SelectMany(other => other.Types)).ToArray(),
			Words = first.Words.Concat(others.SelectMany(other => other.Words)).ToArray(),
			Block = first.Block ?? others.Select(other => other.Block).FirstOrDefault(block => block is not null),
			Item = first.Item ?? others.Select(other => other.Item).FirstOrDefault(item => item is not null),
			Least = first.Least ?? others.Select(other => other.Least).FirstOrDefault(least => least is not null),
			Most = first.Most ?? others.Select(other => other.Most).FirstOrDefault(most => most is not null),
		};
}
