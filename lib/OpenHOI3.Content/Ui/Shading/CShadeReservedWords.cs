using System;
using System.Collections.Generic;

namespace OpenHOI3.Content.Ui.Shading;

/// <summary>
/// The words a name of a file's own may not be, beside the built-ins of <see cref="CShadeBuiltIns"/>: GLSL ES 3.00's
/// keywords and the words it reserves, its built-in functions - those the language keeps and those it does not, since
/// redefining one is an error in GLSL ES 3.00 - and the words of the language's own head (section 15.4).
/// </summary>
public static class CShadeReservedWords
{
	/// <summary>GLSL ES 3.00's keywords and reserved words (its section 3.7).</summary>
	public static IReadOnlySet<string> Glsl { get; } = new HashSet<string>(StringComparer.Ordinal)
	{
		"const", "uniform", "layout", "centroid", "flat", "smooth", "break", "continue", "do", "for", "while", "switch",
		"case", "default", "if", "else", "in", "out", "inout", "float", "int", "void", "bool", "true", "false", "invariant",
		"discard", "return", "mat2", "mat3", "mat4", "mat2x2", "mat2x3", "mat2x4", "mat3x2", "mat3x3", "mat3x4", "mat4x2",
		"mat4x3", "mat4x4", "vec2", "vec3", "vec4", "ivec2", "ivec3", "ivec4", "bvec2", "bvec3", "bvec4", "uint", "uvec2",
		"uvec3", "uvec4", "lowp", "mediump", "highp", "precision", "sampler2D", "sampler3D", "samplerCube",
		"sampler2DShadow", "samplerCubeShadow", "sampler2DArray", "sampler2DArrayShadow", "isampler2D", "isampler3D",
		"isamplerCube", "isampler2DArray", "usampler2D", "usampler3D", "usamplerCube", "usampler2DArray", "struct",
		"attribute", "varying", "coherent", "volatile", "restrict", "readonly", "writeonly", "resource", "atomic_uint",
		"noperspective", "patch", "sample", "subroutine", "common", "partition", "active", "asm", "class", "union", "enum",
		"typedef", "template", "this", "goto", "inline", "noinline", "public", "static", "extern", "external", "interface",
		"long", "short", "double", "half", "fixed", "unsigned", "superp", "input", "output", "hvec2", "hvec3", "hvec4",
		"dvec2", "dvec3", "dvec4", "fvec2", "fvec3", "fvec4", "sampler3DRect", "filter", "image1D", "image2D", "image3D",
		"imageCube", "iimage1D", "iimage2D", "iimage3D", "iimageCube", "uimage1D", "uimage2D", "uimage3D", "uimageCube",
		"image1DArray", "image2DArray", "iimage1DArray", "iimage2DArray", "uimage1DArray", "uimage2DArray", "imageBuffer",
		"iimageBuffer", "uimageBuffer", "sampler1D", "sampler1DShadow", "sampler1DArray", "sampler1DArrayShadow",
		"isampler1D", "isampler1DArray", "usampler1D", "usampler1DArray", "sampler2DRect", "sampler2DRectShadow",
		"isampler2DRect", "usampler2DRect", "samplerBuffer", "isamplerBuffer", "usamplerBuffer", "sampler2DMS",
		"isampler2DMS", "usampler2DMS", "sampler2DMSArray", "isampler2DMSArray", "usampler2DMSArray", "sizeof", "cast",
		"namespace", "using",
	};

	/// <summary>GLSL ES 3.00's built-in functions (its section 8), every one.</summary>
	public static IReadOnlySet<string> GlslFunctions { get; } = new HashSet<string>(StringComparer.Ordinal)
	{
		"radians", "degrees", "sin", "cos", "tan", "asin", "acos", "atan", "sinh", "cosh", "tanh", "asinh", "acosh", "atanh",
		"pow", "exp", "log", "exp2", "log2", "sqrt", "inversesqrt", "abs", "sign", "floor", "trunc", "round", "roundEven",
		"ceil", "fract", "mod", "modf", "min", "max", "clamp", "mix", "step", "smoothstep", "isnan", "isinf",
		"floatBitsToInt", "floatBitsToUint", "intBitsToFloat", "uintBitsToFloat", "packSnorm2x16", "unpackSnorm2x16",
		"packUnorm2x16", "unpackUnorm2x16", "packHalf2x16", "unpackHalf2x16", "length", "distance", "dot", "cross",
		"normalize", "faceforward", "reflect", "refract", "matrixCompMult", "outerProduct", "transpose", "determinant",
		"inverse", "lessThan", "lessThanEqual", "greaterThan", "greaterThanEqual", "equal", "notEqual", "any", "all", "not",
		"textureSize", "texture", "textureProj", "textureLod", "textureOffset", "texelFetch", "texelFetchOffset",
		"textureProjOffset", "textureLodOffset", "textureProjLod", "textureProjLodOffset", "textureGrad",
		"textureGradOffset", "textureProjGrad", "textureProjGradOffset", "dFdx", "dFdy", "fwidth",
	};

	/// <summary>The language's own words: its head's, its two types beyond GLSL's, and the entry point's name.</summary>
	public static IReadOnlySet<string> Own { get; } = new HashSet<string>(StringComparer.Ordinal)
	{
		"shade", "kind", "blend", "reads", "param", "color", "picture", "surface",
	};

	/// <summary>Why a name of a file's own may not be <paramref name="name"/>, or null where it may.</summary>
	public static string? Why(string name)
	{
		CShadeBuiltIn? builtIn = CShadeBuiltIns.Find(name);
		if (builtIn is not null)
		{
			return builtIn.Kind == EShadeBuiltInKind.Input
				? $"'{name}' is a built-in input and may not be declared again (legal GLSL, refused here)"
				: $"'{name}' is a built-in function and may not be declared again (legal GLSL, refused here)";
		}
		if (Own.Contains(name))
		{
			return $"'{name}' is a word of the language's own";
		}
		if (Glsl.Contains(name))
		{
			return $"'{name}' is a word GLSL reserves";
		}
		if (GlslFunctions.Contains(name))
		{
			return $"'{name}' is one of GLSL's built-in functions, which may not be declared again";
		}
		if (name.StartsWith("gl_", StringComparison.Ordinal) || name.Contains("__", StringComparison.Ordinal))
		{
			return $"'{name}': names beginning gl_ or holding two underscores are GLSL's";
		}
		return null;
	}
}
