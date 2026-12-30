using Godot;
using OpenHOI3.Content.Gui;
using OpenHOI3.Content.Ui;
using OpenHOI3.Gui;

namespace OpenHOI3.Ui;

/// <summary>
/// Builds what is in a window from a mod's declaration in the interface language (<c>docs/mechanics/uilanguage.md</c>,
/// sections 11 and 19.1), where the mod gives one in an enhanced game: **the engine's own elements, made from their
/// <c>.gui</c> declarations by the same code as ever, for the names the declaration places** - in any variant, so that a
/// switch makes none - each kept in the window's index the screens find it by, so that every <c>Find...</c> of a screen
/// works unchanged; an element the declaration leaves out is not built, and a screen asking for it gets nothing, quietly.
/// The window's surface lays them out and draws their faces. **A window placed in a declared window** and laid out by its
/// declaration is built the same way by the outer window's surface, which lays out and draws what it holds; one placed
/// with nothing of its own declared is built from its <c>.gui</c> declaration and placed as an element. A window whose
/// declaration failed was reported at load and is built from its <c>.gui</c> declaration, as one with none is.
/// </summary>
public static class CUiBuilder
{
	/// <summary>Whether the window was built from a declaration: false leaves it to be built from its <c>.gui</c> declaration.</summary>
	public static bool Build(CGuiWindow window, CGuiWindowType type, CGuiContext context, string? within)
	{
		if (window.LaidBy is { } inside && inside.PutsIn(type.Name, within))
		{
			window.LaidBy = null;                       // it comes and goes by itself: a surface of its own (section 11.2)
		}
		if (window.LaidBy is { } outer)
		{
			if (!outer.LaysOut(type.Name))
			{
				return false;
			}
			window.IsDeclared = true;
			outer.Holds(window, type.Name);
			Make(window, type, context, outer);
			return true;
		}
		if (context.UiLanguage is not { } client || (client.FindWindow(type.Name, within) ?? client.Set.FindMarker(type.Name, client.Look.Themes)) is not { } declared)
		{
			return false;
		}
		window.IsDeclared = true;
		var surface = new CUiSurface();
		window.OwnSurface = surface;
		surface.Setup(client, window, type, declared, within);
		window.AddChild(surface);
		window.MoveChild(surface, 0);
		surface.PutVeilUnder();
		Make(window, type, context, surface);
		surface.Lay();
		return true;
	}

	/// <summary>The elements of a window's type the surface's declaration places, made in the window and adopted by the surface.</summary>
	private static void Make(CGuiWindow window, CGuiWindowType type, CGuiContext context, CUiSurface surface)
	{
		foreach (CGuiType child in type.Children)
		{
			// An icon that says where a screen puts something is a place in the declaration: nothing of its own to make.
			if (child.Name.Length == 0 || !surface.Places(child.Name) || surface.IsPlace(child.Name))
			{
				continue;
			}
			if (window.MakeChild(child, window, context, type.Name, surface) is Control control)
			{
				surface.Adopt(type.Name, child.Name, control);
			}
		}
	}
}
