using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace OpenHOI3.Content.Ui.Shading;

/// <summary>
/// Checks a read <c>.shade</c> file with no engine (<c>docs/mechanics/uilanguage.md</c>, section 15.4): every name
/// declared before it is used and none declared twice or as a built-in or a word GLSL reserves; every type agreeing,
/// with no conversion made unless written; every built-in one <see cref="CShadeBuiltIns"/> has, in the file's version,
/// and the screen's only where <c>reads screen;</c> is said; the loop rule and its count; no recursion; every path of
/// a function returning; the entry point <c>vec4 surface()</c>; the budgets - 256 turns of loops in all and 64 reads of
/// a picture or the screen along any path of <c>surface()</c>; and the node's own values within the 16 per-instance
/// uniforms Godot allows. A param never used is a warning. Every report has the file, the line and the column: the
/// checker is the only place a mod's author is told them.
/// </summary>
public sealed class CShadeChecker
{
	/// <summary>The most turns of loops in all along any path of <c>surface()</c>.</summary>
	public const int TurnBudget = 256;

	/// <summary>The most reads of a picture or the screen along any path of <c>surface()</c>.</summary>
	public const int ReadBudget = 64;

	/// <summary>The built-ins worked out per pixel, handed by the writer to each function that reads them, in this order.</summary>
	public static readonly IReadOnlyList<string> PixelInputNames = new[] { "uv", "at", "edge", "base", "screen_uv" };

	private static readonly HashSet<string> Reading = new(StringComparer.Ordinal)
	{
		"picture", "picture_blurred", "screen", "screen_blurred",
	};

	private readonly CShadeFile _file;
	private readonly CShadeChecked _result;
	private readonly Dictionary<string, CShadeSymbol> _globals = new(StringComparer.Ordinal);
	private readonly List<Dictionary<string, CShadeSymbol>> _scopes = new();
	private readonly Dictionary<string, int> _declaredLater = new(StringComparer.Ordinal);
	private readonly List<CShadeSymbol> _params = new();
	private CShadeFunction? _function;
	private HashSet<string> _pixelInputs = new(StringComparer.Ordinal);
	private int _loopDepth;
	private bool _loopOverBudget;

	private CShadeChecker(CShadeFile file)
	{
		_file = file;
		_result = new CShadeChecked(file);
	}

	/// <summary>Reads and checks a file's text.</summary>
	public static CShadeChecked Check(string text, string path, IReadOnlyCollection<string>? perNode = null) =>
		Check(CShadeParser.Parse(text, path), perNode);

	/// <summary>
	/// Checks a read file. <paramref name="perNode"/> names the params a layer or a state sets for each node, which the
	/// material's use decides (section 15.2) and which are counted against the per-instance budget; none where not given.
	/// </summary>
	public static CShadeChecked Check(CShadeFile file, IReadOnlyCollection<string>? perNode = null)
	{
		var checker = new CShadeChecker(file);
		checker._result.Problems.AddRange(file.Problems);
		if (file.Problems.Count > 0 || file.Version < 1)
		{
			return checker._result;
		}
		checker.CheckFile(perNode ?? Array.Empty<string>());
		return checker._result;
	}

	private void Error(CShadeNode at, string message) => Error(at.Line, at.Column, message);

	private void Error(int line, int column, string message) =>
		_result.Problems.Add(new CShadeProblem(_file.Path, line, column, message));

	private void Warn(CShadeNode at, string message) =>
		_result.Problems.Add(new CShadeProblem(_file.Path, at.Line, at.Column, message, true));

	private static string Name(EShadeType type) => CShadeTypes.Name(type);

	private void CheckFile(IReadOnlyCollection<string> perNode)
	{
		foreach (CShadeTopLevel item in _file.Items)
		{
			switch (item)
			{
				case CShadeParam param:
					_declaredLater.TryAdd(param.Name, param.Line);
					break;
				case CShadeConstants constants:
					foreach (CShadeDeclarator declarator in constants.Declaration.Declarators)
					{
						_declaredLater.TryAdd(declarator.Name, declarator.Line);
					}
					break;
				case CShadeFunction function:
					_declaredLater.TryAdd(function.Name, function.Line);
					break;
			}
		}
		foreach (CShadeTopLevel item in _file.Items)
		{
			switch (item)
			{
				case CShadeParam param:
					CheckParam(param);
					break;
				case CShadeConstants constants:
					CheckDeclaration(constants.Declaration, global: true);
					break;
				case CShadeFunction function:
					CheckFunction(function);
					break;
			}
		}
		CheckSurface();
		foreach (CShadeSymbol param in _params)
		{
			if (!param.Used && !param.Blurred)
			{
				bool blurredUsed = _params.Any(p => p.Blurred && p.Param == param.Param && p.Used);
				if (!blurredUsed)
				{
					Warn(param.Param!, $"the param '{param.Name}' is never used");
				}
			}
		}
		_result.Capabilities.Add(CShadeBuiltIns.Language);
		foreach (string name in _result.UsedBuiltIns)
		{
			_result.Capabilities.Add(CShadeBuiltIns.Find(name)!.Capability);
		}
		CheckPerNode(perNode);
	}

	private void CheckPerNode(IReadOnlyCollection<string> perNode)
	{
		var values = CShadeInstancePacking.EngineValues(_result.UsedBuiltIns);
		foreach (string name in perNode)
		{
			CShadeSymbol? symbol = _params.FirstOrDefault(p => p.Name == name && !p.Blurred);
			if (symbol is null)
			{
				Error(1, 1, $"'{name}' is set for each node, and the file has no param of that name");
				continue;
			}
			CShadeParam param = symbol.Param!;
			if (param.Type == EShadeType.Picture)
			{
				Error(param, $"the picture '{name}' cannot be set for each node: a picture is the material's");
				continue;
			}
			if (!_result.PerNode.Add(name))
			{
				continue;
			}
			_result.Defaults.TryGetValue(param, out IReadOnlyList<double>? value);
			values.Add(new CShadeInstanceValue(name, param, CShadeTypes.Components(param.Type),
				CShadeInstancePacking.Defaults(param.Type, value), param.Type == EShadeType.Color));
		}
		_result.Instance = CShadeInstancePacking.Pack(values);
		int slots = _result.InstanceSlots;
		if (slots > CShadeInstancePacking.Limit)
		{
			int components = values.Sum(v => v.Components);
			Error(_result.Surface ?? (CShadeNode?)_file.Items.FirstOrDefault() ?? new CShadeName(1, 1, ""),
				$"the node's own values need {slots} per-instance uniforms ({components} numbers, packed four to one), " +
				$"and a shader may have {CShadeInstancePacking.Limit}: set fewer params for each node, or use fewer states");
		}
	}

