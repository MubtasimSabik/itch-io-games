namespace NeonRhythmBrawl.Core
{
    /// <summary>
    /// Whether a dialogue box is on screen. Set by <c>UI.DialogueBox</c>, read by systems that make room for it (the
    /// camera eases down so the speakers stand above the box) without depending on the UI. Per scene: reset by
    /// <see cref="GameSession"/>.
    /// </summary>
    public static class DialogueSignal
    {
        public static bool OnScreen { get; set; }
    }
}
