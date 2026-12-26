using System.Collections.Generic;

namespace OpenHOI3.Content.Ui.Shading;

/// <summary>What a call was found to call, and the types of its arguments as the checker worked them out.</summary>
public sealed record CShadeCallTarget(
	EShadeCallKind Kind,
	EShadeType Returns,
	IReadOnlyList<EShadeType> Arguments,
	CShadeFunction? Function = null,
	CShadeBuiltIn? BuiltIn = null,
	CShadeParam? Param = null);