	private void CheckSurface()
	{
		CShadeFunction? surface = _file.Items.OfType<CShadeFunction>().FirstOrDefault(f => f.Name == "surface");
		if (surface is null)
		{
			CShadeTopLevel? last = _file.Items.LastOrDefault();
			Error(last?.Line ?? 1, last is null ? 1 : last.Column, "the file has no entry point: vec4 surface() { ... }");
			return;
		}
		if (CShadeTypes.Plain(surface.ReturnType) != EShadeType.Vec4 || surface.Parameters.Count > 0)
		{
			Error(surface, "the entry point is 'vec4 surface()': it returns a vec4 and takes nothing");
		}
		_result.Surface = surface;
		if (_result.Costs.TryGetValue(surface, out CShadeCost cost))
		{
			_result.Cost = cost;
			if (cost.Turns > TurnBudget && !_loopOverBudget)
			{
				Error(surface, $"the loops of surface() turn {cost.Turns} times in all, through nested loops and the " +
					$"functions it calls; at most {TurnBudget}");
			}
			if (cost.Reads > ReadBudget)
			{
				Error(surface, $"surface() reads a picture or the screen {cost.Reads} times along one path, through its " +
					$"loops and the functions it calls; at most {ReadBudget}");
			}
		}
	}

	// Declaring.

	private CShadeSymbol? Find(string name)
	{
		for (int i = _scopes.Count - 1; i >= 0; i--)
		{
			if (_scopes[i].TryGetValue(name, out CShadeSymbol? found))
			{
				return found;
			}
		}
		return _globals.TryGetValue(name, out CShadeSymbol? global) ? global : null;
	}

	/// <summary>Declares a name of the file's own, in the innermost scope or the file's, unless it may not be.</summary>
	private bool Declare(CShadeSymbol symbol, CShadeNode at, bool global)
	{
		string? why = symbol.Kind == EShadeSymbolKind.Function && symbol.Name == "surface" ? null : CShadeReservedWords.Why(symbol.Name);
		if (why is not null)
		{
			Error(at, why);
			return false;
		}
		CShadeSymbol? existing = Find(symbol.Name);
		if (existing is not null)
		{
			Error(at, symbol.Kind == EShadeSymbolKind.Function && existing.Kind == EShadeSymbolKind.Function
				? $"a function '{symbol.Name}' is declared at line {existing.Line}: the language has no overloading"
				: $"'{symbol.Name}' is already declared at line {existing.Line}");
			return false;
		}
		(global || _scopes.Count == 0 ? _globals : _scopes[^1])[symbol.Name] = symbol;
		return true;
	}

	private void CheckParam(CShadeParam param)
	{
		var symbol = new CShadeSymbol(param.Name, EShadeSymbolKind.Param, param.Type, param.Line, param.Column) { Param = param };
		if (!Declare(symbol, param, true))
		{
			return;
		}
		_params.Add(symbol);
		if (param.Type == EShadeType.Picture)
		{
			var blurred = new CShadeSymbol(param.Name + "_blurred", EShadeSymbolKind.Param, EShadeType.Picture, param.Line,
				param.Column) { Param = param, Blurred = true };
			if (Declare(blurred, param, true))
			{
				_params.Add(blurred);
			}
			return;
		}
		if (param.Type == EShadeType.Void)
		{
			Error(param, "a param has a type: float, int, bool, vec2, vec3, vec4, color or picture");
			return;
		}
		if (param.Colour is not null)
		{
			if (CShadeTypes.Plain(param.Type) != EShadeType.Vec4)
			{
				Error(param, $"'{param.Name}' is {Name(param.Type)}: a colour is the default of a color or a vec4");
				return;
			}
			_result.Defaults[param] = Colour(param.Colour);
			return;
		}
		if (param.Token is not null)
		{
			if (param.Type == EShadeType.Bool)
			{
				Error(param, $"'{param.Name}' is bool: a token is the default of a number or a colour");
			}
			return;
		}
		if (param.Default is null)
		{
			return;
		}
		EShadeType type = Visit(param.Default);
		IReadOnlyList<double>? value = Literal(param.Default);
		if (value is null)
		{
			Error(param.Default, "a param's default is a number, a constructor of numbers (vec2(2.0, 5.0)), a colour " +
				"(#RRGGBBAA) or a token (@group.name)");
			return;
		}
		if (type != EShadeType.Error && !CShadeTypes.Same(type, param.Type))
		{
			Error(param.Default, $"'{param.Name}' is {Name(param.Type)} and its default is {Name(type)}");
			return;
		}
		if (param.Low is not null && (value[0] < param.Low || value[0] > param.High))
		{
			Error(param.Default, $"the default of '{param.Name}' lies outside its range");
		}
		_result.Defaults[param] = value;
	}

	/// <summary>A colour's digits as four numbers nought to one, as written.</summary>
	public static double[] Colour(string digits)
	{
		var value = new double[4];
		for (int i = 0; i < 4; i++)
		{
			value[i] = i * 2 < digits.Length ? int.Parse(digits.AsSpan(i * 2, 2), NumberStyles.HexNumber) / 255.0 : 1.0;
		}
		return value;
	}

	/// <summary>The value of a number, or of a constructor of numbers, with no name in it: a param's default.</summary>
	private static IReadOnlyList<double>? Literal(CShadeExpression expression)
	{
		switch (expression)
		{
			case CShadeLiteral literal when literal.Type != EShadeType.Bool:
				return new[] { double.Parse(literal.Text, NumberStyles.Float, CultureInfo.InvariantCulture) };
			case CShadeLiteral literal:
				return new[] { literal.Text == "true" ? 1.0 : 0.0 };
			case CShadeUnary { Operator: "-" or "+", Postfix: false } unary:
				IReadOnlyList<double>? inner = Literal(unary.Operand);
				return inner is null || unary.Operator == "+" ? inner : inner.Select(v => -v).ToArray();
			case CShadeCall call when CShadeTypes.Named(call.Name) is { } type && CShadeTypes.IsVector(type):
				var components = new List<double>();
				foreach (CShadeExpression argument in call.Arguments)
				{
					IReadOnlyList<double>? part = Literal(argument);
					if (part is null)
					{
						return null;
					}
					components.AddRange(part);
				}
				int size = CShadeTypes.Components(type);
				return components.Count == 1 ? Enumerable.Repeat(components[0], size).ToArray() : components;
			default:
				return null;
		}
	}

