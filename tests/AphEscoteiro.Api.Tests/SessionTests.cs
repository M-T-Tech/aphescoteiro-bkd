using System.Net;

namespace AphEscoteiro.Api.Tests;

public class SessionTests(ApiFactory factory) : IClassFixture<ApiFactory>, IDisposable
{
    private readonly HttpClient _client = factory.CreateHttpsClient();

    public void Dispose() => factory.Clock.Offset = TimeSpan.Zero;

    private async Task<(string Access, string Refresh)> SignInAsync(string? email = null)
    {
        var json = await (await _client.LoginAsync(email ?? await factory.CreateUserAsync(), ApiFactory.Password)).JsonAsync();
        return (json.Text("accessToken"), json.Text("refreshToken"));
    }

    private async Task AssertRefreshAsync(string token, HttpStatusCode expected) =>
        Assert.Equal(expected, (await _client.RefreshAsync(token)).StatusCode);

    [Fact]
    public async Task Refresh_issues_new_working_tokens()
    {
        var (_, refresh) = await SignInAsync();

        var json = await (await _client.RefreshAsync(refresh)).JsonAsync();

        Assert.NotEqual(refresh, json.Text("refreshToken"));
        Assert.EndsWith("Z", json.Text("expiresAt"));
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(HttpMethod.Get, "/api/me", json.Text("accessToken"))).StatusCode);
    }

    [Fact]
    public async Task Refresh_can_be_retried_when_the_response_was_lost()
    {
        var (_, refresh) = await SignInAsync();
        await AssertRefreshAsync(refresh, HttpStatusCode.OK);
        await AssertRefreshAsync(refresh, HttpStatusCode.OK);
    }

    [Fact]
    public async Task Late_reuse_of_a_rotated_token_ends_the_whole_session()
    {
        var (_, refresh) = await SignInAsync();
        var next = (await (await _client.RefreshAsync(refresh)).JsonAsync()).Text("refreshToken");

        factory.Clock.Offset = TimeSpan.FromMinutes(5);

        await AssertRefreshAsync(refresh, HttpStatusCode.Unauthorized);
        await AssertRefreshAsync(next, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Expired_and_unknown_refresh_tokens_are_rejected()
    {
        var (_, refresh) = await SignInAsync();
        factory.Clock.Offset = TimeSpan.FromDays(31);
        await AssertRefreshAsync(refresh, HttpStatusCode.Unauthorized);
        await AssertRefreshAsync("inexistente", HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Logout_ends_only_the_current_session()
    {
        var email = await factory.CreateUserAsync();
        var phone = await SignInAsync(email);
        var other = await SignInAsync(email);

        var response = await _client.SendAsync(HttpMethod.Post, "/api/auth/logout", phone.Access, new { refreshToken = phone.Refresh });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await AssertRefreshAsync(phone.Refresh, HttpStatusCode.Unauthorized);
        await AssertRefreshAsync(other.Refresh, HttpStatusCode.OK);
    }
}
