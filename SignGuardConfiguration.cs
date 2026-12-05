using System.Collections.Generic;
using System.Xml.Serialization;
using Rocket.API;
using SignGuard.Filtering;
using SignGuard.Models;

namespace SignGuard
{
    public class SignGuardConfiguration : IRocketPluginConfiguration
    {
        public bool DebugMode { get; set; } = false;
        public bool EnableWebhook { get; set; } = false;
        public string WebhookUrl { get; set; } = string.Empty;
        public bool LogToFile { get; set; } = true;
        public bool FilterEnabled { get; set; } = true;
        public FilterAction Action { get; set; } = FilterAction.Censor;
        public bool BlockLinks { get; set; } = true;
        public bool BlockIpAddresses { get; set; } = true;

        public bool EnablePunishment { get; set; } = false;
        public int PunishmentThreshold { get; set; } = 3;
        public string PunishmentCommand { get; set; } = string.Empty;
        public bool ResetViolationsOnPunishment { get; set; } = true;

        public string ChatIconUrl { get; set; } = "https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/72x72/1f6e1.png";

        [XmlArrayItem("BannedWord")]
        public List<BannedWordEntry> BannedWords { get; set; }

        [XmlArrayItem("Word")]
        public List<string> Whitelist { get; set; }

        [XmlArrayItem("Pattern")]
        public List<string> CustomRegex { get; set; }

        [XmlArrayItem("Mapping")]
        public List<LeetMappingEntry> LeetMap { get; set; }

        [XmlArrayItem("SignId")]
        public List<string> IgnoredSigns { get; set; }

        [XmlArrayItem("Domain")]
        public List<string> AllowedDomains { get; set; }

        public void LoadDefaults()
        {
            DebugMode = false;
            EnableWebhook = false;
            WebhookUrl = string.Empty;
            LogToFile = true;
            FilterEnabled = true;
            Action = FilterAction.Censor;
            BlockLinks = true;
            BlockIpAddresses = true;

            EnablePunishment = false;
            PunishmentThreshold = 3;
            PunishmentCommand = string.Empty;
            ResetViolationsOnPunishment = true;

            ChatIconUrl = "https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/72x72/1f6e1.png";

            BannedWords = new List<BannedWordEntry>
            {
                new BannedWordEntry("badword", MatchMode.Word),
                new BannedWordEntry("prefixword", MatchMode.Prefix)
            };
            Whitelist = new List<string>
            {
                "safeword",
                "normal"
            };
            CustomRegex = new List<string>();
            LeetMap = SignTextNormalizer.CreateDefaultLeetMap();
            IgnoredSigns = new List<string>();
            AllowedDomains = new List<string>();
        }
    }
}