	private void CheckFunction(CShadeFunction function)
	{
		if (function.ReturnType == EShadeType.Void)
		{
			Error(function, $"'{function.Name}' returns nothing: with no out parameters, a function that returns nothing does nothing");
		}
		else if (function.ReturnType == EShadeType.Picture)
		{
			Error(function, "a function may not return a picture");
		}
		_function = function;
		_pixelInputs = new HashSet<string>(StringComparer.Ordinal);
		_scopes.Add(new Dictionary<string, CShadeSymbol>(StringComparer.Ordinal));
		foreach (CShadeParameter parameter in function.Parameters)
		{
			if (parameter.Type is EShadeType.Void or EShadeType.Picture)
			{
				Error(parameter, $"a parameter may not be {Name(parameter.Type)}");
				continue;
			}
			Declare(new CShadeSymbol(parameter.Name, EShadeSymbolKind.Parameter, parameter.Type, parameter.Line, parameter.Column),
				parameter, false);
		}
		CheckBlock(function.Body, newScope: false);
		_scopes.RemoveAt(_scopes.Count - 1);
		if (function.ReturnType != EShadeType.Void && !Returns(function.Body))
		{
			Error(function.Body.EndLine, 1, $"not every path of '{function.Name}' returns a value");
		}
		_result.PixelInputs[function] = PixelInputNames.Where(_pixelInputs.Contains).ToList();
		_result.Costs[function] = Cost(function.Body);
		_function = null;
		Declare(new CShadeSymbol(function.Name, EShadeSymbolKind.Function, function.ReturnType, function.Line, function.Column)
			{ Function = function }, function, true);
	}

	private static bool Returns(CShadeStatement statement) => statement switch
	{
		CShadeReturn => true,
		CShadeBlock block => block.Statements.Any(Returns),
		CShadeIf { Otherwise: not null } branch => Returns(branch.Then) && Returns(branch.Otherwise),
		_ => false,
	};

	// Statements.

	private void CheckBlock(CShadeBlock block, bool newScope = true)
	{
		if (newScope)
		{
			_scopes.Add(new Dictionary<string, CShadeSymbol>(StringComparer.Ordinal));
		}
		foreach (CShadeStatement statement in block.Statements)
		{
			CheckStatement(statement);
		}
		if (newScope)
		{
			_scopes.RemoveAt(_scopes.Count - 1);
		}
	}

	private void CheckStatement(CShadeStatement statement)
	{
		switch (statement)
		{
			case CShadeBlock block:
				CheckBlock(block);
				break;
			case CShadeDeclaration declaration:
				CheckDeclaration(declaration, global: false);
				break;
			case CShadeExpressionStatement expression:
				Visit(expression.Expression, statement: true);
				if (expression.Expression is not (CShadeAssign or CShadeUnary { Operator: "++" or "--" }))
				{
					Warn(expression, "this statement does nothing: what it works out is not kept");
				}
				break;
			case CShadeIf branch:
				Condition(branch.Condition, "an if");
				CheckScoped(branch.Then);
				if (branch.Otherwise is not null)
				{
					CheckScoped(branch.Otherwise);
				}
				break;
			case CShadeFor loop:
				CheckFor(loop);
				break;
			case CShadeReturn ret:
				CheckReturn(ret);
				break;
			case CShadeJump jump:
				if (_loopDepth == 0)
				{
					Error(jump, $"'{jump.Keyword}' outside a loop");
				}
				break;
		}
	}

	/// <summary>A branch's or a loop's body, in a scope of its own even where it is one statement.</summary>
	private void CheckScoped(CShadeStatement statement)
	{
		_scopes.Add(new Dictionary<string, CShadeSymbol>(StringComparer.Ordinal));
		CheckStatement(statement);
		_scopes.RemoveAt(_scopes.Count - 1);
	}

	private void Condition(CShadeExpression condition, string what)
	{
		EShadeType type = Visit(condition);
		if (type != EShadeType.Error && type != EShadeType.Bool)
		{
			Error(condition, $"the condition of {what} is {Name(type)}, not bool: compare it, x > 0.0");
		}
	}

	private void CheckReturn(CShadeReturn ret)
	{
		EShadeType expected = _function?.ReturnType ?? EShadeType.Error;
		if (ret.Value is null)
		{
			if (expected != EShadeType.Void)
			{
				Error(ret, $"'{_function?.Name}' returns {Name(expected)}: return a value");
			}
			return;
		}
		EShadeType type = Visit(ret.Value);
		if (type != EShadeType.Error && expected is not (EShadeType.Error or EShadeType.Void) && !CShadeTypes.Same(type, expected))
		{
			Error(ret.Value, $"'{_function?.Name}' returns {Name(expected)}, and this is {Name(type)}");
		}
	}

	private void CheckDeclaration(CShadeDeclaration declaration, bool global)
	{
		if (declaration.Type is EShadeType.Void or EShadeType.Picture)
		{
			Error(declaration, declaration.Type == EShadeType.Picture
				? "a picture is a param, 'param picture name;', not a value of code"
				: "a value may not be void");
			return;
		}
		foreach (CShadeDeclarator declarator in declaration.Declarators)
		{
			IReadOnlyList<double>? value = null;
			if (declarator.Initialiser is not null)
			{
				EShadeType type = Visit(declarator.Initialiser);
				if (type != EShadeType.Error && !CShadeTypes.Same(type, declaration.Type))
				{
					Error(declarator.Initialiser, $"'{declarator.Name}' is {Name(declaration.Type)} and is given {Name(type)}");
				}
				if (declaration.IsConst)
				{
					if (!IsConstant(declarator.Initialiser))
					{
						Error(declarator.Initialiser,
							$"the const '{declarator.Name}' is given what is not constant: numbers, consts, operators and GLSL's functions only");
					}
					else
					{
						value = Evaluate(declarator.Initialiser);
					}
				}
			}
			else if (declaration.IsConst)
			{
				Error(declarator, $"the const '{declarator.Name}' needs a value");
			}
			var symbol = new CShadeSymbol(declarator.Name,
				declaration.IsConst ? EShadeSymbolKind.Constant : EShadeSymbolKind.Local, declaration.Type, declarator.Line,
				declarator.Column) { Value = value };
			Declare(symbol, declarator, global);
		}
	}

