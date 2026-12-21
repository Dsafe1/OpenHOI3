using System.Collections.Generic;
using OpenHOI3.Content.Ui.Schema;
using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Content.Ui.Registry;

/// <summary>
/// A function an expression may call (<c>docs/mechanics/uilanguage.md</c>, section 7): what each argument must come to,
/// what it comes to, and - for <c>min</c> and <c>max</c> - that it takes as many as given past the first two.
/// </summary>
public sealed record CUiFunction(string Name, IReadOnlyList<EUiExprType> Arguments, EUiExprType Result) : CUiEntry(Name)
{
	/// <summary>Whether the last argument's type may be given any number of further times.</summary>
	public bool MoreOfLast { get; init; }
}
