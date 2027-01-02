namespace OpenHOI3.Content.Ui.Shading;

/// <summary>
/// <c>param float amount = 0.35 : 0..1;</c> - what a material sets (section 15.2): its type, its default - a number, a
/// constructor of numbers, a colour, or a theme's token - and for a number a range its value is held to. A picture
/// has neither default nor range.
/// </summary>
public sealed class CShadeParam : CShadeTopLevel
{
	public CShadeParam(int line, int column, EShadeType type, string name, CShadeExpression? @default, string? colour,
		string? token, double? low, double? high) : base(line, column)
	{
		Type = type;
		Name = name;
		Default = @default;
		Colour = colour;
		Token = token;
		Low = low;
		High = high;
	}

	public EShadeType Type { get; }

	public string Name { get; }

	/// <summary>A default written as an expression, or null.</summary>
	public CShadeExpression? Default { get; }

	/// <summary>A default written as a colour, its hexadecimal digits without the <c>#</c>, or null.</summary>
	public string? Colour { get; }

	/// <summary>A default written as a theme's token, <c>colour.accent</c>, or null: the material resolves it.</summary>
	public string? Token { get; }

	public double? Low { get; }

	public double? High { get; }
}
