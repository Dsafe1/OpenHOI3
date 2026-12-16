using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.MapCheck;

namespace OpenHOI3.Content.MapEdit;

/// <summary>Every palette number of terrain.bmp with what it stands for, as the editor has it now (<c>docs/mapeditor.md</c>, section 4).</summary>
public static class CMapColours
{
	public static List<CMapColour> Of(CMapCheckReport report)
	{
		CMapFacts facts = report.Facts;
		CTerrainReader.Definition definition = facts.Definition;
		int[] painted = Count(facts.TerrainBitmap);
		return Enumerable.Range(0, 256).Select(index =>
		{
			(CFilePlace place, string entry) = report.Sources.Paint(index);
			int category = definition.CategoryOfIndex[index];
			return new CMapColour((byte)index, entry, place.Line, category >= 0 ? definition.Categories[category] : null,
				definition.PriorityOfIndex is { } priorities ? priorities[index] : -1, facts.TerrainBitmap?.PaletteColour(index) ?? default, painted[index]);
		}).ToList();
	}

	/// <summary>How many pixels of an 8-bit picture have each number.</summary>
	public static int[] Count(CBitmapFile? picture)
	{
		var painted = new int[256];
		for (int row = 0; picture is not null && row < picture.Height; row++)
		{
			foreach (byte index in picture.StoredRow(row))
			{
				painted[index]++;
			}
		}
		return painted;
	}
}
