using System.Collections.Generic;

namespace OpenHOI3.Content.Ui.Shading;

/// <summary>The language's type names, and what each type is made of.</summary>
public static class CShadeTypes
{
	private static readonly Dictionary<string, EShadeType> ByName = new()
	{
		["void"] = EShadeType.Void,
		["bool"] = EShadeType.Bool,
		["int"] = EShadeType.Int,
		["float"] = EShadeType.Float,
		["vec2"] = EShadeType.Vec2,
		["vec3"] = EShadeType.Vec3,
		["vec4"] = EShadeType.Vec4,
		["mat2"] = EShadeType.Mat2,
		["mat3"] = EShadeType.Mat3,
		["color"] = EShadeType.Color,
		["picture"] = EShadeType.Picture,
	};

	/// <summary>The type a name is, or null: <c>picture</c> and <c>void</c> among them.</summary>
	public static EShadeType? Named(string name) => ByName.TryGetValue(name, out EShadeType type) ? type : null;

	/// <summary>The name of a type as the language writes it.</summary>
	public static string Name(EShadeType type) => type switch
	{
		EShadeType.Void => "void",
		EShadeType.Bool => "bool",
		EShadeType.Int => "int",
		EShadeType.Float => "float",
		EShadeType.Vec2 => "vec2",
		EShadeType.Vec3 => "vec3",
		EShadeType.Vec4 => "vec4",
		EShadeType.Mat2 => "mat2",
		EShadeType.Mat3 => "mat3",
		EShadeType.Color => "color",
		EShadeType.Picture => "picture",
		_ => "?",
	};

	/// <summary>A colour is a <c>vec4</c> to every rule of the language.</summary>
	public static EShadeType Plain(EShadeType type) => type == EShadeType.Color ? EShadeType.Vec4 : type;

	public static bool Same(EShadeType a, EShadeType b) => Plain(a) == Plain(b);

	/// <summary>How many numbers a value of the type is: 1 for a scalar, 2 to 4 for a vector, 4 or 9 for a matrix.</summary>
	public static int Components(EShadeType type) => Plain(type) switch
	{
		EShadeType.Bool or EShadeType.Int or EShadeType.Float => 1,
		EShadeType.Vec2 => 2,
		EShadeType.Vec3 => 3,
		EShadeType.Vec4 => 4,
		EShadeType.Mat2 => 4,
		EShadeType.Mat3 => 9,
		_ => 0,
	};

	public static bool IsScalar(EShadeType type) => type is EShadeType.Bool or EShadeType.Int or EShadeType.Float;

	public static bool IsVector(EShadeType type) => Plain(type) is EShadeType.Vec2 or EShadeType.Vec3 or EShadeType.Vec4;

	public static bool IsMatrix(EShadeType type) => type is EShadeType.Mat2 or EShadeType.Mat3;

	/// <summary><c>float</c> or a vector: what GLSL's built-in functions call <c>genType</c>.</summary>
	public static bool IsFloating(EShadeType type) => type == EShadeType.Float || IsVector(type);

	/// <summary>The vector of so many floats, a float for one.</summary>
	public static EShadeType Vector(int size) => size switch
	{
		1 => EShadeType.Float,
		2 => EShadeType.Vec2,
		3 => EShadeType.Vec3,
		4 => EShadeType.Vec4,
		_ => EShadeType.Error,
	};

	/// <summary>The side of a square matrix: 2 or 3.</summary>
	public static int Side(EShadeType type) => type == EShadeType.Mat2 ? 2 : type == EShadeType.Mat3 ? 3 : 0;
}
