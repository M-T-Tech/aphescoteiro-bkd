using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Hosting;

namespace AphEscoteiro.Api.Tests;

public class LoginAndProfileTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateHttpsClient();

    [Fact]
    public async Task Login_returns_the_contract_expected_by_the_app()
    {
        var email = await factory.CreateUserAsync();

        var response = await _client.LoginAsync($"  {email.ToUpperInvariant()} ", ApiFactory.Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.JsonAsync();
        Assert.NotEmpty(json.Text("accessToken"));
        Assert.NotEmpty(json.Text("refreshToken"));
        Assert.EndsWith("Z", json.Text("expiresAt")); // sem fuso o app recusa a data
        var user = json.GetProperty("user");
        Assert.True(user.GetProperty("id").TryGetGuid(out _));
        Assert.Equal("Ana Paula Ribeiro", user.Text("name"));
        Assert.Equal(email, user.Text("email"));
        Assert.Equal("trainee", user.Text("aphStatus"));
        Assert.False(user.TryGetProperty("passwordHash", out _));
    }

    [Fact]
    public async Task Wrong_password_and_unknown_email_get_the_same_answer()
    {
        var email = await factory.CreateUserAsync();
        foreach (var response in new[]
                 {
                     await _client.LoginAsync(email, "errada"),
                     await _client.LoginAsync("ninguem@aph.test", ApiFactory.Password)
                 })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            var json = await response.JsonAsync();
            Assert.Equal("invalid_credentials", json.Text("code"));
            Assert.Equal("E-mail ou senha incorretos.", json.Text("detail"));
        }
    }

    [Theory]
    [InlineData("{}", 422, "validation_error")]
    [InlineData("{ não é json", 400, "invalid_request")]
    public async Task Bad_login_body_returns_problem_details(string body, int status, string code)
    {
        var response = await _client.PostAsync("/api/auth/login", new StringContent(body, Encoding.UTF8, "application/json"));

        Assert.Equal(status, (int)response.StatusCode);
        Assert.Equal(code, (await response.JsonAsync()).Text("code"));
    }

    [Fact]
    public async Task Profile_requires_a_valid_token()
    {
        var email = await factory.CreateUserAsync();
        var access = (await (await _client.LoginAsync(email, ApiFactory.Password)).JsonAsync()).Text("accessToken");

        var ok = await _client.SendAsync(HttpMethod.Get, "/api/me", access);
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal(email, (await ok.JsonAsync()).Text("email"));

        foreach (var denied in new[]
                 {
                     await _client.GetAsync("/api/me"),
                     await _client.SendAsync(HttpMethod.Get, "/api/me", access[..^4] + "AAAA")
                 })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);
            Assert.Equal("unauthorized", (await denied.JsonAsync()).Text("code"));
        }
    }

    [Fact]
    public async Task Login_attempts_are_rate_limited()
    {
        await using var limited = factory.WithWebHostBuilder(b => b.UseSetting("RateLimit:AuthPerMinute", "2"));
        var client = limited.CreateClient(new() { BaseAddress = new Uri("https://localhost") });

        // Três tentativas; se a janela virar no meio, uma quarta e uma quinta garantem o bloqueio.
        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 5; i++) statuses.Add((await client.LoginAsync("x@aph.test", "x")).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, statuses[0]);
        Assert.Contains(HttpStatusCode.TooManyRequests, statuses);
    }
}
