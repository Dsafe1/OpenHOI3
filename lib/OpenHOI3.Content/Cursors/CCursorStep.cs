namespace OpenHOI3.Content.Cursors;

/// <summary>One step of an animated cursor: which of its pictures is shown, and for how many sixtieths of a second.</summary>
public sealed record CCursorStep(int Frame, int Jiffies);
