using System.Collections.Generic;

namespace SignGuard.Models
{
    /// <summary>
    /// Result of evaluating text against the SignGuard filter engine.
    /// </summary>
    public sealed class FilterResult
    {
        public bool IsMatch { get; set; }
        public string MatchedRule { get; set; } = string.Empty;
        public string MatchedRuleType { get; set; } = string.Empty;
        public List<string> MatchedRules { get; set; } = new List<string>();
        public string CensoredText { get; set; } = string.Empty;
        public bool ExceededByteLimit { get; set; }
        public List<string> NormalizedVariants { get; set; } = new List<string>();
        public List<string> NormalizedTokens { get; set; } = new List<string>();
    }
}
