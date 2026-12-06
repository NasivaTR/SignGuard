using SignGuard.Services;
using Xunit;

namespace SignGuard.Tests
{
    public class PunishmentCommandBuilderTests
    {
        private const string Id = "76561190000000001";

        [Theory]
        [InlineData("Bob", "kick Bob spam")]
        [InlineData("Admin spam", "kick 76561190000000001 spam")]
        [InlineData("a/b", "kick 76561190000000001 spam")]
        [InlineData("a\"b", "kick 76561190000000001 spam")]
        [InlineData("76561190000000002", "kick 76561190000000001 spam")]
        [InlineData("{steamid}", "kick {steamid} spam")]
        public void UnsafeNamesFallBackToSteamId(string name, string expected)
        {
            Assert.Equal(expected, PunishmentCommandBuilder.Build("kick {player} spam", name, Id, 3));
        }

        [Fact]
        public void SpacesAreKeptInsideQuotes()
        {
            Assert.Equal("say \"John Doe: 3\" " + Id, PunishmentCommandBuilder.Build("say \"{player}: {count}\" {steamid}", "John Doe", Id, 3));
        }
    }
}
