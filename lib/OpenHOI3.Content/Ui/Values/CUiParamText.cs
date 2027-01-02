using System;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Values;

/// <summary>
/// A template's value once its parameters are replaced (<c>docs/mechanics/uilanguage.md</c>, section 12.1): the text
/// <c>"$index$"</c> became <c>"01"</c>, read now as its key's type, as it would have been read had the file written it
/// so. Tried as a bare value first, then as a quoted one - the file's quotes went with the parameter - so that
/// <c>fill</c>, <c>@size.gap</c> and <c>"min(a, b)"</c> each read as they would written out. For
/// <c>Interface/Ui</c>'s instantiation of a template, which is where the value's key is first known for certain.
/// </summary>
public static class CUiParamText
{
	/// <summary>The value, or null with the fault in words; a figure out of range reported through <paramref name="problem"/>.</summary>
	public static CUiValue? Read(string text, CUiKey key, CUiRegistry registry, string file, int line, Action<string> problem,
		out string fault)
	{
		var read = new CUiRead(file, registry, problem);
		CUiValue? value = CUiValueReader.Read(new ClausewitzNode { Key = key.Name, Value = text, Line = line }, key, read, out fault);
		if (value is not null)
		{
			return value;
		}
		string bare = fault;
		value = CUiValueReader.Read(new ClausewitzNode { Key = key.Name, Value = text, IsQuoted = true, Line = line }, key, read, out fault);
		if (value is null)
		{
			fault = bare;
		}
		return value;
	}
}
