using AphEscoteiro.Application.Activities;
using AphEscoteiro.Application.Auth;
using AphEscoteiro.Application.Dashboard;
using AphEscoteiro.Application.Occurrences;
using AphEscoteiro.Application.Participants;
using Microsoft.Extensions.DependencyInjection;

namespace AphEscoteiro.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<AuthService>();
        services.AddScoped<ActivityService>();
        services.AddScoped<ParticipantService>();
        services.AddScoped<OccurrenceService>();
        services.AddScoped<DashboardService>();
        return services;
    }
}
