namespace OpenHOI3.Interface.Screens;

/// <summary>
/// What is said of an observer game in the lobby (<c>docs/mechanics/observer.md</c>): the keys a mod gives texts for, and the
/// words in their place where its tables have none.
/// </summary>
public static class CObserverText
{
	public const string ObserveKey = "OPENHOI_OBSERVE";
	public const string ObserveTipKey = "OPENHOI_OBSERVE_TIP";
	public const string ObserveSaveTipKey = "OPENHOI_OBSERVE_SAVE_TIP";
	public const string StartKey = "OPENHOI_OBSERVER_START";
	public const string BackKey = "OPENHOI_OBSERVER_BACK";
	public const string ResetKey = "OPENHOI_OBSERVER_RESET";
	public const string ResetTipKey = "OPENHOI_OBSERVER_RESET_TIP";

	public const string Observe = "Observer game";
	public const string ObserveTip = "Starts a game at the date chosen that nobody plays: the AI runs every country and you watch.";
	public const string ObserveSaveTip = "Goes on with the saved game loaded with nobody playing: the AI runs every country and you watch.";
	public const string Start = "Start";
	public const string Back = "Back";
	public const string Reset = "Reset to defaults";
	public const string ResetTip = "Puts every choice back to the mod's own.";
}
