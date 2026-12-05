using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Rocket.API;
using Rocket.API.Collections;
using Rocket.Core;
using Rocket.Core.Plugins;
using Rocket.Unturned.Player;
using SDG.Unturned;
using SignGuard.Filtering;
using SignGuard.Models;
using SignGuard.Services;
using Steamworks;
using UnityEngine;
using Logger = Rocket.Core.Logging.Logger;

namespace SignGuard
{
    public class SignGuardPlugin : RocketPlugin<SignGuardConfiguration>
    {
        private static readonly Regex StripRichTextRegex = new Regex("</?[^>]+>", RegexOptions.Compiled);

        public static SignGuardPlugin Instance { get; private set; }

        public SignFilterEngine FilterEngine { get; private set; }
        public SignSessionRegistry SessionRegistry { get; private set; }
        public SignAuditLogger AuditLogger { get; private set; }
        public ViolationService Violations { get; private set; }
        public DiscordWebhookService WebhookService { get; private set; }

        public override TranslationList DefaultTranslations => new TranslationList
        {
            { "sign_blocked", "<color=#ef4444><b>[SignGuard]</b></color> <color=#e2e8f0>Your sign edit was blocked. Blocked:</color> <color=#facc15><b>{0}</b></color>" },
            { "sign_censored", "<color=#f59e0b><b>[SignGuard]</b></color> <color=#e2e8f0>Prohibited text was censored:</color> <color=#facc15><b>{0}</b></color>" },
            { "sign_cleared", "<color=#ef4444><b>[SignGuard]</b></color> <color=#e2e8f0>Your sign text was cleared. Blocked:</color> <color=#facc15><b>{0}</b></color>" },
            { "cmd_usage", "<color=#38bdf8><b>[SignGuard]</b></color> <color=#e2e8f0>Usage: /signguard &lt;add|remove|list|test&gt; ...</color>" },
            { "cmd_add_usage", "<color=#38bdf8><b>[SignGuard]</b></color> <color=#e2e8f0>Usage: /signguard add &lt;word&gt; [word|prefix|contains]</color>" },
            { "cmd_invalid_mode", "<color=#ef4444><b>[SignGuard]</b></color> <color=#e2e8f0>Invalid match mode</color> <color=#facc15><b>{0}</b></color><color=#e2e8f0>. Use word, prefix, or contains.</color>" },
            { "cmd_add_success", "<color=#4ade80><b>[SignGuard]</b></color> <color=#e2e8f0>Added banned word</color> <color=#facc15><b>{0}</b></color> <color=#94a3b8>({1})</color><color=#e2e8f0>.</color>" },
            { "cmd_add_updated", "<color=#4ade80><b>[SignGuard]</b></color> <color=#e2e8f0>Updated banned word</color> <color=#facc15><b>{0}</b></color> <color=#94a3b8>({1})</color><color=#e2e8f0>.</color>" },
            { "cmd_remove_usage", "<color=#38bdf8><b>[SignGuard]</b></color> <color=#e2e8f0>Usage: /signguard remove &lt;word&gt;</color>" },
            { "cmd_remove_success", "<color=#4ade80><b>[SignGuard]</b></color> <color=#e2e8f0>Removed banned word</color> <color=#facc15><b>{0}</b></color><color=#e2e8f0>.</color>" },
            { "cmd_remove_not_found", "<color=#f59e0b><b>[SignGuard]</b></color> <color=#e2e8f0>Banned word</color> <color=#facc15><b>{0}</b></color> <color=#e2e8f0>was not found.</color>" },
            { "cmd_list_empty", "<color=#94a3b8><b>[SignGuard]</b></color> <color=#e2e8f0>No banned words configured. Whitelist: {0}, CustomRegex: {1}.</color>" },
            { "cmd_list_header", "<color=#38bdf8><b>[SignGuard]</b></color> <color=#e2e8f0>Banned words ({0}) | Whitelist: {1} | CustomRegex: {2}:</color> <color=#facc15>{3}</color>" },
            { "cmd_test_usage", "<color=#38bdf8><b>[SignGuard]</b></color> <color=#e2e8f0>Usage: /signguard test &lt;text&gt;</color>" },
            { "cmd_test_match", "<color=#ef4444><b>[SignGuard Test]</b></color> <color=#e2e8f0>MATCHED</color> <color=#facc15><b>{0}</b></color> <color=#94a3b8>[{1}]</color> <color=#e2e8f0>| Normalized:</color> <color=#38bdf8>{2}</color>" },
            { "cmd_test_clean", "<color=#4ade80><b>[SignGuard Test]</b></color> <color=#e2e8f0>CLEAN | Normalized:</color> <color=#38bdf8>{0}</color>" },
            { "signtp_usage", "<color=#38bdf8><b>[SignGuard]</b></color> <color=#e2e8f0>Usage: /signtp &lt;id&gt;</color>" },
            { "signtp_not_found", "<color=#ef4444><b>[SignGuard]</b></color> <color=#e2e8f0>No sign found for session ID</color> <color=#facc15><b>#{0}</b></color><color=#e2e8f0>.</color>" },
            { "signtp_success", "<color=#4ade80><b>[SignGuard]</b></color> <color=#e2e8f0>Teleported to sign</color> <color=#facc15><b>#{0}</b></color> <color=#94a3b8>({1:F1}, {2:F1}, {3:F1})</color><color=#e2e8f0>.</color>" },
            { "signedit_usage", "<color=#38bdf8><b>[SignGuard]</b></color> <color=#e2e8f0>Usage: /signedit [#id] &lt;text&gt; (use \"\" to clear, \\n for newline)</color>" },
            { "signedit_no_target", "<color=#ef4444><b>[SignGuard]</b></color> <color=#e2e8f0>Look directly at a sign within 15m or specify a valid #id.</color>" },
            { "signedit_invalid_text", "<color=#ef4444><b>[SignGuard]</b></color> <color=#e2e8f0>Unturned rejected that text (exceeds 230 UTF-8 bytes, 8 newlines, or invalid rich text).</color>" },
            { "signedit_success", "<color=#4ade80><b>[SignGuard]</b></color> <color=#e2e8f0>Updated sign</color> <color=#facc15><b>#{0}</b></color><color=#e2e8f0>.</color>" }
        };