	private void CheckFor(CShadeFor loop)
	{
		_scopes.Add(new Dictionary<string, CShadeSymbol>(StringComparer.Ordinal));
		CShadeSymbol? index = null;
		int? start = null;
		if (loop.Init is CShadeDeclaration { IsConst: false, Type: EShadeType.Int, Declarators.Count: 1 } init
			&& init.Declarators[0].Initialiser is { } first)
		{
			EShadeType type = Visit(first);
			start = ConstantInt(first);
			if (type == EShadeType.Int && start is not null)
			{
				CShadeDeclarator declarator = init.Declarators[0];
				index = new CShadeSymbol(declarator.Name, EShadeSymbolKind.LoopIndex, EShadeType.Int, declarator.Line, declarator.Column);
				if (!Declare(index, declarator, false))
				{
					index = null;
				}
			}
		}
		if (index is null)
		{
			if (loop.Init is not null && start is null)
			{
				CheckStatement(loop.Init);
			}
			Error(loop.Init ?? (CShadeNode)loop,
				"the loop rule: a for begins by declaring one int index with a constant value, for (int i = 0; ...)");
		}
		int? bound = null;
		string? comparison = null;
		if (loop.Condition is not null)
		{
			Visit(loop.Condition);
		}
		if (index is not null)
		{
			if (loop.Condition is CShadeBinary { Operator: "<" or "<=" or ">" or ">=" or "==" or "!=" } test)
			{
				if (IsIndex(test.Left, index) && ConstantInt(test.Right) is { } right)
				{
					bound = right;
					comparison = test.Operator;
				}
				else if (IsIndex(test.Right, index) && ConstantInt(test.Left) is { } left)
				{
					bound = left;
					comparison = Mirror(test.Operator);
				}
			}
			if (comparison is null)
			{
				Error(loop.Condition is null ? loop : Start(loop.Condition),
					$"the loop rule: the condition compares the index with a constant, {index.Name} < 4");
			}
		}
		int? step = index is null ? null : Step(loop.Step, index);
		if (index is not null && step is null)
		{
			Error(loop.Step is null ? loop : Start(loop.Step),
				$"the loop rule: the step is {index.Name}++, {index.Name}--, {index.Name} += a constant or {index.Name} -= a constant");
		}
		_loopDepth++;
		CheckScoped(loop.Body);
		_loopDepth--;
		_scopes.RemoveAt(_scopes.Count - 1);
		if (start is not null && comparison is not null && step is not null && bound is not null)
		{
			int turns = Turns(start.Value, comparison, bound.Value, step.Value);
			if (turns > TurnBudget)
			{
				Error(loop, $"this loop turns more than {TurnBudget} times, or never ends");
				_loopOverBudget = true;
			}
			_result.LoopTurns[loop] = turns;
		}
	}

	/// <summary>Where an expression begins as written: its leftmost piece, not its operator.</summary>
	private static CShadeNode Start(CShadeExpression expression) => expression switch
	{
		CShadeBinary binary => Start(binary.Left),
		CShadeAssign assign => Start(assign.Target),
		CShadeConditional conditional => Start(conditional.Condition),
		CShadeSwizzle swizzle => Start(swizzle.Target),
		CShadeIndex index => Start(index.Target),
		CShadeUnary { Postfix: true } unary => Start(unary.Operand),
		_ => expression,
	};

	private bool IsIndex(CShadeExpression expression, CShadeSymbol index) =>
		expression is CShadeName name && _result.Names.TryGetValue(name, out CShadeSymbol? symbol) && symbol == index;

	private static string Mirror(string op) => op switch
	{
		"<" => ">",
		"<=" => ">=",
		">" => "<",
		">=" => "<=",
		_ => op,
	};

	/// <summary>The step of a loop by the rule, its amount; null where it is not one the rule allows.</summary>
	private int? Step(CShadeExpression? step, CShadeSymbol index)
	{
		CShadeName? name = null;
		int? amount = null;
		switch (step)
		{
			case CShadeUnary { Operator: "++" or "--" } unary when unary.Operand is CShadeName n:
				name = n;
				amount = unary.Operator == "++" ? 1 : -1;
				break;
			case CShadeAssign { Operator: "+=" or "-=" } assign when assign.Target is CShadeName n:
				Visit(assign.Value);
				int? by = ConstantInt(assign.Value);
				if (by is not null && by != 0)
				{
					name = n;
					amount = assign.Operator == "+=" ? by : -by;
				}
				break;
		}
		if (name is null || name.Name != index.Name)
		{
			return null;
		}
		_result.Names[name] = index;
		_result.Types[name] = EShadeType.Int;
		_result.Types[step!] = EShadeType.Int;
		return amount;
	}

	private static int Turns(int start, string comparison, int bound, int step)
	{
		int turns = 0;
		long i = start;
		while (turns <= TurnBudget && comparison switch
		{
			"<" => i < bound,
			"<=" => i <= bound,
			">" => i > bound,
			">=" => i >= bound,
			"==" => i == bound,
			_ => i != bound,
		})
		{
			turns++;
			i += step;
		}
		return turns;
	}

	// Constants.

	private bool IsConstant(CShadeExpression expression) => expression switch
	{
		CShadeLiteral => true,
		CShadeName name => _result.Names.TryGetValue(name, out CShadeSymbol? symbol) && symbol.Kind == EShadeSymbolKind.Constant,
		CShadeUnary { Operator: not ("++" or "--") } unary => IsConstant(unary.Operand),
		CShadeBinary binary => IsConstant(binary.Left) && IsConstant(binary.Right),
		CShadeConditional conditional => IsConstant(conditional.Condition) && IsConstant(conditional.Then) && IsConstant(conditional.Otherwise),
		CShadeSwizzle swizzle => IsConstant(swizzle.Target),
		CShadeCall call => _result.Calls.TryGetValue(call, out CShadeCallTarget? target)
			&& (target.Kind == EShadeCallKind.Constructor
				|| target.Kind == EShadeCallKind.BuiltIn && target.BuiltIn!.Capability == CShadeBuiltIns.Language)
			&& call.Arguments.All(IsConstant),
		_ => false,
	};

	private int? ConstantInt(CShadeExpression expression)
	{
		if (!_result.Types.TryGetValue(expression, out EShadeType type) || type != EShadeType.Int || !IsConstant(expression))
		{
			return null;
		}
		IReadOnlyList<double>? value = Evaluate(expression);
		return value is { Count: 1 } && value[0] is >= int.MinValue and <= int.MaxValue ? (int)value[0] : null;
	}

