using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Windows;

namespace OpenHOI3.Tests.Lua;

/// <summary>
/// An interface of two elements under the mouse - a window and a text box on it - and two fonts, for a page that
/// inspects the interface to read and change: what <c>CInterfaceInspector</c> answers on a screen.
/// </summary>
public sealed class CFakeInterfaceInspector : IInterfaceInspector
{
	public readonly Dictionary<int, CInterfaceElement> Elements = new()
	{
		[1] = new CInterfaceElement(1, "topbar", "windowType", "interface/topbar.gui", 3, true, true, false, "", "", ""),
		[2] = new CInterfaceElement(2, "ic_number", "instantTextBoxType", "interface/topbar.gui", 40, false, true, true,
			"Arial12", "Arial12", "§G21§W/21\tand\nmore"),
	};

	public bool Held { get; set; }
	public int? Picked { get; set; }
	public bool Picking { get; private set; }

	public CInterfaceUnderMouse UnderMouse() => new(Held, Elements.Values.OrderBy(element => element.Id).ToList());

	public CInterfaceElement? Element(int id) => Elements.TryGetValue(id, out CInterfaceElement? element) ? element : null;

	public IReadOnlyList<CInterfaceFont> Fonts() => new[]
	{
		new CInterfaceFont("Arial12", false, "interface/core.gfx"),
		new CInterfaceFont("vic_22", true, ""),
	};

	public int SetFont(int id, string font, bool everyOfName)
	{
		if (Fonts().All(known => known.Name != font))
		{
			return -1;
		}
		if (!Elements.TryGetValue(id, out CInterfaceElement? element) || !element.HasFont)
		{
			return 0;
		}
		Elements[id] = element with { Font = font };
		return 1;
	}

	public int Restore()
	{
		int restored = 0;
		foreach (CInterfaceElement element in Elements.Values.ToList())
		{
			if (element.Font != element.DeclaredFont)
			{
				Elements[element.Id] = element with { Font = element.DeclaredFont };
				restored++;
			}
		}
		return restored;
	}

	public int Changed => Elements.Values.Count(element => element.Font != element.DeclaredFont);

	public void StartPick() => Picking = true;

	public void CancelPick() => Picking = false;

	public int? TakePicked()
	{
		int? picked = Picked;
		Picked = null;
		return picked;
	}
}