        protected override void Load()
        {
            Instance = this;
            EnsureConfigLists();

            SessionRegistry = new SignSessionRegistry(Path.Combine(Directory, "signtp-signs.json"), msg => Logger.LogError($"[SignGuard] {msg}"));
            AuditLogger = new SignAuditLogger(Path.Combine(Directory, "signguard-logs.json"), msg => Logger.LogError($"[SignGuard] {msg}"));
            Violations = new ViolationService(Path.Combine(Directory, "violations.json"), msg => Logger.LogError($"[SignGuard] {msg}"));
            WebhookService = new DiscordWebhookService(msg => Logger.LogWarning($"[SignGuard] {msg}"));

            RebuildFilterEngine();

            BarricadeManager.onModifySignRequested += OnModifySignRequested;

            if (Configuration.Instance.DebugMode)
            {
                Logger.Log($"[SignGuard] v{Assembly.GetName().Version} loaded.", ConsoleColor.Green);
            }
        }

        protected override void Unload()
        {
            BarricadeManager.onModifySignRequested -= OnModifySignRequested;

            WebhookService?.Dispose();
            WebhookService = null;

            AuditLogger?.Dispose();
            AuditLogger = null;

            Violations?.Dispose();
            Violations = null;

            SessionRegistry?.Dispose();
            SessionRegistry = null;
            FilterEngine = null;
            Instance = null;

            if (Configuration.Instance.DebugMode)
            {
                Logger.Log("[SignGuard] Unloaded.", ConsoleColor.Yellow);
            }
        }

        public void EnsureConfigLists()
        {
            SignGuardConfiguration cfg = Configuration.Instance;
            cfg.BannedWords ??= new List<BannedWordEntry>();
            cfg.Whitelist ??= new List<string>();
            cfg.CustomRegex ??= new List<string>();
            cfg.LeetMap ??= SignTextNormalizer.CreateDefaultLeetMap();
            cfg.IgnoredSigns ??= new List<string>();
            cfg.AllowedDomains ??= new List<string>();
        }

        public void RebuildFilterEngine()
        {
            EnsureConfigLists();
            SignGuardConfiguration cfg = Configuration.Instance;
            FilterEngine = new SignFilterEngine(
                cfg.BannedWords,
                cfg.Whitelist,
                cfg.CustomRegex,
                cfg.LeetMap,
                warning => Logger.LogWarning($"[SignGuard] {warning}"),
                cfg.BlockLinks,
                cfg.BlockIpAddresses,
                cfg.AllowedDomains);
        }

