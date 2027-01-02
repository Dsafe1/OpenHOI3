using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace OpenHOI3.Content.Ui.Shading;

/// <summary>
/// Writes a checked <c>.shade</c> file as a Godot <c>canvas_item</c> shader: text only, no engine
/// (<c>docs/mechanics/uilanguage.md</c>, section 15.4, step 2; decision 19). The checked tree is printed as it stands,
/// every name of the file's own given the prefix <c>s_</c> so that none meets a word of Godot's; around it the writer
/// puts what is the engine's:
/// <list type="bullet">
/// <item>a param only the material sets as a plain uniform, a colour <c>: source_color</c>, a number's range as its
/// hint; a picture param as a sampler with a uniform for its frame;</item>
/// <item>the node's own values - size, pixel and shape always, the states, seed, changed, fill, frame and tint where
/// used, and the params set for each node - packed into per-instance uniforms (<see cref="CShadeInstancePacking"/>);</item>
/// <item><c>flash</c> as a global uniform; <c>time</c> as Godot's clock; the layer's picture as a uniform of its own, since
/// Godot lets no function but <c>fragment()</c> read the item's texture;</item>
/// <item>the engine's functions - integer hashes and value noise, the same on every renderer; the distance inside the
/// shape; a picture read clear outside nought to one;</item>
/// <item>the built-ins worked out per pixel - <c>uv</c>, <c>at</c>, <c>edge</c>, <c>base</c>, <c>screen_uv</c> - made in
/// <c>fragment()</c> and handed to each function that reads them, Godot allowing its built-ins in no other function;</item>
/// <item>a vertex stage that keeps the fade - the window's, the node's opacity, the layer's alpha - before the picture
/// is multiplied in, and the tail after <c>surface()</c>: the shape's edge, antialiased by the screen's pixel, and the
/// fade, laid by the file's <c>blend</c>;</item>
/// <item>the sentinel <c>uniform float openhoi_ok = 1.0;</c>, always.</item>
/// </list>
/// Each written line is mapped to the file's line it came from, so that an error of Godot's can be told at the mod's.
/// </summary>
public sealed class CShadeGodotWriter
{
	private const string Prefix = "s_";

	private readonly CShadeChecked _checked;
	private readonly List<(string Text, int Line)> _lines = new();
	private readonly Dictionary<string, string> _instance = new(StringComparer.Ordinal);
	private readonly Dictionary<string, string> _perNodeParams = new(StringComparer.Ordinal);
	private int _indent;

	private CShadeGodotWriter(CShadeChecked @checked)
	{
		_checked = @checked;
	}

	/// <summary>The Godot text of a checked file; a file with an error is never written.</summary>
	public static CShadeGodotShader Write(CShadeChecked @checked)
	{
		if (!@checked.Ok || @checked.Surface is null)
		{
			throw new InvalidOperationException($"{@checked.File.Path} has errors and is not written for a renderer");
		}
		return new CShadeGodotWriter(@checked).WriteShader();
	}

	private void Line(string text, int line = 0) => _lines.Add((new string('\t', _indent) + text, line));

	private bool Uses(string name) => _checked.UsedBuiltIns.Contains(name);

	private bool UsesHash(EShadeType argument) => _checked.Calls.Values.Any(c =>
		c.BuiltIn?.Name == "hash" && c.Arguments.Count == 1 && CShadeTypes.Plain(c.Arguments[0]) == argument);

	private bool Reads(EShadeCallKind kind) => _checked.Calls.Values.Any(c => c.Kind == kind);