	/// <summary>A constant's value where arithmetic on numbers and consts works it out; null where it does not.</summary>
	private IReadOnlyList<double>? Evaluate(CShadeExpression expression)
	{
		switch (expression)
		{
			case CShadeLiteral literal:
				return Literal(literal);
			case CShadeName name:
				return _result.Names.TryGetValue(name, out CShadeSymbol? symbol) ? symbol.Value : null;
			case CShadeUnary { Operator: "-" or "+" } unary:
				IReadOnlyList<double>? operand = Evaluate(unary.Operand);
				return operand is null || unary.Operator == "+" ? operand : operand.Select(v => -v).ToArray();
			case CShadeBinary { Operator: "+" or "-" or "*" or "/" } binary:
				IReadOnlyList<double>? left = Evaluate(binary.Left);
				IReadOnlyList<double>? right = Evaluate(binary.Right);
				if (left is not { Count: 1 } || right is not { Count: 1 })
				{
					return null;
				}
				bool whole = _result.Types.TryGetValue(binary, out EShadeType type) && type == EShadeType.Int;
				double a = left[0];
				double b = right[0];
				if (binary.Operator == "/" && b == 0)
				{
					return null;
				}
				double result = binary.Operator switch
				{
					"+" => a + b,
					"-" => a - b,
					"*" => a * b,
					_ => whole ? Math.Truncate(a / b) : a / b,
				};
				return new[] { result };
			case CShadeCall call when CShadeTypes.Named(call.Name) is { } named && named != EShadeType.Picture:
				var components = new List<double>();
				foreach (CShadeExpression argument in call.Arguments)
				{
					IReadOnlyList<double>? part = Evaluate(argument);
					if (part is null)
					{
						return null;
					}
					components.AddRange(part);
				}
				if (CShadeTypes.IsScalar(named))
				{
					return components.Count == 0 ? null : new[] { named == EShadeType.Int ? Math.Truncate(components[0]) : components[0] };
				}
				int size = CShadeTypes.Components(named);
				return components.Count == 1 && CShadeTypes.IsVector(named) ? Enumerable.Repeat(components[0], size).ToArray()
					: components.Count == size ? components : null;
			default:
				return null;
		}
	}

	// Expressions.

	private EShadeType Visit(CShadeExpression expression, bool statement = false)
	{
		EShadeType type = VisitInner(expression, statement);
		_result.Types[expression] = type;
		return type;
	}

	private EShadeType VisitInner(CShadeExpression expression, bool statement)
	{
		switch (expression)
		{
			case CShadeLiteral literal:
				return literal.Type;
			case CShadeName name:
				return VisitName(name);
			case CShadeUnary unary:
				return VisitUnary(unary, statement);
			case CShadeBinary binary:
				return VisitBinary(binary);
			case CShadeAssign assign:
				return VisitAssign(assign, statement);
			case CShadeConditional conditional:
				return VisitConditional(conditional);
			case CShadeCall call:
				return VisitCall(call);
			case CShadeSwizzle swizzle:
				return VisitSwizzle(swizzle);
			case CShadeIndex index:
				Visit(index.Target);
				Visit(index.Index);
				Error(index, "indexing is not in the language: a vector's component is a swizzle, v.x");
				return EShadeType.Error;
			default:
				return EShadeType.Error;
		}
	}

	private void UseBuiltIn(CShadeBuiltIn builtIn, CShadeNode at)
	{
		if (!builtIn.Available)
		{
			Error(at, $"'{builtIn.Name}' is reserved and not yet available: it belongs to kind group, which is not built");
			return;
		}
		if (builtIn.Version > _file.Version)
		{
			Error(at, $"'{builtIn.Name}' is in shade {builtIn.Version}; this file is shade {_file.Version}");
			return;
		}
		if (builtIn.Screen && !_file.ReadsScreen)
		{
			Error(at, $"'{builtIn.Name}' reads the screen: only a file whose head says 'reads screen;' may use it");
			return;
		}
		_result.UsedBuiltIns.Add(builtIn.Name);
		if (PixelInputNames.Contains(builtIn.Name))
		{
			_pixelInputs.Add(builtIn.Name);
		}
	}

	private EShadeType VisitName(CShadeName name)
	{
		CShadeSymbol? symbol = Find(name.Name);
		if (symbol is not null)
		{
			symbol.Used = true;
			_result.Names[name] = symbol;
			if (symbol.Kind == EShadeSymbolKind.Function)
			{
				Error(name, $"'{name.Name}' is a function: call it, {name.Name}(...)");
				return EShadeType.Error;
			}
			if (symbol.Type == EShadeType.Picture)
			{
				string read = symbol.Blurred ? $"{name.Name}(uv, 2.0)" : $"{name.Name}(uv)";
				Error(name, $"'{name.Name}' is a picture: it is read by calling it, {read}");
				return EShadeType.Error;
			}
			return symbol.Type;
		}
		CShadeBuiltIn? builtIn = CShadeBuiltIns.Find(name.Name);
		if (builtIn is not null)
		{
			if (builtIn.Kind == EShadeBuiltInKind.Function)
			{
				Error(name, $"'{name.Name}' is a built-in function: call it, {name.Name}(...)");
				return EShadeType.Error;
			}
			UseBuiltIn(builtIn, name);
			_result.Names[name] = new CShadeSymbol(name.Name, EShadeSymbolKind.Input, builtIn.Type, 0, 0) { BuiltIn = builtIn };
			return builtIn.Type;
		}
		Error(name, NotDeclared(name.Name, "used"));
		return EShadeType.Error;
	}

	private string NotDeclared(string name, string how)
	{
		if (_declaredLater.TryGetValue(name, out int line))
		{
			return $"'{name}' is declared at line {line}, after it is {how}: declare it first";
		}
		if (CShadeReservedWords.GlslFunctions.Contains(name))
		{
			return $"'{name}' is one of GLSL's functions the language does not have";
		}
		return $"'{name}' is not declared";
	}

