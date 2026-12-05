using System;
using System.Collections.Generic;
using Rocket.API;
using Rocket.Unturned.Player;
using SDG.Unturned;
using SignGuard.Models;
using UnityEngine;

namespace SignGuard.Commands
{
    public class CommandSignEdit : IRocketCommand
    {
        private const float MaxRaycastDistance = 15f;

        public AllowedCaller AllowedCaller => AllowedCaller.Both;
        public string Name => "signedit";
        public string Help => "Edit the text of the sign you are looking at or by session #id.";
        public string Syntax => "[#id] <text>";
        public List<string> Aliases => new List<string>();
        public List<string> Permissions => new List<string> { "signguard.edit" };

        public void Execute(IRocketPlayer caller, string[] command)
        {
            SignGuardPlugin plugin = SignGuardPlugin.Instance;
            if (plugin == null)
                return;

            if (command.Length == 0)
            {
                plugin.Reply(caller, "signedit_usage");
                return;
            }

            InteractableSign targetSign = null;
            int textStartIndex = 0;

            if (command[0].StartsWith("#", StringComparison.Ordinal) &&
                int.TryParse(command[0].Substring(1), out int sessionId) &&
                sessionId > 0)
            {
                textStartIndex = 1;
                if (command.Length < 2)
                {
                    plugin.Reply(caller, "signedit_usage");
                    return;
                }

                if (plugin.SessionRegistry.TryGetBySessionId(sessionId, out TrackedSignInfo info))
                {
                    if (info.SignRef != null && info.SignRef.TryGetTarget(out InteractableSign cachedSign) && cachedSign != null)
                    {
                        targetSign = cachedSign;
                    }
                    else
                    {
                        Collider[] hits = Physics.OverlapSphere(new Vector3(info.X, info.Y, info.Z), 1.5f, RayMasks.BARRICADE);
                        foreach (Collider col in hits)
                        {
                            InteractableSign found = col.GetComponentInParent<InteractableSign>();
                            if (found != null)
                            {
                                targetSign = found;
                                break;
                            }
                        }
                    }
                }
            }
            else if (caller is UnturnedPlayer player && player.Player?.look?.aim != null)
            {
                Transform aim = player.Player.look.aim;
                int mask = RayMasks.BARRICADE | RayMasks.STRUCTURE | RayMasks.LARGE | RayMasks.MEDIUM | RayMasks.GROUND;
                if (Physics.Raycast(aim.position, aim.forward, out RaycastHit hit, MaxRaycastDistance, mask) &&
                    hit.transform != null)
                {
                    targetSign = hit.transform.GetComponentInParent<InteractableSign>();
                }
            }

            if (targetSign == null)
            {
                plugin.Reply(caller, "signedit_no_target");
                return;
            }

            string rawText = string.Join(" ", command, textStartIndex, command.Length - textStartIndex);
            string finalText = rawText == "\"\"" ? string.Empty : rawText.Replace("\\n", "\n");
            string oldText = targetSign.text ?? string.Empty;

            if (!BarricadeManager.ServerSetSignText(targetSign, finalText))
            {
                plugin.Reply(caller, "signedit_invalid_text");
                return;
            }

            int id = plugin.RecordStaffSignEdit(caller, targetSign, oldText, finalText);
            plugin.Reply(caller, "signedit_success", id);
        }
    }
}