	private CShadeGodotShader WriteShader()
	{
		CShadeFile file = _checked.File;
		bool readsPicture = CShadeInstancePacking.ReadsPicture(_checked.UsedBuiltIns);
		bool readsScreenTexture = Uses("screen") || Uses("screen_blurred");
		Line("shader_type canvas_item;");
		Line(file.Blend switch
		{
			EShadeBlend.Add => "render_mode blend_add;",
			EShadeBlend.Multiply => "render_mode blend_mul;",
			_ => "render_mode blend_mix;",
		});
		Line($"// Written by OpenHOI3 from {file.Path} (shade {file.Version}): edits here are lost.");
		Line("");
		Line($"uniform float {CShadeGodotShader.Sentinel} = 1.0;");
		var uniforms = WriteParams();
		if (readsPicture)
		{
			Line($"uniform sampler2D {CShadeGodotShader.PictureUniform} : hint_default_white, filter_linear_mipmap, repeat_disable;");
		}
		if (readsScreenTexture)
		{
			Line("uniform sampler2D ui_screen : hint_screen_texture, filter_linear_mipmap;");
		}
		if (Uses("flash"))
		{
			Line($"global uniform float {CShadeGodotShader.FlashUniform};");
		}
		if (Uses("lit_for"))
		{
			Line($"global uniform float {CShadeGodotShader.LitForUniform};");
		}
		if (Uses("woken_for"))
		{
			Line($"global uniform float {CShadeGodotShader.WokenForUniform};");
		}
		if (Uses("time"))
		{
			Line($"global uniform vec2 {CShadeGodotShader.ClockUniform};");
		}
		WriteInstance();
		Line("varying vec4 ui_fade;");
		WriteHelpers(readsPicture);
		CShadeTopLevel? previous = null;
		foreach (CShadeTopLevel item in file.Items)
		{
			switch (item)
			{
				case CShadeConstants constants:
					if (previous is not CShadeConstants)
					{
						Line("");
					}
					WriteDeclaration(constants.Declaration);
					previous = item;
					break;
				case CShadeFunction function:
					Line("");
					WriteFunction(function);
					previous = item;
					break;
			}
		}
		Line("");
		Line("void vertex() {");
		Line("\tui_fade = COLOR;");
		Line("}");
		Line("");
		WriteFragment(readsPicture);
		var code = new StringBuilder();
		foreach ((string text, int _) in _lines)
		{
			code.Append(text).Append('\n');
		}
		return new CShadeGodotShader(code.ToString(), _lines.Select(l => l.Line).ToList(), uniforms, _checked.Instance,
			readsPicture, file.ReadsScreen, Uses("flash"), file.Blend);
	}

	private List<CShadeGodotUniform> WriteParams()
	{
		var uniforms = new List<CShadeGodotUniform>();
		foreach (CShadeParam param in _checked.File.Items.OfType<CShadeParam>())
		{
			if (_checked.PerNode.Contains(param.Name))
			{
				continue;
			}
			string name = Prefix + param.Name;
			if (param.Type == EShadeType.Picture)
			{
				string frame = $"ui_frame_{param.Name}";
				Line($"uniform sampler2D {name} : hint_default_transparent, filter_linear_mipmap, repeat_disable;", param.Line);
				Line($"uniform vec4 {frame} = vec4(0.0, 0.0, 1.0, 1.0);", param.Line);
				uniforms.Add(new CShadeGodotUniform(param, name, frame));
				continue;
			}
			string hint = param.Type == EShadeType.Color ? " : source_color"
				: param.Low is not null ? $" : hint_range({Number(param.Low.Value, param.Type)}, {Number(param.High!.Value, param.Type)})"
				: "";
			string value = _checked.Defaults.TryGetValue(param, out IReadOnlyList<double>? defaults)
				? " = " + Value(param.Type, defaults)
				: "";
			Line($"uniform {Type(param.Type)} {name}{hint}{value};", param.Line);
			uniforms.Add(new CShadeGodotUniform(param, name, null));
		}
		return uniforms;
	}

