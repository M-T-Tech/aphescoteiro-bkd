using System.Net;
using System.Net.Http.Json;

namespace AphEscoteiro.Api.Tests;

public class PasswordTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string NewPassword = "outra-senha-boa";
    private readonly HttpClient _client = factory.CreateHttpsClient();

    [Fact]
    public async Task Change_password_keeps_this_device_and_signs_out_the_others()
    {
        var email = await factory.CreateUserAsync();
        var phone = await (await _client.LoginAsync(email, ApiFactory.Password)).JsonAsync();
        var other = await (await _client.LoginAsync(email, ApiFactory.Password)).JsonAsync();

        var response = await _client.SendAsync(HttpMethod.Put, "/api/me/password", phone.Text("accessToken"),
            new { currentPassword = ApiFactory.Password, newPassword = NewPassword });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.RefreshAsync(phone.Text("refreshToken"))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.RefreshAsync(other.Text("refreshToken"))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.LoginAsync(email, ApiFactory.Password)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.LoginAsync(email, NewPassword)).StatusCode);
    }

    [Theory]
    [InlineData("errada", NewPassword, "A senha atual não confere.")]
    [InlineData(ApiFactory.Password, "curta", "A nova senha deve ter pelo menos 8 caracteres.")]
    [InlineData(ApiFactory.Password, ApiFactory.Password, "A nova senha deve ser diferente da atual.")]
    public async Task Invalid_password_change_returns_422_and_not_401(string current, string next, string message)
    {
        var email = await factory.CreateUserAsync();
        var login = await (await _client.LoginAsync(email, ApiFactory.Password)).JsonAsync();

        var response = await _client.SendAsync(HttpMethod.Put, "/api/me/password", login.Text("accessToken"),
            new { currentPassword = current, newPassword = next });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal(message, (await response.JsonAsync()).Text("detail"));
    }

    [Fact]
    public async Task Forgotten_password_can_be_reset_once()
    {
        var email = await factory.CreateUserAsync();
        var login = await (await _client.LoginAsync(email, ApiFactory.Password)).JsonAsync();
        Assert.Equal(HttpStatusCode.NoContent, (await ForgotAsync(email)).StatusCode);
        var body = new { token = factory.Emails.TokenFor(email), newPassword = NewPassword };

        Assert.Equal(HttpStatusCode.NoContent, (await _client.PostAsJsonAsync("/api/auth/reset-password", body)).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await _client.LoginAsync(email, NewPassword)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.RefreshAsync(login.Text("refreshToken"))).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity,
            (await _client.PostAsJsonAsync("/api/auth/reset-password", body)).StatusCode);
    }

    [Fact]
    public async Task Forgot_password_does_not_reveal_unknown_emails()
    {
        Assert.Equal(HttpStatusCode.NoContent, (await ForgotAsync("ninguem@aph.test")).StatusCode);
        Assert.Null(factory.Emails.TokenFor("ninguem@aph.test"));
    }

    private Task<HttpResponseMessage> ForgotAsync(string email) =>
        _client.PostAsJsonAsync("/api/auth/forgot-password", new { email });
}
