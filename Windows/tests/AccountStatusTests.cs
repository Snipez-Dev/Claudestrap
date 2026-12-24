using System.Net;
using Claudestrap.Utility;

public class AccountStatusTests
{
    [Theory]
    [InlineData(200, "{\"id\":1,\"name\":\"a\"}", AccountState.Active)]
    [InlineData(401, "{\"errors\":[{\"code\":9002,\"message\":\"User is not authenticated\"}]}", AccountState.LoggedOut)]
    [InlineData(403, "{\"errors\":[{\"code\":0,\"message\":\"User is moderated\"}]}", AccountState.Banned)]
    [InlineData(401, "{\"errors\":[{\"message\":\"User is moderated\"}]}", AccountState.Banned)]
    [InlineData(429, "{\"errors\":[{\"message\":\"Too many requests\"}]}", AccountState.Unknown)]
    [InlineData(500, "<html>", AccountState.Unknown)]
    [InlineData(200, "", AccountState.Unknown)]
    public void SessionAnswerIsRecognised(int code, string body, AccountState expected) =>
        Assert.Equal(expected, AccountStatus.FromSession((HttpStatusCode)code, body).State);

    [Theory]
    [InlineData("{}")]
    [InlineData("null")]
    [InlineData("")]
    [InlineData("{\"punishmentTypeDescription\":null}")]
    public void AccountsInGoodStandingHaveNoModeration(string body) => Assert.Null(AccountStatus.FromModeration(body));

    [Theory]
    [InlineData("{\"isBanned\":true,\"id\":1000}", true)]
    [InlineData("{\"isBanned\":false,\"id\":1}", false)]
    [InlineData("{\"errors\":[]}", false)]
    public void PublicProfileShowsBan(string body, bool banned) => Assert.Equal(banned, AccountStatus.IsBannedProfile(body));

    [Fact]
    public void ModerationShowsWarningAndEndOfBan()
    {
        Assert.Equal("Warning", AccountStatus.FromModeration("{\"punishmentTypeDescription\":\"Warn\"}")!.Label);
        Assert.Equal("Banned", AccountStatus.FromModeration("{\"punishmentTypeDescription\":\"Delete\",\"endDate\":null}")!.Label);

        var ban = AccountStatus.FromModeration("{\"punishmentTypeDescription\":\"Ban 3 Days\",\"endDate\":\"2027-01-03T12:00:00Z\"}")!;
        Assert.Equal(AccountState.Banned, ban.State);
        Assert.StartsWith("Banned until ", ban.Label);
        Assert.Contains("2027", ban.Label);
    }
}