	private void WriteInstance()
	{
		IReadOnlyList<CShadeInstanceValue> values = _checked.Instance;
		for (int slot = 0; slot < CShadeInstancePacking.Slots(values); slot++)
		{
			var held = values.Where(v => v.Slot == slot).ToList();
			var defaults = new double[4];
			foreach (CShadeInstanceValue value in held)
			{
				for (int i = 0; i < value.Components; i++)
				{
					defaults[value.Offset + i] = value.Defaults[i];
				}
			}
			// Four figures, a colour too, and no `: source_color`: Godot turns a Color given to an instance into linear light, and
			// the canvas is drawn in the colours as written - an iron plate came out at a fifth of its light.
			string uniform = CShadeGodotShader.InstancePrefix + slot.ToString(CultureInfo.InvariantCulture);
			string contents = string.Join(", ", held.Select(v => v.Param is null ? v.Name : $"param {v.Name}"));
			Line($"instance uniform vec4 {uniform} = {Value(EShadeType.Vec4, defaults)}; // {contents}");
			foreach (CShadeInstanceValue value in held)
			{
				string part = value.Components == 4 ? uniform : $"{uniform}.{"xyzw".Substring(value.Offset, value.Components)}";
				if (value.Param is null)
				{
					_instance[value.Name] = part;
				}
				else
				{
					_perNodeParams[value.Name] = value.Param.Type switch
					{
						EShadeType.Int => $"int({part})",
						EShadeType.Bool => $"({part} > 0.5)",
						_ => part,
					};
				}
			}
		}
	}

	private void WriteHelpers(bool readsPicture)
	{
		bool hash1 = UsesHash(EShadeType.Float);
		bool hash2 = UsesHash(EShadeType.Vec2) || Uses("noise");
		if (hash1 || hash2)
		{
			Line("");
			Line("// The engine's hash: whole numbers mixed by bit operations, the same on every renderer.");
			Line("uint ui_fn_mix(uint x) {");
			Line("\tx ^= x >> 16u;");
			Line("\tx *= 2146121005u;");
			Line("\tx ^= x >> 15u;");
			Line("\tx *= 2221713035u;");
			Line("\tx ^= x >> 16u;");
			Line("\treturn x;");
			Line("}");
		}
		if (hash1)
		{
			Line("float ui_fn_hash1(float n) {");
			Line("\treturn float(ui_fn_mix(floatBitsToUint(n == 0.0 ? 0.0 : n)) >> 8u) / 16777216.0;");
			Line("}");
		}
		if (hash2)
		{
			Line("float ui_fn_hash2(vec2 p) {");
			Line("\tuint x = floatBitsToUint(p.x == 0.0 ? 0.0 : p.x);");
			Line("\tuint y = floatBitsToUint(p.y == 0.0 ? 0.0 : p.y);");
			Line("\treturn float(ui_fn_mix(x ^ ui_fn_mix(y)) >> 8u) / 16777216.0;");
			Line("}");
		}
		if (Uses("noise"))
		{
			Line("float ui_fn_noise(vec2 p) {");
			Line("\tvec2 i = floor(p);");
			Line("\tvec2 f = fract(p);");
			Line("\tvec2 u = f * f * (3.0 - 2.0 * f);");
			Line("\tfloat a = mix(ui_fn_hash2(i), ui_fn_hash2(i + vec2(1.0, 0.0)), u.x);");
			Line("\tfloat b = mix(ui_fn_hash2(i + vec2(0.0, 1.0)), ui_fn_hash2(i + vec2(1.0, 1.0)), u.x);");
			Line("\treturn mix(a, b, u.y);");
			Line("}");
		}
		Line("");
		Line("// How far inside the shape a point is, in units: by the nearest side, or a corner's cut (more than nought) or");
		Line("// round (less than nought, its radius); negative outside. Corners upper left, upper right, lower right, lower left.");
		Line("float ui_fn_corner(vec2 d, float c) {");
		Line("\tif (c > 0.0) {");
		Line("\t\treturn (d.x + d.y - c) * 0.70710678;");
		Line("\t}");
		Line("\tif (c < 0.0 && d.x < -c && d.y < -c) {");
		Line("\t\treturn -c - length(vec2(-c) - d);");
		Line("\t}");
		Line("\treturn 1000000.0;");
		Line("}");
		Line("float ui_fn_edge(vec2 at, vec2 size, vec4 shape) {");
		Line("\tvec2 hi = size - at;");
		Line("\tfloat e = min(min(at.x, at.y), min(hi.x, hi.y));");
		Line("\te = min(e, ui_fn_corner(at, shape.x));");
		Line("\te = min(e, ui_fn_corner(vec2(hi.x, at.y), shape.y));");
		Line("\te = min(e, ui_fn_corner(hi, shape.z));");
		Line("\treturn min(e, ui_fn_corner(vec2(at.x, hi.y), shape.w));");
		Line("}");
		bool read = Uses("picture") || Reads(EShadeCallKind.Picture);
		bool blurred = Uses("picture_blurred") || Reads(EShadeCallKind.PictureBlurred);
		if (read || blurred)
		{
			Line("");
			Line("// A picture read within its frame, clear outside nought to one; blurred by so many of its pixels.");
		}
		if (read)
		{
			Line("vec4 ui_fn_read(sampler2D t, vec4 frame, vec2 p) {");
			Line("\tif (p.x < 0.0 || p.x > 1.0 || p.y < 0.0 || p.y > 1.0) {");
			Line("\t\treturn vec4(0.0);");
			Line("\t}");
			Line("\treturn texture(t, frame.xy + p * frame.zw);");
			Line("}");
		}
		if (blurred)
		{
			Line("vec4 ui_fn_read_blurred(sampler2D t, vec4 frame, vec2 p, float pixels) {");
			Line("\tif (p.x < 0.0 || p.x > 1.0 || p.y < 0.0 || p.y > 1.0) {");
			Line("\t\treturn vec4(0.0);");
			Line("\t}");
			Line("\treturn textureLod(t, frame.xy + p * frame.zw, log2(max(pixels, 1.0)));");
			Line("}");
		}
		if (Uses("screen_blurred"))
		{
			Line("");
			Line("// The screen behind, blurred by so many units: the level whose texel is that many of the screen's pixels.");
			Line("vec4 ui_fn_screen_blurred(vec2 p, float units) {");
			Line($"\treturn textureLod(ui_screen, p, log2(max(units / {_instance["pixel"]}, 1.0)));");
			Line("}");
		}
	}

