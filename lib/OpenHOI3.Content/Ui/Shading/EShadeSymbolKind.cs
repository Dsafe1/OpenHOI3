namespace OpenHOI3.Content.Ui.Shading;

/// <summary>What a name in a <c>.shade</c> file stands for.</summary>
public enum EShadeSymbolKind
{
	/// <summary>A <c>param</c>: what a material, a layer or a state sets.</summary>
	Param,
	/// <summary>A <c>const</c>, at the file's level or in a function.</summary>
	Constant,
	Local,
	/// <summary>A parameter of one of the file's functions.</summary>
	Parameter,
	/// <summary>A loop's index, which nothing in the loop may assign.</summary>
	LoopIndex,
	Function,
	/// <summary>A built-in input: <c>uv</c>, <c>hover</c>...</summary>
	Input,
}
