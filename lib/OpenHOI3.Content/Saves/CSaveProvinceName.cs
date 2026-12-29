using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;

namespace OpenHOI3.Content.Saves;

/// <summary>
/// The name a script gave a province, both ways (<c>docs/mechanics/savegame.md</c>, section 33). The key is the original's
/// own: its loader takes it, and its writer writes none. So it is read in any save, and written while the game has the fix
/// <see cref="EFix.SavedProvinceNames"/>, for a province renamed alone - every other's name is the localisation's, in
/// whatever language the save is loaded in.
/// </summary>
public static class CSaveProvinceName
{
	public const string Key = "name";

	public static void Write(CSaveTextWriter writer, CGameState state, CProvince province)
	{
		if (province.IsRenamed && state.Rules.Has(EFix.SavedProvinceNames))
		{
			// A script may write a quotation mark in a name behind a backslash, and the reader takes both the same way back.
			writer.Quoted(Key, province.Name.Replace("\\", "\\\\").Replace("\"", "\\\""));
		}
	}

	public static void Read(CProvince province, ClausewitzNode node)
	{
		if (node.Get(Key) is { IsBlock: false, Value: { } name })
		{
			province.Rename(name);
		}
	}
}
