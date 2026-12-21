namespace OpenHOI3.Content.Saves;

/// <summary>
/// A folder of saves of an earlier version of a mod, which the mod played says it loads (<see cref="CSaveCompat"/>).
/// </summary>
/// <param name="UserDir">The earlier version's <c>user_dir</c> as the mod's <c>openhoi_save_compat</c> line writes it -
/// what the lobby's mark names it by.</param>
/// <param name="Folder">Its folder of saves, absolute: the enhanced game's own below that version's player folder.</param>
public sealed record CSaveCompatFolder(string UserDir, string Folder);
