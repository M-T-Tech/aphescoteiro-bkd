using System.Security.Cryptography;
using AphEscoteiro.Application.Abstractions;
using AphEscoteiro.Domain.Entities;
using AphEscoteiro.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AphEscoteiro.Infrastructure.Persistences;

/// <summary>
/// Aplica as migrations e cria dados fictícios, os mesmos do modo demonstração do app.
/// Somente para desenvolvimento.
/// </summary>
public static class DevelopmentSeeder
{
    public static async Task MigrateAndSeedAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();

        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var (email, password) = (configuration["Seed:Email"], configuration["Seed:Password"]);
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password)) return;

        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var ana = await FindOrAddUserAsync(db, "Ana Paula Ribeiro", email, () => hasher.Hash(password), AphStatus.Trainee, "Enfermeira");
        await SeedActivitiesAsync(db, hasher, ana);
        await db.SaveChangesAsync();
    }

    private static async Task SeedActivitiesAsync(AppDbContext db, IPasswordHasher hasher, User ana)
    {
        Activity[] samples =
        [
            Sample(1, "Acampamento Regional de Verão",
                "Acampamento de quatro dias com as tropas escoteiras e sênior da região, com atividades aquáticas, pioneiria e jornada noturna.",
                "Campo Escola Serra Azul — Atibaia/SP", Day(-1, 8), Day(2, 17), 186, "Carlos Menezes (Chefe de Campo)", "Fernanda Lopes"),
            Sample(2, "Jamboree Distrital", "Encontro de um dia entre os grupos do distrito, com oficinas e grande jogo.",
                "Parque Municipal das Águas — Bragança Paulista/SP", Day(20, 8), Day(20, 18), 240, "Roberto Siqueira"),
            Sample(3, "Atividade de Pioneiria — 42º Tupã", "Construção de pontes e torres com amarras. Uso de ferramentas de corte.",
                "Sede do Grupo 42º Tupã — São Paulo/SP", Day(7, 9), Day(7, 16), 38, "Juliana Prado"),
            Sample(4, "Excursão Trilha do Pico", "Trilha de nível moderado com a tropa sênior.",
                "Pico do Lopo — Extrema/MG", Day(-30, 7), Day(-30, 15), 24, "Marcos Teixeira"),
            Sample(5, "Acantonamento de Lobinhos", "Pernoite na sede com a alcateia. Atividades lúdicas e fogo de conselho.",
                "Sede do Grupo 15º Bandeirantes — Campinas/SP", Day(14, 15), Day(15, 12), 30, "Patrícia Gomes (Akelá)"),
            Sample(6, "Oficina de Primeiros Socorros — Ramo Sênior", "Oficina prática de primeiros socorros para jovens do ramo sênior.",
                "Centro Regional — São Paulo/SP", Day(40, 9), Day(40, 17), 45, "Diretoria Regional de Métodos Educativos")
        ];

        if (await db.Activities.AnyAsync(a => a.Id == samples[0].Id))
        {
            // Reposiciona as datas a cada início, para sempre haver uma atividade em andamento.
            foreach (var sample in samples)
                await db.Activities.Where(a => a.Id == sample.Id).ExecuteUpdateAsync(s => s
                    .SetProperty(a => a.StartsAt, sample.StartsAt).SetProperty(a => a.EndsAt, sample.EndsAt));
            return;
        }

        // Colegas sem acesso: a senha é aleatória e descartada.
        string RandomHash() => hasher.Hash(Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));
        var henrique = await FindOrAddUserAsync(db, "Henrique Alves", "henrique@aph.test", RandomHash, AphStatus.Certified, "Médico");
        var tiago = await FindOrAddUserAsync(db, "Tiago Moreira", "tiago@aph.test", RandomHash, AphStatus.Certified, "Socorrista");
        var beatriz = await FindOrAddUserAsync(db, "Beatriz Nogueira", "beatriz@aph.test", RandomHash, AphStatus.Certified, "Técnica de enfermagem");

        db.Activities.AddRange(samples);
        const string team = "Equipe de APH";
        db.ActivityMemberships.AddRange(
            Approved(samples[0], ana, team), Approved(samples[0], henrique, "Coordenador de APH"),
            Approved(samples[0], tiago, team), Approved(samples[0], beatriz, team),
            Approved(samples[1], ana, team), Approved(samples[1], henrique, "Coordenador de APH"), Approved(samples[1], tiago, team),
            ActivityMembership.Invite(samples[2].Id, ana.Id, "Juliana Prado", "Socorrista responsável"),
            Approved(samples[2], tiago, team),
            Approved(samples[3], ana, team), Approved(samples[3], beatriz, team),
            ActivityMembership.Request(samples[5].Id, ana.Id), Approved(samples[5], henrique, "Coordenador de APH"));
    }

    private static async Task<User> FindOrAddUserAsync(AppDbContext db, string name, string email, Func<string> passwordHash,
        AphStatus status, string profession)
    {
        var existing = await db.Users.FirstOrDefaultAsync(u => u.Email == User.NormalizeEmail(email));
        if (existing is not null) return existing;

        var user = new User(name, email, passwordHash(), status, "(11) 98765-4321", "Grupo Escoteiro 42º Tupã", profession);
        db.Users.Add(user);
        return user;
    }

    private static Activity Sample(int number, string name, string description, string location, DateTime startsAt, DateTime endsAt,
        int participants, params string[] coordinators) =>
        new(Guid.Parse($"A1000000-0000-0000-0000-{number:D12}"), name, description, location, startsAt, endsAt, coordinators, participants);

    private static ActivityMembership Approved(Activity activity, User user, string role)
    {
        var membership = ActivityMembership.Request(activity.Id, user.Id);
        membership.Approve(role);
        return membership;
    }

    /// <summary>Dia relativo a hoje, na hora de Brasília (UTC-3).</summary>
    private static DateTime Day(int offset, int hour) => DateTime.UtcNow.AddHours(-3).Date.AddDays(offset).AddHours(hour + 3);
}
