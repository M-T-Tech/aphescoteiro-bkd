using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AphEscoteiro.Application.Abstractions;
using AphEscoteiro.Domain.Entities;
using AphEscoteiro.Domain.Enums;
using AphEscoteiro.Infrastructure.Persistences;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace AphEscoteiro.Api.Tests;

/// <summary>API completa em memória sobre um PostgreSQL real e descartável (exige Docker).</summary>
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string Password = "senha-de-teste";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18-alpine").Build();

    public FakeEmailSender Emails { get; } = new();
    public ShiftedClock Clock { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", _postgres.GetConnectionString());
        builder.UseSetting("Jwt:Secret", "segredo-usado-somente-nos-testes-automatizados");
        builder.UseSetting("Paxtu:Mode", "Fake");
        builder.UseSetting("RateLimit:AuthPerMinute", "10000");
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IEmailSender>(Emails);
            services.AddSingleton<TimeProvider>(Clock);
        });
    }

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    public HttpClient CreateHttpsClient() =>
        CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    /// <summary>Cada teste usa o próprio usuário, para não interferir nos outros.</summary>
    public async Task<string> CreateUserAsync()
    {
        var email = $"{Guid.NewGuid():N}@aph.test";
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        db.Users.Add(new User("Ana Paula Ribeiro", email, hasher.Hash(Password), AphStatus.Trainee));
        await db.SaveChangesAsync();
        return email;
    }
}

public class FakeEmailSender : IEmailSender
{
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, string> _tokens = new();

    public string? TokenFor(string email) => _tokens.GetValueOrDefault(email);

    public Task SendPasswordResetAsync(string email, string token, CancellationToken ct)
    {
        _tokens[email] = token;
        return Task.CompletedTask;
    }
}

public class ShiftedClock : TimeProvider
{
    public TimeSpan Offset { get; set; }
    public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + Offset;
}

public static class HttpHelpers
{
    public static async Task<JsonElement> JsonAsync(this HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    public static string Text(this JsonElement json, string property) => json.GetProperty(property).GetString()!;

    public static Task<HttpResponseMessage> LoginAsync(this HttpClient client, string email, string password) =>
        client.PostAsJsonAsync("/api/auth/login", new { email, password });

    public static Task<HttpResponseMessage> RefreshAsync(this HttpClient client, string refreshToken) =>
        client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken });

    public static Task<HttpResponseMessage> SendAsync(this HttpClient client, HttpMethod method, string path,
        string accessToken, object? body = null)
    {
        var request = new HttpRequestMessage(method, path) { Content = body is null ? null : JsonContent.Create(body) };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client.SendAsync(request);
    }
}