	private EShadeType VisitUnary(CShadeUnary unary, bool statement)
	{
		EShadeType operand = Visit(unary.Operand);
		if (operand == EShadeType.Error)
		{
			return EShadeType.Error;
		}
		switch (unary.Operator)
		{
			case "-":
			case "+":
				if (operand is EShadeType.Bool)
				{
					Error(unary, $"'{unary.Operator}' is a number's, not a bool's");
					return EShadeType.Error;
				}
				return operand;
			case "!":
				if (operand != EShadeType.Bool)
				{
					Error(unary, $"'!' is a bool's, and this is {Name(operand)}");
					return EShadeType.Error;
				}
				return EShadeType.Bool;
			case "~":
				Error(unary, "the bitwise operators are not in the language");
				return EShadeType.Error;
			default:
				if (!statement)
				{
					Error(unary, $"'{unary.Operator}' stands as a statement of its own, not within an expression");
				}
				if (operand == EShadeType.Bool)
				{
					Error(unary, $"'{unary.Operator}' is a number's, not a bool's");
					return EShadeType.Error;
				}
				Assignable(unary.Operand);
				return operand;
		}
	}

	private static readonly HashSet<string> Bitwise = new(StringComparer.Ordinal) { "&", "|", "^", "<<", ">>" };

	private EShadeType VisitBinary(CShadeBinary binary)
	{
		EShadeType left = Visit(binary.Left);
		EShadeType right = Visit(binary.Right);
		if (Bitwise.Contains(binary.Operator))
		{
			Error(binary, $"'{binary.Operator}': the bitwise operators are not in the language");
			return EShadeType.Error;
		}
		if (binary.Operator == "%")
		{
			Error(binary, "'%' is not in the language: mod(x, y) on floats");
			return EShadeType.Error;
		}
		if (left == EShadeType.Error || right == EShadeType.Error)
		{
			return EShadeType.Error;
		}
		switch (binary.Operator)
		{
			case "&&":
			case "||":
			case "^^":
				if (left != EShadeType.Bool || right != EShadeType.Bool)
				{
					Error(binary, $"'{binary.Operator}' joins two bools, and these are {Name(left)} and {Name(right)}");
					return EShadeType.Error;
				}
				return EShadeType.Bool;
			case "==":
			case "!=":
				if (!CShadeTypes.Same(left, right))
				{
					Error(binary, $"'{binary.Operator}' compares two of one type, and these are {Name(left)} and {Name(right)}");
					return EShadeType.Error;
				}
				return EShadeType.Bool;
			case "<":
			case ">":
			case "<=":
			case ">=":
				if (left != right || left is not (EShadeType.Int or EShadeType.Float))
				{
					Error(binary, $"'{binary.Operator}' compares two ints or two floats, and these are {Name(left)} and {Name(right)}");
					return EShadeType.Error;
				}
				return EShadeType.Bool;
			default:
				EShadeType? result = Arithmetic(binary.Operator, left, right);
				if (result is null)
				{
					Error(binary, ArithmeticMessage(binary.Operator, left, right));
					return EShadeType.Error;
				}
				return result.Value;
		}
	}

	/// <summary>GLSL's arithmetic on two types, with no conversion: the type it gives, or null where it has none.</summary>
	private static EShadeType? Arithmetic(string op, EShadeType left, EShadeType right)
	{
		EShadeType a = CShadeTypes.Plain(left);
		EShadeType b = CShadeTypes.Plain(right);
		if (a is EShadeType.Bool or EShadeType.Picture or EShadeType.Void || b is EShadeType.Bool or EShadeType.Picture or EShadeType.Void)
		{
			return null;
		}
		if (a == EShadeType.Int || b == EShadeType.Int)
		{
			return a == EShadeType.Int && b == EShadeType.Int ? EShadeType.Int : null;
		}
		if (a == b)
		{
			return a;
		}
		if (a == EShadeType.Float)
		{
			return b;
		}
		if (b == EShadeType.Float)
		{
			return a;
		}
		if (op == "*")
		{
			if (CShadeTypes.IsVector(a) && CShadeTypes.IsMatrix(b) && CShadeTypes.Components(a) == CShadeTypes.Side(b))
			{
				return a;
			}
			if (CShadeTypes.IsMatrix(a) && CShadeTypes.IsVector(b) && CShadeTypes.Side(a) == CShadeTypes.Components(b))
			{
				return b;
			}
		}
		return null;
	}

	private static string ArithmeticMessage(string op, EShadeType left, EShadeType right)
	{
		if (left == EShadeType.Int && right == EShadeType.Float || left == EShadeType.Float && right == EShadeType.Int)
		{
			return $"'{op}' between int and float: there is no conversion unless written - float(n), or 1.0 for 1";
		}
		return $"'{op}' does not take {Name(left)} and {Name(right)}";
	}

	private EShadeType VisitAssign(CShadeAssign assign, bool statement)
	{
		if (!statement)
		{
			Error(assign, "an assignment stands as a statement of its own, not within an expression");
		}
		EShadeType target = Visit(assign.Target);
		EShadeType value = Visit(assign.Value);
		bool assignable = Assignable(assign.Target);
		if (assign.Operator is "%=" or "&=" or "|=" or "^=" or "<<=" or ">>=")
		{
			Error(assign, $"'{assign.Operator}' is not in the language");
			return EShadeType.Error;
		}
		if (target == EShadeType.Error || value == EShadeType.Error || !assignable)
		{
			return EShadeType.Error;
		}
		if (assign.Operator == "=")
		{
			if (!CShadeTypes.Same(target, value))
			{
				Error(assign, $"{Name(value)} is assigned to {Name(target)}");
				return EShadeType.Error;
			}
			return target;
		}
		string op = assign.Operator[..1];
		EShadeType? result = Arithmetic(op, target, value);
		if (result is null)
		{
			Error(assign, ArithmeticMessage(op, target, value));
			return EShadeType.Error;
		}
		if (!CShadeTypes.Same(result.Value, target))
		{
			Error(assign, $"'{assign.Operator}' would make {Name(target)} a {Name(result.Value)}");
			return EShadeType.Error;
		}
		return target;
	}

