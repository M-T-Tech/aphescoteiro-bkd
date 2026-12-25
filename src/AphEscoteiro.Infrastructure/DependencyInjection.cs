using AphEscoteiro.Application.Abstractions;
using AphEscoteiro.Infrastructure.Email;
using AphEscoteiro.Infrastructure.Paxtu;
using AphEscoteiro.Infrastructure.Persistences;
using AphEscoteiro.Infrastructure.Persistences.Repositories;
using AphEscoteiro.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AphEscoteiro.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Configure ConnectionStrings:Default.");

        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<AppDbContext>());
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IActivityRepository, ActivityRepository>();
        services.AddScoped<IParticipantRepository, ParticipantRepository>();
        services.AddScoped<IOccurrenceRepository, OccurrenceRepository>();
        services.AddScoped<IAccessLogRepository, AccessLogRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IPasswordResetTokenRepository, PasswordResetTokenRepository>();

        services.AddSingleton(new JwtOptions(configuration));
        services.AddSingleton<ITokenService, TokenService>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<IEmailSender, LogEmailSender>();

        if (configuration["Paxtu:Mode"] == "Fake") services.AddSingleton<IPaxtuClient, FakePaxtuClient>();
        else services.AddSingleton<IPaxtuClient, UnavailablePaxtuClient>();
        return services;
    }
}