	private static readonly Dictionary<string, string> PixelInputTypes = new(StringComparer.Ordinal)
	{
		["uv"] = "vec2",
		["at"] = "vec2",
		["edge"] = "float",
		["base"] = "vec4",
		["screen_uv"] = "vec2",
	};

	private IReadOnlyList<string> PixelInputs(CShadeFunction function) =>
		_checked.PixelInputs.TryGetValue(function, out IReadOnlyList<string>? inputs) ? inputs : Array.Empty<string>();

	private void WriteFunction(CShadeFunction function)
	{
		IEnumerable<string> parameters = function.Parameters.Select(p => $"{Type(p.Type)} {Prefix}{p.Name}")
			.Concat(PixelInputs(function).Select(i => $"{PixelInputTypes[i]} ui_{i}"));
		Line($"{Type(function.ReturnType)} {Prefix}{function.Name}({string.Join(", ", parameters)}) {{", function.Line);
		_indent++;
		foreach (CShadeStatement statement in function.Body.Statements)
		{
			WriteStatement(statement);
		}
		_indent--;
		Line("}", function.Body.EndLine);
	}

	private void WriteFragment(bool readsPicture)
	{
		CShadeFunction surface = _checked.Surface!;
		string size = _instance["size"];
		string pixel = _instance["pixel"];
		Line("void fragment() {");
		_indent++;
		Line("vec2 ui_uv = UV;");
		Line($"vec2 ui_at = ui_uv * {size};");
		Line($"float ui_edge = ui_fn_edge(ui_at, {size}, {_instance["shape"]});");
		if (Uses("base"))
		{
			string frame = _instance["frame"];
			Line($"vec4 ui_base = {_instance["fill"]} * texture({CShadeGodotShader.PictureUniform}, {frame}.xy + ui_uv * {frame}.zw);");
		}
		if (Uses("screen_uv"))
		{
			Line("vec2 ui_screen_uv = SCREEN_UV;");
		}
		Line($"vec4 ui_colour = {Prefix}surface({string.Join(", ", PixelInputs(surface).Select(i => "ui_" + i))});");
		Line($"float ui_shown = ui_fade.a * clamp(ui_edge / {pixel} + 0.5, 0.0, 1.0);");
		Line(_checked.File.Blend switch
		{
			EShadeBlend.Add => "COLOR = vec4(ui_colour.rgb * ui_shown, ui_colour.a);",
			EShadeBlend.Multiply => "COLOR = vec4(mix(vec3(1.0), ui_colour.rgb, ui_colour.a * ui_shown), 1.0);",
			_ => "COLOR = vec4(ui_colour.rgb, ui_colour.a * ui_shown);",
		});
		_indent--;
		Line("}");
	}

