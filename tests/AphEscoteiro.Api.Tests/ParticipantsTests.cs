using System.Net;
using System.Text.Json;
using AphEscoteiro.Domain.Entities;
using AphEscoteiro.Domain.Enums;
using AphEscoteiro.Infrastructure.Persistences;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AphEscoteiro.Api.Tests;

public class ParticipantsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string WithRecord = "1234567", WithoutRecord = "6789012", PaxtuDown = "7890123";
    private readonly HttpClient _client = factory.CreateHttpsClient();

    private record Session(Guid UserId, string Access);

    private async Task<Session> SignInAsync()
    {
        var json = await (await _client.LoginAsync(await factory.CreateUserAsync(), ApiFactory.Password)).JsonAsync();
        return new Session(json.GetProperty("user").GetProperty("id").GetGuid(), json.Text("accessToken"));
    }

    private async Task<T> DbAsync<T>(Func<AppDbContext, Task<T>> action)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    /// <summary>Cria uma atividade com os jovens e, opcionalmente, o profissional na equipe.</summary>
    private Task<Guid> SaveAsync(Session user, MembershipStatus? status, int startsInDays, params (string Number, string Name)[] young) => DbAsync(async db =>
    {
        var start = DateTime.UtcNow.AddDays(startsInDays);
        var activity = new Activity(Guid.NewGuid(), "Acampamento", "Descrição", "Atibaia/SP", start, start.AddDays(2), []);
        db.Activities.Add(activity);
        foreach (var (number, name) in young)
        {
            var participant = await db.Participants.FirstOrDefaultAsync(p => p.RegistrationNumber == number);
            if (participant is null)
                db.Participants.Add(participant = new Participant(number, name, new DateOnly(2012, 3, 14), "42º Tupã", "Escoteiro",
                    number == WithRecord ? "Alergia grave a penicilina" : null));
            db.ActivityEnrollments.Add(new ActivityEnrollment(activity.Id, participant.Id));
        }
        if (status is not null)
        {
            var membership = status == MembershipStatus.Invited
                ? ActivityMembership.Invite(activity.Id, user.UserId, "Juliana", null)
                : ActivityMembership.Request(activity.Id, user.UserId);
            if (status == MembershipStatus.Approved) membership.Approve(null);
            if (status == MembershipStatus.Rejected) membership.Reject();
            db.ActivityMemberships.Add(membership);
        }
        await db.SaveChangesAsync();
        return activity.Id;
    });

    private static string NewNumber() => Random.Shared.NextInt64(1_000_000_000, 9_999_999_999).ToString();
    private Task<HttpResponseMessage> GetAsync(Session s, string path) => _client.SendAsync(HttpMethod.Get, path, s.Access);
    private Task<HttpResponseMessage> SearchAsync(Session s, string query) => GetAsync(s, $"/api/participants?query={Uri.EscapeDataString(query)}");
    private Task<List<AccessLog>> LogsAsync(Session s) =>
        DbAsync(db => db.AccessLogs.Where(l => l.UserId == s.UserId).OrderBy(l => l.CreatedAt).ToListAsync());

    private static async Task AssertErrorAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal(code, (await response.JsonAsync()).Text("code"));
    }

    [Fact]
    public async Task Profile_follows_the_contract_and_is_never_cached()
    {
        var me = await SignInAsync();
        await SaveAsync(me, MembershipStatus.Approved, -1, (WithRecord, "Lucas Andrade Silva"));

        var response = await GetAsync(me, $"/api/participants/{WithRecord}");

        Assert.True(response.Headers.CacheControl!.NoStore);
        var json = await response.JsonAsync();
        Assert.Equal(WithRecord, json.Text("registrationNumber"));
        Assert.Equal("2012-03-14", json.Text("birthDate"));
        Assert.True(json.GetProperty("hasMedicalAlerts").GetBoolean());
        Assert.Equal("Alergia grave a penicilina", json.Text("alertsSummary"));
    }

    [Theory]
    [InlineData("julia")]
    [InlineData("JÚLIA")]
    [InlineData("júl gonç")]
    [InlineData("goncalves  julia")]
    public async Task Search_ignores_accents_case_and_order(string query)
    {
        var me = await SignInAsync();
        var number = NewNumber();
        await SaveAsync(me, MembershipStatus.Approved, -1, (number, "Júlia Gonçalves"), (NewNumber(), "Pedro Lima"));

        var found = Assert.Single((await (await SearchAsync(me, query)).JsonAsync()).EnumerateArray());
        Assert.Equal(number, found.Text("registrationNumber"));
    }

    [Fact]
    public async Task Search_accepts_part_of_the_registration_with_hyphen()
    {
        var me = await SignInAsync();
        var number = NewNumber();
        await SaveAsync(me, MembershipStatus.Approved, -1, (number, "Júlia"));

        Assert.Single((await (await SearchAsync(me, $"{number[..9]}-{number[9..]}")).JsonAsync()).EnumerateArray());
        Assert.Single((await (await SearchAsync(me, number[2..8])).JsonAsync()).EnumerateArray());
    }

    [Fact]
    public async Task Search_treats_wildcards_as_text_and_requires_three_characters()
    {
        var me = await SignInAsync();
        await SaveAsync(me, MembershipStatus.Approved, -1, (NewNumber(), "Júlia"));

        Assert.Empty((await (await SearchAsync(me, "%%%")).JsonAsync()).EnumerateArray());
        await AssertErrorAsync(await SearchAsync(me, " ab "), HttpStatusCode.UnprocessableEntity, "validation_error");
        await AssertErrorAsync(await GetAsync(me, "/api/participants"), HttpStatusCode.UnprocessableEntity, "validation_error");
    }

    [Theory]
    [InlineData(null)]
    [InlineData(MembershipStatus.Invited)]
    [InlineData(MembershipStatus.Requested)]
    [InlineData(MembershipStatus.Rejected)]
    public async Task Only_approved_professionals_see_the_young(MembershipStatus? status)
    {
        var me = await SignInAsync();
        var number = NewNumber();
        var activity = await SaveAsync(me, status, -1, (number, "Restrito Teste"));

        Assert.Empty((await (await SearchAsync(me, "restrito")).JsonAsync()).EnumerateArray());
        await AssertErrorAsync(await GetAsync(me, $"/api/activities/{activity}/participants"), HttpStatusCode.Forbidden, "not_in_team");
        await AssertErrorAsync(await GetAsync(me, $"/api/participants/{number}"), HttpStatusCode.Forbidden, "participant_not_allowed");
        await AssertErrorAsync(await GetAsync(me, $"/api/participants/{number}/medical-record"), HttpStatusCode.Forbidden, "participant_not_allowed");
        // Jovem inexistente responde igual: não dá para descobrir quem está cadastrado.
        await AssertErrorAsync(await GetAsync(me, $"/api/participants/{NewNumber()}"), HttpStatusCode.Forbidden, "participant_not_allowed");
    }

    [Fact]
    public async Task Activity_lists_and_counts_its_young()
    {
        var me = await SignInAsync();
        var activity = await SaveAsync(me, MembershipStatus.Approved, -1, (NewNumber(), "Zeca"), (NewNumber(), "Ágata"));
        await SaveAsync(me, MembershipStatus.Approved, -1, (NewNumber(), "Outro"));

        var list = await (await GetAsync(me, $"/api/activities/{activity}/participants")).JsonAsync();

        Assert.Equal(["Ágata", "Zeca"], list.EnumerateArray().Select(p => p.Text("name")));
        Assert.Equal(2, (await (await GetAsync(me, $"/api/activities/{activity}")).JsonAsync()).GetProperty("participantsCount").GetInt32());
        await AssertErrorAsync(await GetAsync(me, $"/api/activities/{Guid.NewGuid()}/participants"), HttpStatusCode.NotFound, "activity_not_found");
    }

    [Fact]
    public async Task Medical_record_follows_the_contract()
    {
        var me = await SignInAsync();
        await SaveAsync(me, MembershipStatus.Approved, -1, (WithRecord, "Lucas"), (WithoutRecord, "Júlia"), (PaxtuDown, "Rafael"));

        var response = await GetAsync(me, $"/api/participants/{WithRecord}/medical-record");

        Assert.True(response.Headers.CacheControl!.NoStore);
        var json = await response.JsonAsync();
        Assert.Equal("O+", json.Text("bloodType"));
        Assert.Contains("Penicilina (anafilaxia)", json.GetProperty("allergies").EnumerateArray().Select(a => a.GetString()));
        Assert.Equal("Mãe", json.GetProperty("emergencyContacts")[0].Text("relationship"));
        Assert.Equal(JsonValueKind.Array, json.GetProperty("conditions").ValueKind);
        Assert.EndsWith("Z", json.Text("updatedAt"));

        await AssertErrorAsync(await GetAsync(me, $"/api/participants/{WithoutRecord}/medical-record"), HttpStatusCode.NotFound, "medical_record_unavailable");
        await AssertErrorAsync(await GetAsync(me, $"/api/participants/{PaxtuDown}/medical-record"), HttpStatusCode.ServiceUnavailable, "paxtu_unavailable");
    }

    [Fact]
    public async Task Medical_record_closes_when_the_activity_ends()
    {
        var me = await SignInAsync();
        var finished = await SaveAsync(me, MembershipStatus.Approved, -10, (WithRecord, "Lucas"));

        Assert.Equal(HttpStatusCode.OK, (await GetAsync(me, $"/api/participants/{WithRecord}")).StatusCode);
        await AssertErrorAsync(await GetAsync(me, $"/api/participants/{WithRecord}/medical-record"), HttpStatusCode.Forbidden, "medical_record_closed");
        var permissions = (await (await GetAsync(me, $"/api/activities/{finished}")).JsonAsync()).GetProperty("myMembership").GetProperty("permissions");
        Assert.DoesNotContain("medical_record.read", permissions.EnumerateArray().Select(p => p.GetString()));

        await SaveAsync(me, MembershipStatus.Approved, 3, (WithRecord, "Lucas"));
        Assert.Equal(HttpStatusCode.OK, (await GetAsync(me, $"/api/participants/{WithRecord}/medical-record")).StatusCode);
    }

    [Fact]
    public async Task Every_access_is_audited_including_denied_ones()
    {
        var me = await SignInAsync();
        var number = NewNumber();
        var activity = await SaveAsync(me, MembershipStatus.Approved, -1, (number, "Auditado Teste"));
        var stranger = NewNumber();

        await SearchAsync(me, "auditado");
        await GetAsync(me, $"/api/activities/{activity}/participants");
        await GetAsync(me, $"/api/participants/{number}");
        await GetAsync(me, $"/api/participants/{number}/medical-record");
        await GetAsync(me, $"/api/participants/{stranger}/medical-record");

        Assert.Equal(
            [
                (AccessAction.Search, true, number, null),
                (AccessAction.ActivityParticipants, true, null, activity),
                (AccessAction.Profile, true, number, null),
                (AccessAction.MedicalRecord, true, number, null),
                (AccessAction.MedicalRecord, false, stranger, null)
            ],
            (await LogsAsync(me)).Select(l => (l.Action, l.Granted, l.RegistrationNumber, l.ActivityId)));
    }

    [Fact]
    public async Task Without_paxtu_configured_no_fake_record_is_served()
    {
        var me = await SignInAsync();
        await SaveAsync(me, MembershipStatus.Approved, -1, (WithRecord, "Lucas"));
        await using var production = factory.WithWebHostBuilder(b => b.UseSetting("Paxtu:Mode", ""));
        var client = production.CreateClient(new() { BaseAddress = new Uri("https://localhost") });

        var response = await client.SendAsync(HttpMethod.Get, $"/api/participants/{WithRecord}/medical-record", me.Access);

        await AssertErrorAsync(response, HttpStatusCode.ServiceUnavailable, "paxtu_unavailable");
    }

    [Fact]
    public async Task Participants_require_login() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync($"/api/participants/{WithRecord}/medical-record")).StatusCode);
}
