using System.Collections.Generic;
using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Content.Ui;

/// <summary>
/// A theme's ramp (<c>docs/mechanics/uilanguage.md</c>, section 13.3): a number made a colour by its stops, each a
/// figure and a colour, the colour between two mixed premultiplied. Named by a binding's <c>|ramp:name</c>.
/// </summary>
public sealed record CUiRamp(string Name, IReadOnlyList<(CUiValue At, CUiValue Colour)> Stops, int Line);
