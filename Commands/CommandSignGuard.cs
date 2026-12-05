using System;
using System.Collections.Generic;
using Rocket.API;
using SignGuard.Filtering;
using SignGuard.Models;

namespace SignGuard.Commands
{
    public class CommandSignGuard : IRocketCommand
    {
        public AllowedCaller AllowedCaller => AllowedCaller.Both;
        public string Name => "signguard";
        public string Help => "Manage SignGuard banned words and test normalization.";
        public string Syntax => "<add|remove|list|test> [args]";
        public List<string> Aliases => new List<string>();
        public List<string> Permissions => new List<string> { "signguard.manage" };

        public void Execute(IRocketPlayer caller, string[] command)
        {
            SignGuardPlugin plugin = SignGuardPlugin.Instance;
            if (plugin == null)
                return;

            if (command.Length == 0)
            {
                plugin.Reply(caller, "cmd_usage");
                return;
            }

            string sub = command[0].ToLowerInvariant();
            switch (sub)
            {
                case "add":
                    HandleAdd(plugin, caller, command);
                    break;
                case "remove":
                    HandleRemove(plugin, caller, command);
                    break;
                case "list":
                    HandleList(plugin, caller);
                    break;
                case "test":
                    HandleTest(plugin, caller, command);
                    break;
                default:
                    plugin.Reply(caller, "cmd_usage");
                    break;
            }
        }

        private static void HandleAdd(SignGuardPlugin plugin, IRocketPlayer caller, string[] command)
        {
            if (command.Length < 2 || string.IsNullOrWhiteSpace(command[1]))
            {
                plugin.Reply(caller, "cmd_add_usage");
                return;
            }

            string word = command[1].Trim();
            MatchMode mode = MatchMode.Word;

            if (command.Length >= 3)
            {
                if (!Enum.TryParse(command[2], ignoreCase: true, out mode))
                {
                    plugin.Reply(caller, "cmd_invalid_mode", command[2]);
                    return;
                }
            }

            plugin.EnsureConfigLists();
            List<BannedWordEntry> words = plugin.Configuration.Instance.BannedWords;
            int idx = FindBannedWordIndex(words, plugin.Configuration.Instance.LeetMap, word);

            if (idx >= 0)
            {
                words[idx].Word = word;
                words[idx].Mode = mode;
                plugin.Configuration.Save();
                plugin.RebuildFilterEngine();
                plugin.Reply(caller, "cmd_add_updated", word, mode);
            }
            else
            {
                words.Add(new BannedWordEntry(word, mode));
                plugin.Configuration.Save();
                plugin.RebuildFilterEngine();
                plugin.Reply(caller, "cmd_add_success", word, mode);
            }
        }

        private static void HandleRemove(SignGuardPlugin plugin, IRocketPlayer caller, string[] command)
        {
            if (command.Length < 2 || string.IsNullOrWhiteSpace(command[1]))
            {
                plugin.Reply(caller, "cmd_remove_usage");
                return;
            }

            string word = command[1].Trim();
            plugin.EnsureConfigLists();
            List<BannedWordEntry> words = plugin.Configuration.Instance.BannedWords;
            int idx = FindBannedWordIndex(words, plugin.Configuration.Instance.LeetMap, word);

            if (idx >= 0)
            {
                words.RemoveAt(idx);
                plugin.Configuration.Save();
                plugin.RebuildFilterEngine();
                plugin.Reply(caller, "cmd_remove_success", word);
            }
            else
            {
                plugin.Reply(caller, "cmd_remove_not_found", word);
            }
        }

        private static int FindBannedWordIndex(List<BannedWordEntry> words, List<LeetMappingEntry> leetMap, string word)
        {
            var normalizer = new SignTextNormalizer(leetMap);
            string normalizedTarget = normalizer.NormalizeRuleTerm(word);

            for (int i = 0; i < words.Count; i++)
            {
                BannedWordEntry entry = words[i];
                if (entry == null) continue;
                if (string.Equals(entry.Word, word, StringComparison.OrdinalIgnoreCase) ||
                    (!string.IsNullOrEmpty(normalizedTarget) &&
                     string.Equals(normalizer.NormalizeRuleTerm(entry.Word), normalizedTarget, StringComparison.Ordinal)))
                {
                    return i;
                }
            }

            return -1;
        }

        private static void HandleList(SignGuardPlugin plugin, IRocketPlayer caller)
        {
            plugin.EnsureConfigLists();
            SignGuardConfiguration cfg = plugin.Configuration.Instance;

            if (cfg.BannedWords.Count == 0)
            {
                plugin.Reply(caller, "cmd_list_empty", cfg.Whitelist.Count, cfg.CustomRegex.Count);
                return;
            }

            var items = new List<string>(cfg.BannedWords.Count);
            foreach (BannedWordEntry entry in cfg.BannedWords)
            {
                if (entry != null && !string.IsNullOrWhiteSpace(entry.Word))
                {
                    items.Add($"{entry.Word} ({entry.Mode})");
                }
            }

            plugin.Reply(caller, "cmd_list_header", items.Count, cfg.Whitelist.Count, cfg.CustomRegex.Count, string.Join(", ", items));
        }

        private static void HandleTest(SignGuardPlugin plugin, IRocketPlayer caller, string[] command)
        {
            if (command.Length < 2)
            {
                plugin.Reply(caller, "cmd_test_usage");
                return;
            }

            string input = string.Join(" ", command, 1, command.Length - 1);
            FilterResult result = plugin.FilterEngine.Evaluate(input);
            string normalizedDisplay = result.NormalizedVariants.Count > 0
                ? string.Join(" | ", result.NormalizedVariants)
                : string.Empty;

            if (result.IsMatch)
            {
                plugin.Reply(caller, "cmd_test_match", result.MatchedRule, result.MatchedRuleType, normalizedDisplay);
            }
            else
            {
                plugin.Reply(caller, "cmd_test_clean", normalizedDisplay);
            }
        }
    }
}