	/// <summary>Whether an expression may be assigned: a local or a parameter of the function, or a swizzle of one.</summary>
	private bool Assignable(CShadeExpression target)
	{
		CShadeExpression root = target;
		while (root is CShadeSwizzle swizzle)
		{
			if (swizzle.Fields.Distinct().Count() != swizzle.Fields.Length)
			{
				Error(swizzle, $"'.{swizzle.Fields}' names a component twice, and cannot be assigned");
				return false;
			}
			root = swizzle.Target;
		}
		if (root is not CShadeName name)
		{
			Error(target, "only a local or a parameter of the function can be assigned");
			return false;
		}
		if (!_result.Names.TryGetValue(name, out CShadeSymbol? symbol))
		{
			return false;
		}
		switch (symbol.Kind)
		{
			case EShadeSymbolKind.Local:
			case EShadeSymbolKind.Parameter:
				return true;
			case EShadeSymbolKind.LoopIndex:
				Error(name, $"the loop's index '{name.Name}' is assigned in its body: the loop rule forbids it");
				return false;
			case EShadeSymbolKind.Param:
				Error(name, $"'{name.Name}' is a param, which the material sets: copy it into a local to change it");
				return false;
			case EShadeSymbolKind.Constant:
				Error(name, $"'{name.Name}' is a const");
				return false;
			case EShadeSymbolKind.Input:
				Error(name, $"'{name.Name}' is a built-in input, and cannot be assigned");
				return false;
			default:
				Error(name, $"'{name.Name}' cannot be assigned");
				return false;
		}
	}

	private EShadeType VisitConditional(CShadeConditional conditional)
	{
		Condition(conditional.Condition, "'?'");
		EShadeType then = Visit(conditional.Then);
		EShadeType otherwise = Visit(conditional.Otherwise);
		if (then == EShadeType.Error || otherwise == EShadeType.Error)
		{
			return EShadeType.Error;
		}
		if (!CShadeTypes.Same(then, otherwise))
		{
			Error(conditional, $"the two sides of '?' are {Name(then)} and {Name(otherwise)}: they are one type");
			return EShadeType.Error;
		}
		return then;
	}

	private EShadeType VisitSwizzle(CShadeSwizzle swizzle)
	{
		EShadeType target = Visit(swizzle.Target);
		if (target == EShadeType.Error)
		{
			return EShadeType.Error;
		}
		if (!CShadeTypes.IsVector(target))
		{
			Error(swizzle, $"'.{swizzle.Fields}': a swizzle picks a vector's components, and this is {Name(target)}");
			return EShadeType.Error;
		}
		int size = CShadeTypes.Components(target);
		string[] sets = { "xyzw", "rgba", "stpq" };
		string? set = sets.FirstOrDefault(s => swizzle.Fields.All(c => s.IndexOf(c) >= 0));
		if (swizzle.Fields.Length is < 1 or > 4 || set is null)
		{
			Error(swizzle, $"'.{swizzle.Fields}' is not a swizzle: one to four of xyzw, of rgba or of stpq, not mixed");
			return EShadeType.Error;
		}
		if (swizzle.Fields.Any(c => set.IndexOf(c) >= size))
		{
			Error(swizzle, $"'.{swizzle.Fields}' reaches past a {Name(target)}'s {size} components");
			return EShadeType.Error;
		}
		return CShadeTypes.Vector(swizzle.Fields.Length);
	}

	private EShadeType VisitCall(CShadeCall call)
	{
		var arguments = call.Arguments.Select(a => Visit(a)).ToList();
		EShadeType? constructed = CShadeTypes.Named(call.Name);
		if (constructed is not null and not EShadeType.Picture)
		{
			return Construct(call, constructed.Value, arguments);
		}
		if (_function is not null && call.Name == _function.Name)
		{
			Error(call, $"'{call.Name}' calls itself: recursion is not in the language");
			return EShadeType.Error;
		}
		CShadeSymbol? symbol = Find(call.Name);
		if (symbol is not null)
		{
			symbol.Used = true;
			if (symbol.Kind == EShadeSymbolKind.Function)
			{
				return CallFunction(call, symbol.Function!, arguments);
			}
			if (symbol.Kind == EShadeSymbolKind.Param && symbol.Type == EShadeType.Picture)
			{
				return ReadPicture(call, symbol, arguments);
			}
			Error(call, $"'{call.Name}' is not a function");
			return EShadeType.Error;
		}
		CShadeBuiltIn? builtIn = CShadeBuiltIns.Find(call.Name);
		if (builtIn is null)
		{
			Error(call, NotDeclared(call.Name, "called"));
			return EShadeType.Error;
		}
		if (builtIn.Kind == EShadeBuiltInKind.Input)
		{
			Error(call, $"'{call.Name}' is a built-in input, not a function");
			return EShadeType.Error;
		}
		if (arguments.Contains(EShadeType.Error))
		{
			return EShadeType.Error;
		}
		EShadeType? returns = Resolve(builtIn, arguments);
		if (returns is null)
		{
			Error(call, $"no form of '{call.Name}' takes ({string.Join(", ", arguments.Select(Name))}): " +
				$"{(builtIn.Signatures.Count == 1 ? "its form is" : "its forms are")} " +
				string.Join(", ", builtIn.Signatures.Select(s => $"{s.Returns} {call.Name}({string.Join(", ", s.Parameters)})")));
			return EShadeType.Error;
		}
		UseBuiltIn(builtIn, call);
		_result.Calls[call] = new CShadeCallTarget(EShadeCallKind.BuiltIn, returns.Value, arguments, BuiltIn: builtIn);
		return returns.Value;
	}

	private static EShadeType? Resolve(CShadeBuiltIn builtIn, IReadOnlyList<EShadeType> arguments)
	{
		foreach (CShadeSignature form in builtIn.Signatures)
		{
			if (form.Parameters.Count != arguments.Count)
			{
				continue;
			}
			EShadeType? gen = null;
			bool fits = true;
			for (int i = 0; i < arguments.Count && fits; i++)
			{
				EShadeType argument = CShadeTypes.Plain(arguments[i]);
				if (form.Parameters[i] == CShadeSignature.GenType)
				{
					gen ??= CShadeTypes.IsFloating(argument) ? argument : null;
					fits = gen == argument;
				}
				else
				{
					fits = CShadeTypes.Named(form.Parameters[i]) == argument;
				}
			}
			if (fits)
			{
				return form.Returns == CShadeSignature.GenType ? gen ?? EShadeType.Error : CShadeTypes.Named(form.Returns);
			}
		}
		return null;
	}

