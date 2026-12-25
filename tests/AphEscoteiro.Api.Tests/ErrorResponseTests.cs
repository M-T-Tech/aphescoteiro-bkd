using System.Collections.Concurrent;
using System.Net;
using System.Text;
using AphEscoteiro.Application.Abstractions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AphEscoteiro.Api.Tests;

public class ErrorResponseTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateHttpsClient();

    private async Task<string> AccessTokenAsync() =>
        (await (await _client.LoginAsync(await factory.CreateUserAsync(), ApiFactory.Password)).JsonAsync()).Text("accessToken");

    private static StringContent Json(string body) => new(body, Encoding.UTF8, "application/json");

    /// <summary>Todo erro tem o mesmo formato, com mensagem para o usuário.</summary>
    private static async Task<System.Text.Json.JsonElement> AssertErrorAsync(HttpResponseMessage response, int status, string code)
    {
        Assert.Equal(status, (int)response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var json = await response.JsonAsync();
        Assert.Equal(code, json.Text("code"));
        Assert.Equal(status, json.GetProperty("status").GetInt32());
        foreach (var property in new[] { "type", "title", "detail", "traceId" }) Assert.NotEmpty(json.Text(property));
        return json;
    }

    [Fact]
    public async Task Framework_errors_use_the_same_format()
    {
        var token = await AccessTokenAsync();
        await AssertErrorAsync(await _client.GetAsync("/api/me"), 401, "unauthorized");
        await AssertErrorAsync(await _client.GetAsync("/api/nada"), 404, "not_found");
        await AssertErrorAsync(await _client.SendAsync(HttpMethod.Get, "/api/activities/nao-e-guid", token), 404, "not_found");
        await AssertErrorAsync(await _client.SendAsync(HttpMethod.Delete, "/api/me", token), 405, "method_not_allowed");
        await AssertErrorAsync(await _client.PostAsync("/api/auth/login", new StringContent("a=b")), 415, "unsupported_media_type");
    }

    [Theory]
    [InlineData("{", null)]
    [InlineData("", null)]
    [InlineData("null", null)]
    [InlineData("""{"email": 5, "password": "x"}""", "email")]
    public async Task Unreadable_body_is_explained_without_internal_details(string body, string? field)
    {
        var json = await AssertErrorAsync(await _client.PostAsync("/api/auth/login", Json(body)), 400, "invalid_request");

        Assert.Equal(field is not null, json.TryGetProperty("errors", out var errors));
        if (field is not null) Assert.Equal(field, Assert.Single(errors.EnumerateObject()).Name);
        Assert.DoesNotContain("System.", json.GetRawText());
        Assert.DoesNotContain("AphEscoteiro", json.GetRawText());
    }

    [Fact]
    public async Task Invalid_query_value_names_the_field()
    {
        var response = await _client.SendAsync(HttpMethod.Get, "/api/activities?scope=xyz", await AccessTokenAsync());
        Assert.Equal("Valor inválido em: scope.", (await AssertErrorAsync(response, 400, "invalid_request")).Text("detail"));
    }

    [Fact]
    public async Task Error_is_complete_whatever_the_accept_header()
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login") { Content = Json("{}") };
        request.Headers.Accept.ParseAdd("text/html");
        var json = await AssertErrorAsync(await _client.SendAsync(request), 422, "validation_error");
        Assert.Equal("Informe e-mail e senha.", json.Text("detail"));
    }

    [Fact]
    public async Task Rate_limit_says_when_to_retry()
    {
        await using var limited = factory.WithWebHostBuilder(b => b.UseSetting("RateLimit:AuthPerMinute", "1"));
        var client = limited.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        HttpResponseMessage response;
        var attempts = 0;
        do response = await client.LoginAsync("x@aph.test", "x");
        while (response.StatusCode != HttpStatusCode.TooManyRequests && ++attempts < 5);

        await AssertErrorAsync(response, 429, "too_many_requests");
        Assert.InRange(response.Headers.RetryAfter!.Delta!.Value.TotalSeconds, 1, 60);
    }

    [Fact]
    public async Task Database_outage_is_503()
    {
        await using var offline = factory.WithWebHostBuilder(b =>
            b.UseSetting("ConnectionStrings:Default", "Host=127.0.0.1;Port=1;Database=x;Username=x;Password=x;Timeout=2"));
        var client = offline.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        await AssertErrorAsync(await client.LoginAsync("x@aph.test", "x"), 503, "service_unavailable");
    }

    [Fact]
    public async Task Unexpected_error_is_logged_but_not_exposed()
    {
        var logs = new LogCollector();
        await using var broken = factory.WithWebHostBuilder(b => b.ConfigureTestServices(services =>
        {
            services.AddSingleton<IEmailSender, BrokenEmailSender>();
            services.AddSingleton<ILoggerProvider>(logs);
        }));
        var client = broken.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        var email = await factory.CreateUserAsync();

        var json = await AssertErrorAsync(
            await client.PostAsync("/api/auth/forgot-password", Json($$"""{"email":"{{email}}"}""")), 500, "server_error");

        Assert.DoesNotContain(BrokenEmailSender.Secret, json.GetRawText());
        Assert.Contains(logs.Exceptions, e => e.Message == BrokenEmailSender.Secret);
    }

    private class BrokenEmailSender : IEmailSender
    {
        public const string Secret = "detalhe interno do servidor";
        public Task SendPasswordResetAsync(string email, string token, CancellationToken ct) => throw new InvalidOperationException(Secret);
    }

    private sealed class LogCollector : ILoggerProvider, ILogger
    {
        public ConcurrentQueue<Exception> Exceptions { get; } = new();
        public ILogger CreateLogger(string categoryName) => this;
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (exception is not null) Exceptions.Enqueue(exception);
        }
        public void Dispose() { }
    }
}
