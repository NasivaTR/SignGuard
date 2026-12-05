using System.Collections.Generic;
using Rocket.API;
using Rocket.Unturned.Player;
using SignGuard.Models;
using UnityEngine;

namespace SignGuard.Commands
{
    public class CommandSignTp : IRocketCommand
    {
        public AllowedCaller AllowedCaller => AllowedCaller.Player;
        public string Name => "signtp";
        public string Help => "Teleport to a sign logged during the current session.";
        public string Syntax => "<id>";
        public List<string> Aliases => new List<string>();
        public List<string> Permissions => new List<string> { "signguard.teleport" };

        public void Execute(IRocketPlayer caller, string[] command)
        {
            SignGuardPlugin plugin = SignGuardPlugin.Instance;
            if (plugin == null || !(caller is UnturnedPlayer player))
                return;

            if (command.Length < 1)
            {
                plugin.Reply(caller, "signtp_usage");
                return;
            }

            string rawId = command[0].Trim().TrimStart('#');
            if (!int.TryParse(rawId, out int sessionId) || sessionId <= 0)
            {
                plugin.Reply(caller, "signtp_usage");
                return;
            }

            if (!plugin.SessionRegistry.TryGetBySessionId(sessionId, out TrackedSignInfo info))
            {
                plugin.Reply(caller, "signtp_not_found", sessionId);
                return;
            }

            if (player.Player != null)
            {
                player.Player.teleportToLocationUnsafe(new Vector3(info.X, info.Y, info.Z), player.Rotation);
            }
            plugin.Reply(caller, "signtp_success", info.SessionId, info.X, info.Y, info.Z);
        }
    }
}