        private void OnModifySignRequested(CSteamID instigator, InteractableSign sign, ref string text, ref bool shouldAllow)
        {
            if (sign == null || !shouldAllow)
                return;

            SignGuardConfiguration cfg = Configuration.Instance;
            string oldText = sign.text ?? string.Empty;
            string submittedText = text ?? string.Empty;
            ulong ownerSteamId = sign.owner.m_SteamID;
            Vector3 position = sign.transform.position;

            ushort itemId = 0;
            Guid itemGuid = Guid.Empty;
            uint instanceId = (uint)sign.GetInstanceID();
            ResolveBarricadeInfo(sign, ref itemId, ref itemGuid, ref instanceId);

            if (IsIgnoredSign(cfg.IgnoredSigns, itemId, itemGuid))
                return;

            UnturnedPlayer player = UnturnedPlayer.FromCSteamID(instigator);
            string playerName = player?.Player != null && !string.IsNullOrEmpty(player.CharacterName)
                ? player.CharacterName
                : instigator.m_SteamID.ToString();

            bool hasBypass = player?.Player != null && R.Permissions.HasPermission(player, "signguard.bypass");
            bool hasIgnoreLog = player?.Player != null && R.Permissions.HasPermission(player, "signguard.ignorelog");

            TrackedSignInfo tracked = SessionRegistry.RegisterOrUpdate(
                instanceId, position.x, position.y, position.z, ownerSteamId, playerName, instigator.m_SteamID, sign);

            string actionTaken = "Logged";
            string appliedText = submittedText;
            string matchedRule = string.Empty;
            string matchedRuleType = string.Empty;

            if (cfg.FilterEnabled && !hasBypass && FilterEngine != null)
            {
                FilterResult result = FilterEngine.Evaluate(submittedText);
                if (result.IsMatch)
                {
                    matchedRule = result.MatchedRule;
                    matchedRuleType = result.MatchedRuleType;

                    switch (cfg.Action)
                    {
                        case FilterAction.Censor:
                            if (!result.ExceededByteLimit && sign.isTextValid(result.CensoredText))
                            {
                                text = result.CensoredText;
                                appliedText = result.CensoredText;
                                actionTaken = "Censor";
                                SendPlayerTranslation(player, "sign_censored", matchedRule);
                            }
                            else
                            {
                                shouldAllow = false;
                                appliedText = oldText;
                                actionTaken = "Block";
                                SendPlayerTranslation(player, "sign_blocked", matchedRule);
                            }
                            break;

                        case FilterAction.Clear:
                            text = string.Empty;
                            appliedText = string.Empty;
                            actionTaken = "Clear";
                            SendPlayerTranslation(player, "sign_cleared", matchedRule);
                            break;

                        default:
                            shouldAllow = false;
                            appliedText = oldText;
                            actionTaken = "Block";
                            SendPlayerTranslation(player, "sign_blocked", matchedRule);
                            break;
                    }

                    HandlePunishment(instigator, playerName);
                }
            }

            if (!hasIgnoreLog)
            {
                DispatchAudit(tracked.SessionId, playerName, instigator.m_SteamID, ownerSteamId, itemId, itemGuid,
                    position, oldText, submittedText, appliedText, actionTaken, matchedRule, matchedRuleType);
            }
        }

        private void HandlePunishment(CSteamID instigator, string playerName)
        {
            SignGuardConfiguration cfg = Configuration.Instance;
            if (!cfg.EnablePunishment || string.IsNullOrWhiteSpace(cfg.PunishmentCommand) || Violations == null)
                return;

            int threshold = Math.Max(1, cfg.PunishmentThreshold);
            string steamId = instigator.m_SteamID.ToString();
            int count = Violations.RecordViolation(steamId);

            if (count < threshold)
                return;

            string cmd = cfg.PunishmentCommand
                .Replace("{player}", playerName)
                .Replace("{steamid}", steamId)
                .Replace("{count}", count.ToString());

            try
            {
                R.Commands.Execute(new ConsolePlayer(), cmd);
            }
            catch (Exception ex)
            {
                Logger.LogError($"[SignGuard] Failed to execute punishment command '{cmd}': {ex.Message}");
            }

            if (cfg.ResetViolationsOnPunishment)
            {
                Violations.ResetViolations(steamId);
            }
        }