	// Statements.

	private void WriteBody(CShadeStatement statement)
	{
		_indent++;
		if (statement is CShadeBlock block)
		{
			foreach (CShadeStatement inner in block.Statements)
			{
				WriteStatement(inner);
			}
		}
		else
		{
			WriteStatement(statement);
		}
		_indent--;
	}

	private void WriteStatement(CShadeStatement statement)
	{
		switch (statement)
		{
			case CShadeBlock block:
				Line("{", block.Line);
				WriteBody(block);
				Line("}", block.EndLine);
				break;
			case CShadeDeclaration declaration:
				WriteDeclaration(declaration);
				break;
			case CShadeExpressionStatement expression:
				Line(Print(expression.Expression, 0) + ";", expression.Line);
				break;
			case CShadeIf branch:
				Line($"if ({Print(branch.Condition, 0)}) {{", branch.Line);
				WriteBody(branch.Then);
				while (branch.Otherwise is CShadeIf next)
				{
					Line($"}} else if ({Print(next.Condition, 0)}) {{", next.Line);
					WriteBody(next.Then);
					branch = next;
				}
				if (branch.Otherwise is not null)
				{
					Line("} else {", branch.ElseLine);
					WriteBody(branch.Otherwise);
				}
				Line("}", EndLine(branch.Otherwise ?? branch.Then));
				break;
			case CShadeFor loop:
				var init = (CShadeDeclaration)loop.Init!;
				CShadeDeclarator index = init.Declarators[0];
				Line($"for (int {Prefix}{index.Name} = {Print(index.Initialiser!, 2)}; {Print(loop.Condition!, 0)}; " +
					$"{Print(loop.Step!, 0)}) {{", loop.Line);
				WriteBody(loop.Body);
				Line("}", EndLine(loop.Body));
				break;
			case CShadeReturn ret:
				Line(ret.Value is null ? "return;" : $"return {Print(ret.Value, 0)};", ret.Line);
				break;
			case CShadeJump jump:
				Line(jump.Keyword + ";", jump.Line);
				break;
		}
	}

	private static int EndLine(CShadeStatement statement) => statement is CShadeBlock block ? block.EndLine : statement.Line;

	private void WriteDeclaration(CShadeDeclaration declaration)
	{
		IEnumerable<string> declarators = declaration.Declarators.Select(d =>
			d.Initialiser is null ? Prefix + d.Name : $"{Prefix}{d.Name} = {Print(d.Initialiser, 2)}");
		Line($"{(declaration.IsConst ? "const " : "")}{Type(declaration.Type)} {string.Join(", ", declarators)};", declaration.Line);
	}

	// Expressions.

