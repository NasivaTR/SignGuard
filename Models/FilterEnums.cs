namespace SignGuard.Models
{
    /// <summary>
    /// Defines how a banned word rule matches normalized sign tokens.
    /// </summary>
    public enum MatchMode
    {
        Word,
        Prefix,
        Contains
    }

    /// <summary>
    /// Defines the action taken when a sign violates the filter.
    /// </summary>
    public enum FilterAction
    {
        Block,
        Censor,
        Clear
    }
}