	private EShadeType CallFunction(CShadeCall call, CShadeFunction function, IReadOnlyList<EShadeType> arguments)
	{
		if (arguments.Count != function.Parameters.Count)
		{
			Error(call, $"'{call.Name}' takes {function.Parameters.Count} and is given {arguments.Count}");
			return EShadeType.Error;
		}
		for (int i = 0; i < arguments.Count; i++)
		{
			if (arguments[i] != EShadeType.Error && !CShadeTypes.Same(arguments[i], function.Parameters[i].Type))
			{
				Error(call.Arguments[i], $"'{function.Parameters[i].Name}' of '{call.Name}' is {Name(function.Parameters[i].Type)}, " +
					$"and is given {Name(arguments[i])}");
				return EShadeType.Error;
			}
		}
		if (_result.PixelInputs.TryGetValue(function, out IReadOnlyList<string>? inputs))
		{
			_pixelInputs.UnionWith(inputs);
		}
		_result.Calls[call] = new CShadeCallTarget(EShadeCallKind.Function, function.ReturnType, arguments, Function: function);
		return function.ReturnType;
	}

	private EShadeType ReadPicture(CShadeCall call, CShadeSymbol picture, IReadOnlyList<EShadeType> arguments)
	{
		bool fits = picture.Blurred
			? arguments.Count == 2 && arguments[0] == EShadeType.Vec2 && arguments[1] == EShadeType.Float
			: arguments.Count == 1 && arguments[0] == EShadeType.Vec2;
		if (!fits)
		{
			if (!arguments.Contains(EShadeType.Error))
			{
				Error(call, picture.Blurred
					? $"'{call.Name}' is read at a place and a blur: {call.Name}(vec2, float)"
					: $"'{call.Name}' is read at a place: {call.Name}(vec2)");
			}
			return EShadeType.Error;
		}
		_result.Calls[call] = new CShadeCallTarget(picture.Blurred ? EShadeCallKind.PictureBlurred : EShadeCallKind.Picture,
			EShadeType.Vec4, arguments, Param: picture.Param);
		return EShadeType.Vec4;
	}

	private EShadeType Construct(CShadeCall call, EShadeType type, IReadOnlyList<EShadeType> arguments)
	{
		if (arguments.Contains(EShadeType.Error))
		{
			return EShadeType.Error;
		}
		string name = call.Name;
		if (type is EShadeType.Void or EShadeType.Picture)
		{
			Error(call, $"there is no value of {name} to make");
			return EShadeType.Error;
		}
		if (CShadeTypes.IsScalar(type))
		{
			if (arguments.Count != 1 || !CShadeTypes.IsScalar(arguments[0]))
			{
				Error(call, $"{name}(...) takes one int, float or bool");
				return EShadeType.Error;
			}
		}
		else if (arguments.Any(a => a == EShadeType.Bool))
		{
			Error(call, $"{name}(...) takes numbers, not bools");
			return EShadeType.Error;
		}
		else if (CShadeTypes.IsVector(type))
		{
			int size = CShadeTypes.Components(type);
			int given = arguments.Sum(CShadeTypes.Components);
			bool splat = arguments.Count == 1 && CShadeTypes.IsScalar(arguments[0]);
			if (arguments.Any(CShadeTypes.IsMatrix) || !splat && given != size)
			{
				Error(call, $"{name} takes {size} components, or one number for all, and is given {given}" +
					(arguments.Count == 1 && given > size ? $": pick them with a swizzle, .{"xyzw"[..size]}" : ""));
				return EShadeType.Error;
			}
		}
		else
		{
			// GLSL takes any mix of numbers and vectors that comes to the count; Godot does not, so the language takes
			// the forms both read alike: one number, its columns, or all its numbers.
			int side = CShadeTypes.Side(type);
			EShadeType column = CShadeTypes.Vector(side);
			bool fits = arguments.Count == 1 && CShadeTypes.IsScalar(arguments[0])
				|| arguments.Count == side && arguments.All(a => CShadeTypes.Plain(a) == column)
				|| arguments.Count == side * side && arguments.All(CShadeTypes.IsScalar);
			if (!fits)
			{
				Error(call, $"{name} is made from one number for its diagonal, its {side} columns " +
					$"({CShadeTypes.Name(column)}), or its {side * side} numbers");
				return EShadeType.Error;
			}
		}
		_result.Calls[call] = new CShadeCallTarget(EShadeCallKind.Constructor, type, arguments);
		return type;
	}

	// Costs.

	private CShadeCost Cost(CShadeStatement statement)
	{
		switch (statement)
		{
			case CShadeBlock block:
				CShadeCost total = default;
				foreach (CShadeStatement inner in block.Statements)
				{
					total += Cost(inner);
				}
				return total;
			case CShadeDeclaration declaration:
				CShadeCost sum = default;
				foreach (CShadeDeclarator declarator in declaration.Declarators)
				{
					if (declarator.Initialiser is not null)
					{
						sum += Cost(declarator.Initialiser);
					}
				}
				return sum;
			case CShadeExpressionStatement expression:
				return Cost(expression.Expression);
			case CShadeIf branch:
				return Cost(branch.Condition) + CShadeCost.Max(Cost(branch.Then), branch.Otherwise is null ? default : Cost(branch.Otherwise));
			case CShadeFor loop:
				int turns = _result.LoopTurns.TryGetValue(loop, out int counted) ? counted : 0;
				return Cost(loop.Body).Looped(turns);
			case CShadeReturn ret:
				return ret.Value is null ? default : Cost(ret.Value);
			default:
				return default;
		}
	}

	private CShadeCost Cost(CShadeExpression expression)
	{
		switch (expression)
		{
			case CShadeUnary unary:
				return Cost(unary.Operand);
			case CShadeBinary binary:
				return Cost(binary.Left) + Cost(binary.Right);
			case CShadeAssign assign:
				return Cost(assign.Target) + Cost(assign.Value);
			case CShadeConditional conditional:
				return Cost(conditional.Condition) + CShadeCost.Max(Cost(conditional.Then), Cost(conditional.Otherwise));
			case CShadeSwizzle swizzle:
				return Cost(swizzle.Target);
			case CShadeIndex index:
				return Cost(index.Target) + Cost(index.Index);
			case CShadeCall call:
				CShadeCost cost = default;
				foreach (CShadeExpression argument in call.Arguments)
				{
					cost += Cost(argument);
				}
				if (_result.Calls.TryGetValue(call, out CShadeCallTarget? target))
				{
					if (target.Kind is EShadeCallKind.Picture or EShadeCallKind.PictureBlurred
						|| target.Kind == EShadeCallKind.BuiltIn && Reading.Contains(target.BuiltIn!.Name))
					{
						cost += new CShadeCost(0, 1);
					}
					else if (target.Kind == EShadeCallKind.Function && _result.Costs.TryGetValue(target.Function!, out CShadeCost callee))
					{
						cost += callee;
					}
				}
				return cost;
			default:
				return default;
		}
	}
}