        private static bool IsIgnoredSign(List<string> ignoredSigns, ushort itemId, Guid itemGuid)
        {
            if (ignoredSigns == null || ignoredSigns.Count == 0)
                return false;

            string idStr = itemId.ToString();
            string guidD = itemGuid == Guid.Empty ? string.Empty : itemGuid.ToString("D");
            string guidN = itemGuid == Guid.Empty ? string.Empty : itemGuid.ToString("N");

            foreach (string raw in ignoredSigns)
            {
                if (string.IsNullOrWhiteSpace(raw))
                    continue;

                string entry = raw.Trim();
                if (string.Equals(entry, idStr, StringComparison.OrdinalIgnoreCase))
                    return true;

                if (!string.IsNullOrEmpty(guidD) &&
                    (string.Equals(entry, guidD, StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(entry, guidN, StringComparison.OrdinalIgnoreCase)))
                {
                    return true;
                }
            }

            return false;
        }

        public int RecordStaffSignEdit(IRocketPlayer caller, InteractableSign sign, string oldText, string newText)
        {
            Vector3 position = sign.transform.position;
            ulong ownerSteamId = sign.owner.m_SteamID;
            ushort itemId = 0;
            Guid itemGuid = Guid.Empty;
            uint instanceId = (uint)sign.GetInstanceID();
            ResolveBarricadeInfo(sign, ref itemId, ref itemGuid, ref instanceId);

            UnturnedPlayer player = caller as UnturnedPlayer;
            string editorName = player?.Player != null ? player.CharacterName : "Console";
            ulong editorSteamId = player?.Player != null ? player.CSteamID.m_SteamID : 0UL;

            TrackedSignInfo tracked = SessionRegistry.RegisterOrUpdate(
                instanceId, position.x, position.y, position.z, ownerSteamId, editorName, editorSteamId, sign);

            bool hasIgnoreLog = player?.Player != null && R.Permissions.HasPermission(player, "signguard.ignorelog");
            if (!hasIgnoreLog)
            {
                DispatchAudit(tracked.SessionId, editorName, editorSteamId, ownerSteamId, itemId, itemGuid,
                    position, oldText ?? string.Empty, newText ?? string.Empty, newText ?? string.Empty,
                    "StaffEdit", string.Empty, string.Empty);
            }

            return tracked.SessionId;
        }

        private static void ResolveBarricadeInfo(InteractableSign sign, ref ushort itemId, ref Guid itemGuid, ref uint instanceId)
        {
            BarricadeDrop drop = BarricadeManager.FindBarricadeByRootTransform(sign.transform);
            if (drop == null)
                return;

            instanceId = drop.instanceID;
            if (drop.asset != null)
            {
                itemId = drop.asset.id;
                itemGuid = drop.asset.GUID;
            }
        }

        private void DispatchAudit(
            int sessionId,
            string playerName,
            ulong steamId,
            ulong ownerSteamId,
            ushort itemId,
            Guid itemGuid,
            Vector3 position,
            string oldText,
            string newText,
            string appliedText,
            string actionTaken,
            string matchedRule,
            string matchedRuleType)
        {
            SignGuardConfiguration cfg = Configuration.Instance;
            string ownerName = ResolvePlayerName(ownerSteamId);
            var entry = new SignLogEntry
            {
                TimestampUtc = DateTime.UtcNow.ToString("o"),
                SignSessionId = sessionId,
                PlayerName = playerName,
                SteamId = steamId.ToString(),
                OwnerName = ownerName,
                OwnerSteamId = ownerSteamId.ToString(),
                SignItemId = itemId,
                SignItemGuid = itemGuid == Guid.Empty ? string.Empty : itemGuid.ToString("D"),
                PositionX = position.x,
                PositionY = position.y,
                PositionZ = position.z,
                OldText = oldText,
                NewText = newText,
                AppliedText = appliedText,
                ActionTaken = actionTaken,
                MatchedRule = matchedRule,
                MatchedRuleType = matchedRuleType
            };

            if (cfg.LogToFile)
                AuditLogger?.Enqueue(entry);

            if (cfg.EnableWebhook && !string.IsNullOrWhiteSpace(cfg.WebhookUrl))
                WebhookService?.SendSignEvent(cfg.WebhookUrl, entry);

            if (cfg.DebugMode)
                Logger.Log($"[SignGuard] #{sessionId} {playerName} ({steamId}) [{actionTaken}] at ({position.x:F1}, {position.y:F1}, {position.z:F1}): \"{newText}\"");
        }

        private static string ResolvePlayerName(ulong steamId)
        {
            if (steamId == 0)
                return string.Empty;

            UnturnedPlayer online = UnturnedPlayer.FromCSteamID(new CSteamID(steamId));
            return online?.Player != null && !string.IsNullOrEmpty(online.CharacterName)
                ? online.CharacterName
                : string.Empty;
        }

        public void SendPlayerTranslation(UnturnedPlayer player, string key, params object[] args)
        {
            if (player?.Player?.channel?.owner == null)
                return;

            string message = Translate(key, args);
            string iconUrl = string.IsNullOrWhiteSpace(Configuration.Instance.ChatIconUrl)
                ? null
                : Configuration.Instance.ChatIconUrl.Trim();

            ChatManager.serverSendMessage(message, Color.white, null, player.SteamPlayer(), EChatMode.SAY, iconUrl, true);
        }

        public void Reply(IRocketPlayer caller, string key, params object[] args)
        {
            if (caller is UnturnedPlayer player)
            {
                SendPlayerTranslation(player, key, args);
                return;
            }

            string plain = StripRichTextRegex.Replace(Translate(key, args), string.Empty);
            Logger.Log(plain);
        }
    }
}
