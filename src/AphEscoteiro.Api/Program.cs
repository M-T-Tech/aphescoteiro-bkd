using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using AphEscoteiro.Api.Controllers;
using AphEscoteiro.Api.Errors;
using AphEscoteiro.Application;
using AphEscoteiro.Infrastructure;
using AphEscoteiro.Infrastructure.Persistences;
using AphEscoteiro.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Contrato com o app: enums em snake_case ("in_progress").
var enumConverter = new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false);
builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(enumConverter))
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = ApiErrorWriter.FromModelState;
        options.SuppressMapClientErrors = true; // 404, 415 etc. passam pelo UseStatusCodePages abaixo.
    });

// O documento OpenAPI é gerado com estas opções, mesmo usando controllers.
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(enumConverter));

builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<JwtOptions>((options, jwt) =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = jwt.SigningKey,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

builder.Services.AddAuthorization();

// Freia tentativas de senha. O limite é por IP, e um acampamento inteiro pode sair pelo mesmo.
var authAttemptsPerMinute = builder.Configuration.GetValue("RateLimit:AuthPerMinute", 30);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = (context, _) =>
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var wait))
            context.HttpContext.Response.Headers.RetryAfter = Math.Ceiling(wait.TotalSeconds).ToString("0");
        return ValueTask.CompletedTask;
    };
    options.AddPolicy(AuthController.RateLimitPolicy, context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = authAttemptsPerMinute, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();

app.UseExceptionHandler();
// Erros sem corpo gerados pelo próprio ASP.NET (401 do JWT, 404, 405, 415, 429).
app.UseStatusCodePages(context => ApiErrorWriter.WriteAsync(context.HttpContext, context.HttpContext.Response.StatusCode));
app.UseHttpsRedirection();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    await DevelopmentSeeder.MigrateAndSeedAsync(app.Services);
}

// Todo controller exige login, a menos que declare AllowAnonymous.
app.MapControllers().RequireAuthorization();

app.Run();
