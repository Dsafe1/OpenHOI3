using System.Collections.Generic;

namespace OpenHOI3.Interface.Pedia;

/// <summary>A section of a page under its heading.</summary>
public sealed class CPediaSection
{
	public CPediaSection(string heading)
	{
		Heading = heading;
	}

	public string Heading { get; }

	public List<CPediaBlock> Blocks { get; } = new();

	public CPediaSection Text(List<CPediaRun> runs)
	{
		Blocks.Add(new CPediaBlock { Paragraph = runs });
		return this;
	}
}
