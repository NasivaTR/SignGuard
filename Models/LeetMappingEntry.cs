using System;

namespace SignGuard.Models
{
    /// <summary>
    /// Maps an obfuscation character to its normalized Latin character.
    /// </summary>
    [Serializable]
    public class LeetMappingEntry
    {
        public string From { get; set; } = string.Empty;
        public string To { get; set; } = string.Empty;

        public LeetMappingEntry()
        {
        }

        public LeetMappingEntry(string from, string to)
        {
            From = from ?? string.Empty;
            To = to ?? string.Empty;
        }
    }
}