	private static int Precedence(CShadeExpression expression) => expression switch
	{
		CShadeAssign => 1,
		CShadeConditional => 2,
		CShadeBinary binary => binary.Operator switch
		{
			"||" => 3,
			"^^" => 4,
			"&&" => 5,
			"==" or "!=" => 9,
			"<" or ">" or "<=" or ">=" => 10,
			"+" or "-" => 12,
			_ => 13,
		},
		CShadeUnary { Postfix: false } => 14,
		CShadeUnary or CShadeSwizzle or CShadeCall => 15,
		_ => 16,
	};

	private string Print(CShadeExpression expression, int least)
	{
		string text = PrintInner(expression);
		return Precedence(expression) < least ? $"({text})" : text;
	}

	private string PrintInner(CShadeExpression expression)
	{
		switch (expression)
		{
			case CShadeLiteral literal:
				return literal.Type switch
				{
					EShadeType.Float => Float(double.Parse(literal.Text, NumberStyles.Float, CultureInfo.InvariantCulture)),
					_ => literal.Text,
				};
			case CShadeName name:
				return NameOf(name);
			case CShadeUnary { Postfix: true } unary:
				return Print(unary.Operand, 15) + unary.Operator;
			case CShadeUnary unary:
				string operand = Print(unary.Operand, 14);
				return unary.Operand is CShadeUnary { Postfix: false } ? $"{unary.Operator}({operand})" : unary.Operator + operand;
			case CShadeBinary { Operator: "^^" } xor:
				// Godot has no ^^; between two bools it is !=, its operands held tighter than either.
				return $"{Print(xor.Left, 10)} != {Print(xor.Right, 10)}";
			case CShadeBinary binary:
				int precedence = Precedence(binary);
				return $"{Print(binary.Left, precedence)} {binary.Operator} {Print(binary.Right, precedence + 1)}";
			case CShadeAssign assign:
				return $"{Print(assign.Target, 15)} {assign.Operator} {Print(assign.Value, 1)}";
			case CShadeConditional conditional:
				return $"{Print(conditional.Condition, 3)} ? {Print(conditional.Then, 1)} : {Print(conditional.Otherwise, 2)}";
			case CShadeSwizzle swizzle:
				string target = Print(swizzle.Target, 15);
				int dot = target.LastIndexOf('.');
				if (swizzle.Target is CShadeName && target.StartsWith(CShadeGodotShader.InstancePrefix, StringComparison.Ordinal) && dot > 0)
				{
					// A node's value packed in part of a slot: its components picked from the slot's own.
					string packed = target[(dot + 1)..];
					return target[..(dot + 1)] + string.Concat(swizzle.Fields.Select(c => packed[Component(c)]));
				}
				return $"{target}.{swizzle.Fields}";
			case CShadeCall call:
				return PrintCall(call);
			default:
				throw new InvalidOperationException($"{expression.GetType().Name} is not written");
		}
	}

	private string NameOf(CShadeName name)
	{
		CShadeSymbol symbol = _checked.Names[name];
		switch (symbol.Kind)
		{
			case EShadeSymbolKind.Input:
				return name.Name switch
				{
					"uv" or "at" or "edge" or "base" or "screen_uv" => "ui_" + name.Name,
					"time" => $"(TIME * {CShadeGodotShader.ClockUniform}.x + {CShadeGodotShader.ClockUniform}.y)",
					"flash" => CShadeGodotShader.FlashUniform,
					"lit_for" => CShadeGodotShader.LitForUniform,
					"woken_for" => CShadeGodotShader.WokenForUniform,
					"picture_pixel" => $"(vec2(1.0) / vec2(textureSize({CShadeGodotShader.PictureUniform}, 0)) / {_instance["frame"]}.zw)",
					_ => _instance[name.Name],
				};
			case EShadeSymbolKind.Param when _perNodeParams.TryGetValue(name.Name, out string? perNode):
				return perNode;
			default:
				return Prefix + name.Name;
		}
	}

