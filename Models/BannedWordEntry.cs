using System;

namespace SignGuard.Models
{
    /// <summary>
    /// Represents a configurable banned word entry and its match mode.
    /// </summary>
    [Serializable]
    public class BannedWordEntry
    {
        public string Word { get; set; } = string.Empty;
        public MatchMode Mode { get; set; } = MatchMode.Word;

        public BannedWordEntry()
        {
        }

        public BannedWordEntry(string word, MatchMode mode = MatchMode.Word)
        {
            Word = word ?? string.Empty;
            Mode = mode;
        }
    }
}
