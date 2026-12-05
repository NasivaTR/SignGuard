using System.Collections.Generic;
using System.Text;
using SignGuard.Filtering;
using SignGuard.Models;
using Xunit;

namespace SignGuard.Tests
{
    public class SignFilterEngineTests
    {
        private static SignFilterEngine CreateWordMalEngine(
            IEnumerable<string> whitelist = null,
            IEnumerable<string> customRegexes = null,
            System.Action<string> onWarning = null)
        {
            return new SignFilterEngine(
                new[] { new BannedWordEntry("mal", MatchMode.Word) },
                whitelist ?? System.Array.Empty<string>(),
                customRegexes ?? System.Array.Empty<string>(),
                SignTextNormalizer.CreateDefaultLeetMap(),
                onWarning);
        }

        [Theory]
        [InlineData("mal")]
        [InlineData("MAL")]
        [InlineData("-m4l-")]
        [InlineData("m.a.l")]
        [InlineData("m a l")]
        [InlineData("maaal")]
        [InlineData("m@l")]
        [InlineData("<color=red>m</color>al")]
        [InlineData("m\u0430l")] // Cyrillic small 'a'
        [InlineData("sen mal!")]
        [InlineData("m\u200Ba\u200Cl")] // Zero-width joiners
        [InlineData("m|a|l")]
        [InlineData("ma1")] // '1' as 'l'
        public void WordMode_ShouldCatchObfuscatedBannedWord(string input)
        {
            SignFilterEngine engine = CreateWordMalEngine();
            FilterResult result = engine.Evaluate(input);

            Assert.True(result.IsMatch, $"Expected '{input}' to match 'mal'");
        }

        [Theory]
        [InlineData("normal")]
        [InlineData("animal")]
        [InlineData("Malatya")]
        [InlineData("mali")]
        [InlineData("adım Ali")]
        [InlineData("")]
        [InlineData("   ")]
        public void WordMode_ShouldNotFalsePositiveSafeInputs(string input)
        {
            SignFilterEngine engine = CreateWordMalEngine();
            FilterResult result = engine.Evaluate(input);

            Assert.False(result.IsMatch, $"Expected '{input}' NOT to match 'mal'");
        }

        [Fact]
        public void PrefixMode_ShouldCatchTurkishSuffix()
        {
            var engine = new SignFilterEngine(
                new[] { new BannedWordEntry("mal", MatchMode.Prefix) },
                null,
                null);

            Assert.True(engine.Evaluate("malsın").IsMatch);
            Assert.False(engine.Evaluate("normal").IsMatch);
        }

        [Fact]
        public void Whitelist_ShouldExemptNormalizedTokenAcrossModes()
        {
            var engine = new SignFilterEngine(
                new[] { new BannedWordEntry("mal", MatchMode.Contains) },
                new[] { "normal", "Malatya" },
                null);

            Assert.False(engine.Evaluate("normal").IsMatch);
            Assert.False(engine.Evaluate("MALATYA").IsMatch);
            Assert.True(engine.Evaluate("animal").IsMatch);
        }

        [Fact]
        public void Repetition_ShouldPreserveDoubledLetterCounts()
        {
            var engine = new SignFilterEngine(
                new[] { new BannedWordEntry("mall", MatchMode.Word) },
                null,
                null);

            Assert.False(engine.Evaluate("mal").IsMatch);
            Assert.True(engine.Evaluate("mall").IsMatch);
            Assert.True(engine.Evaluate("mmaaallll").IsMatch);
        }

        [Fact]
        public void TurkishDiacriticsAndI_ShouldNormalizeCorrectly()
        {
            var engine = new SignFilterEngine(
                new[] { new BannedWordEntry("şişko", MatchMode.Word) },
                null,
                null);

            Assert.True(engine.Evaluate("ŞİŞKO").IsMatch);
            Assert.True(engine.Evaluate("sisko").IsMatch);
            Assert.True(engine.Evaluate("sısko").IsMatch);
        }

        [Fact]
        public void CustomRegex_ValidAndInvalid_ShouldWorkAndWarn()
        {
            var warnings = new List<string>();
            var engine = CreateWordMalEngine(
                customRegexes: new[] { @"discord\.gg/\w+", "[unclosed(" },
                onWarning: w => warnings.Add(w));

            Assert.Single(warnings);
            FilterResult match = engine.Evaluate("join discord.gg/abc123");
            Assert.True(match.IsMatch);
            Assert.Equal("CustomRegex", match.MatchedRuleType);
        }

        [Fact]
        public void Censor_ShouldReplaceMatchedWordAndCheck230ByteLimit()
        {
            SignFilterEngine engine = CreateWordMalEngine();

            FilterResult normal = engine.Evaluate("sen mal!");
            Assert.True(normal.IsMatch);
            Assert.Equal("sen ****!", normal.CensoredText);
            Assert.False(normal.ExceededByteLimit);
            Assert.True(Encoding.UTF8.GetByteCount(normal.CensoredText) <= SignFilterEngine.MaxSignUtf8Bytes);

            var badwordEngine = new SignFilterEngine(
                new[] { new BannedWordEntry("badword", MatchMode.Word) },
                null,
                null);
            FilterResult sentence = badwordEngine.Evaluate("ben asjda badword");
            Assert.True(sentence.IsMatch);
            Assert.Equal("ben asjda ****", sentence.CensoredText);
            Assert.False(sentence.ExceededByteLimit);

            // 226 ASCII bytes + " am" -> replacing "am" (2 bytes) with "****" (4 bytes) exceeds 230 bytes
            var twoLetterEngine = new SignFilterEngine(
                new[] { new BannedWordEntry("am", MatchMode.Word) },
                null,
                null);
            string longInput = new string('a', 226) + " am";
            FilterResult overLimit = twoLetterEngine.Evaluate(longInput);
            Assert.True(overLimit.IsMatch);
            Assert.True(overLimit.ExceededByteLimit);
        }

        [Theory]
        [InlineData("join https://evil-site.com/free")]
        [InlineData("visit www.myserver.net")]
        [InlineData("discord.gg/abc123")]
        [InlineData("discord (.) gg / myserver")]
        [InlineData("check example[dot]com")]
        public void BlockLinks_ShouldCatchUrlsAndObfuscatedDomains(string input)
        {
            var engine = new SignFilterEngine(null, null, null, blockLinks: true, blockIpAddresses: true);
            FilterResult result = engine.Evaluate(input);

            Assert.True(result.IsMatch);
            Assert.Contains("Link", result.MatchedRules);
        }

        [Fact]
        public void BlockLinksAndIps_ShouldAllowSafeTextAndAllowedDomains()
        {
            var engine = new SignFilterEngine(
                new[] { new BannedWordEntry("badword", MatchMode.Word) },
                null,
                null,
                blockLinks: true,
                blockIpAddresses: true,
                allowedDomains: new[] { "steamcommunity.com" });

            Assert.False(engine.Evaluate("SignGuard v1.0.0 base shop").IsMatch);
            Assert.False(engine.Evaluate("https://steamcommunity.com/id/nasiva").IsMatch);

            FilterResult ipMatch = engine.Evaluate("connect 192.168.1.50:27015");
            Assert.True(ipMatch.IsMatch);
            Assert.Equal("connect ****", ipMatch.CensoredText);
            Assert.Contains("IP Address", ipMatch.MatchedRules);

            FilterResult multiMatch = engine.Evaluate("badword at discord.gg/test");
            Assert.True(multiMatch.IsMatch);
            Assert.Equal("**** at ****", multiMatch.CensoredText);
            Assert.Equal("badword, Link", multiMatch.MatchedRule);
        }
    }
}
