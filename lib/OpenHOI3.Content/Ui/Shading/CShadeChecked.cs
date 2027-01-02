using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Content.Ui.Shading;

/// <summary>
/// A <c>.shade</c> file as the checker found it: every problem, the reader's first, and - for a file with no error,
/// which alone may be written for a renderer - what the writer needs: each expression's type, what each name and each
/// call means, the built-ins each function reaches that are worked out per pixel (handed to it by the writer), the
/// capabilities and built-ins used, what <c>surface()</c> costs, and the node's own values packed.
/// </summary>
public sealed class CShadeChecked
{
	internal CShadeChecked(CShadeFile file)
	{
		File = file;
	}

	public CShadeFile File { get; }

	public List<CShadeProblem> Problems { get; } = new();

	/// <summary>Whether the file has no error and may be written for a renderer; warnings do not count.</summary>
	public bool Ok => Problems.All(p => p.IsWarning);

	public IEnumerable<CShadeProblem> Errors => Problems.Where(p => !p.IsWarning);

	public Dictionary<CShadeExpression, EShadeType> Types { get; } = new(ReferenceEqualityComparer.Instance);

	public Dictionary<CShadeName, CShadeSymbol> Names { get; } = new(ReferenceEqualityComparer.Instance);

	public Dictionary<CShadeCall, CShadeCallTarget> Calls { get; } = new(ReferenceEqualityComparer.Instance);

	/// <summary>Each loop's turns, worked out by the loop rule.</summary>
	public Dictionary<CShadeFor, int> LoopTurns { get; } = new(ReferenceEqualityComparer.Instance);

	/// <summary>
	/// For each function, the built-in inputs worked out per pixel - <c>uv</c>, <c>at</c>, <c>edge</c>, <c>base</c>,
	/// <c>screen_uv</c> - that it reads itself or through what it calls, in that order.
	/// </summary>
	public Dictionary<CShadeFunction, IReadOnlyList<string>> PixelInputs { get; } = new(ReferenceEqualityComparer.Instance);

	public Dictionary<CShadeFunction, CShadeCost> Costs { get; } = new(ReferenceEqualityComparer.Instance);

	/// <summary>Each param's default as numbers, where it has one that is not a token's.</summary>
	public Dictionary<CShadeParam, IReadOnlyList<double>> Defaults { get; } = new(ReferenceEqualityComparer.Instance);

	/// <summary>The built-ins the file uses, inputs and functions, by name.</summary>
	public HashSet<string> UsedBuiltIns { get; } = new(System.StringComparer.Ordinal);

	/// <summary>The capabilities the file leans on, <c>shade</c> always among them.</summary>
	public SortedSet<string> Capabilities { get; } = new(System.StringComparer.Ordinal);

	public CShadeFunction? Surface { get; internal set; }

	/// <summary>What <c>surface()</c> costs, through everything it calls.</summary>
	public CShadeCost Cost { get; internal set; }

	/// <summary>The params set for each node - by a layer or a state - as the checker was told.</summary>
	public HashSet<string> PerNode { get; } = new(System.StringComparer.Ordinal);

	/// <summary>The node's own values, packed into per-instance uniforms.</summary>
	public IReadOnlyList<CShadeInstanceValue> Instance { get; internal set; } = System.Array.Empty<CShadeInstanceValue>();

	/// <summary>How many per-instance uniforms <see cref="Instance"/> takes.</summary>
	public int InstanceSlots => CShadeInstancePacking.Slots(Instance);
}
