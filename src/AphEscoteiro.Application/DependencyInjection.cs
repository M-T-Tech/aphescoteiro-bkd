using AphEscoteiro.Application.Activities;
using AphEscoteiro.Application.Auth;
using Microsoft.Extensions.DependencyInjection;

namespace AphEscoteiro.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<AuthService>();
        services.AddScoped<ActivityService>();
        return services;
    }
}