	private string PrintCall(CShadeCall call)
	{
		CShadeCallTarget target = _checked.Calls[call];
		var arguments = call.Arguments.Select(a => Print(a, 2)).ToList();
		switch (target.Kind)
		{
			case EShadeCallKind.Constructor:
				if (!CShadeTypes.IsScalar(target.Returns))
				{
					for (int i = 0; i < arguments.Count; i++)
					{
						if (target.Arguments[i] == EShadeType.Int)
						{
							arguments[i] = call.Arguments[i] is CShadeLiteral literal
								? Float(double.Parse(literal.Text, NumberStyles.Float, CultureInfo.InvariantCulture))
								: $"float({Print(call.Arguments[i], 0)})";
						}
					}
				}
				int side = CShadeTypes.Side(target.Returns);
				if (side > 0 && arguments.Count == side * side)
				{
					// Godot makes a matrix from its columns and not from its numbers: the numbers are put in columns.
					string column = Type(CShadeTypes.Vector(side));
					arguments = Enumerable.Range(0, side)
						.Select(c => $"{column}({string.Join(", ", arguments.Skip(c * side).Take(side))})").ToList();
				}
				return $"{Type(target.Returns)}({string.Join(", ", arguments)})";
			case EShadeCallKind.Function:
				arguments.AddRange(PixelInputs(target.Function!).Select(i => "ui_" + i));
				return $"{Prefix}{call.Name}({string.Join(", ", arguments)})";
			case EShadeCallKind.Picture:
				return $"ui_fn_read({Prefix}{target.Param!.Name}, ui_frame_{target.Param.Name}, {arguments[0]})";
			case EShadeCallKind.PictureBlurred:
				return $"ui_fn_read_blurred({Prefix}{target.Param!.Name}, ui_frame_{target.Param.Name}, {arguments[0]}, {arguments[1]})";
		}
		string all = string.Join(", ", arguments);
		return call.Name switch
		{
			"hash" => target.Arguments[0] == EShadeType.Float ? $"ui_fn_hash1({all})" : $"ui_fn_hash2({all})",
			"noise" => $"ui_fn_noise({all})",
			"picture" => $"ui_fn_read({CShadeGodotShader.PictureUniform}, {_instance["frame"]}, {all})",
			"picture_blurred" => $"ui_fn_read_blurred({CShadeGodotShader.PictureUniform}, {_instance["frame"]}, {all})",
			"screen" => $"texture(ui_screen, {all})",
			"screen_blurred" => $"ui_fn_screen_blurred({all})",
			_ => $"{call.Name}({all})",
		};
	}

	// Values.

	private static string Type(EShadeType type) => CShadeTypes.Name(CShadeTypes.Plain(type));

	private static int Component(char field) => field switch
	{
		'x' or 'r' or 's' => 0,
		'y' or 'g' or 't' => 1,
		'z' or 'b' or 'p' => 2,
		_ => 3,
	};

	/// <summary>A float as Godot reads one: with a point, and no exponent unless the number is very large or very small.</summary>
	public static string Float(double value)
	{
		if (value != 0 && (Math.Abs(value) < 1e-6 || Math.Abs(value) >= 1e15))
		{
			string exponent = value.ToString("0.0###############e+0", CultureInfo.InvariantCulture);
			return exponent;
		}
		return value.ToString("0.0###############", CultureInfo.InvariantCulture);
	}

	private static string Number(double value, EShadeType type) =>
		type == EShadeType.Int ? ((long)Math.Round(value)).ToString(CultureInfo.InvariantCulture) : Float(value);

	private static string Value(EShadeType type, IReadOnlyList<double> value)
	{
		switch (CShadeTypes.Plain(type))
		{
			case EShadeType.Bool:
				return value[0] != 0 ? "true" : "false";
			case EShadeType.Int:
				return Number(value[0], EShadeType.Int);
			case EShadeType.Float:
				return Float(value[0]);
			default:
				return $"{Type(type)}({string.Join(", ", value.Select(Float))})";
		}
	}
}
