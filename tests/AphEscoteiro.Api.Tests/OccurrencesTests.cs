using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using AphEscoteiro.Domain.Entities;
using AphEscoteiro.Domain.Enums;
using AphEscoteiro.Infrastructure.Persistences;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AphEscoteiro.Api.Tests;

public class OccurrencesTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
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

    private static string NewNumber() => Random.Shared.NextInt64(1_000_000_000, 9_999_999_999).ToString();

    private Task<Guid> SaveActivityAsync(int startsInDays, string? young, params Session[] team) => DbAsync(async db =>
    {
        var start = DateTime.UtcNow.AddDays(startsInDays);
        var activity = new Activity(Guid.NewGuid(), "Acampamento", "Descrição", "Atibaia/SP", start, start.AddDays(3), []);
        db.Activities.Add(activity);
        foreach (var member in team)
        {
            var membership = ActivityMembership.Request(activity.Id, member.UserId);
            membership.Approve(null);
            db.ActivityMemberships.Add(membership);
        }
        if (young is not null)
        {
            var participant = await db.Participants.FirstOrDefaultAsync(p => p.RegistrationNumber == young);
            if (participant is null)
                db.Participants.Add(participant = new Participant(young, "Lucas", new DateOnly(2012, 3, 14), "42º Tupã", "Escoteiro"));
            db.ActivityEnrollments.Add(new ActivityEnrollment(activity.Id, participant.Id));
        }
        await db.SaveChangesAsync();
        return activity.Id;
    });

    /// <summary>Corpo como o app envia: campos opcionais vazios são omitidos.</summary>
    private static JsonObject Body(string young, Guid activityId, DateTime? occurredAt = null) => new()
    {
        ["participantRegistrationNumber"] = young,
        ["activityId"] = activityId.ToString().ToUpperInvariant(),
        ["occurredAt"] = Iso(occurredAt ?? DateTime.UtcNow.AddMinutes(-30)),
        ["type"] = "trauma",
        ["chiefComplaint"] = "Corte na mão",
        ["initialDescription"] = "",
        ["procedures"] = new JsonArray("Curativo"),
        ["vitalSigns"] = new JsonArray(new JsonObject { ["measuredAt"] = Iso(DateTime.UtcNow.AddMinutes(-20)), ["heartRate"] = 92, ["temperature"] = 36.5 }),
        ["referral"] = new JsonObject { ["type"] = "return_to_activity" }
    };

    private static string Iso(DateTime utc) => utc.ToString("yyyy-MM-ddTHH:mm:ssZ");

    private Task<HttpResponseMessage> PostAsync(Session s, JsonObject body, string? key = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/occurrences") { Content = JsonContent.Create(body) };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", s.Access);
        if (key != "") request.Headers.Add("Idempotency-Key", key ?? Guid.NewGuid().ToString());
        return _client.SendAsync(request);
    }

    private Task<HttpResponseMessage> GetAsync(Session s, string path) => _client.SendAsync(HttpMethod.Get, path, s.Access);
    private async Task<List<JsonElement>> ListAsync(Session s, string path) => [.. (await (await GetAsync(s, path)).JsonAsync()).EnumerateArray()];

    private async Task<Guid> RegisterAsync(Session s, string young, Guid activity, DateTime? at = null)
    {
        var response = await PostAsync(s, Body(young, activity, at));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.JsonAsync()).GetProperty("id").GetGuid();
    }

    private static async Task AssertErrorAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal(code, (await response.JsonAsync()).Text("code"));
    }

    [Fact]
    public async Task Registered_occurrence_follows_the_contract()
    {
        var me = await SignInAsync();
        var young = NewNumber();
        var activity = await SaveActivityAsync(-1, young, me);

        var response = await PostAsync(me, Body(young, activity));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.JsonAsync();
        Assert.Equal(young, created.GetProperty("participant").Text("registrationNumber"));
        Assert.Equal(activity, created.GetProperty("activity").GetProperty("id").GetGuid());
        Assert.Equal("trauma", created.Text("type"));
        Assert.Equal("", created.Text("initialDescription")); // o app exige o campo, mesmo vazio
        Assert.Equal("return_to_activity", created.GetProperty("referral").Text("type"));
        Assert.Equal("Ana Paula Ribeiro", created.Text("registeredBy"));
        Assert.EndsWith("Z", created.Text("occurredAt"));
        var vitals = Assert.Single(created.GetProperty("vitalSigns").EnumerateArray());
        Assert.Equal(92, vitals.GetProperty("heartRate").GetInt32());
        Assert.Equal(36.5, vitals.GetProperty("temperature").GetDouble());

        var fetched = await GetAsync(me, response.Headers.Location!.PathAndQuery);
        Assert.Equal(created.GetRawText(), (await fetched.JsonAsync()).GetRawText());
        Assert.Single(await ListAsync(me, "/api/occurrences?mine=true"));
    }

    [Fact]
    public async Task Resending_never_duplicates_even_simultaneously()
    {
        var me = await SignInAsync();
        var young = NewNumber();
        var body = Body(young, await SaveActivityAsync(-1, young, me));
        var key = Guid.NewGuid().ToString();

        var responses = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => PostAsync(me, (JsonObject)body.DeepClone(), key)));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));
        var ids = await Task.WhenAll(responses.Select(async r => (await r.JsonAsync()).GetProperty("id").GetGuid()));
        Assert.Single(ids.Distinct());
        Assert.Single(await ListAsync(me, "/api/occurrences"));
    }

    [Fact]
    public async Task Same_key_with_edited_content_is_refused_instead_of_silently_ignored()
    {
        var me = await SignInAsync();
        var young = NewNumber();
        var body = Body(young, await SaveActivityAsync(-1, young, me));
        var key = Guid.NewGuid().ToString();
        await PostAsync(me, body, key);

        body["chiefComplaint"] = "Fratura";

        await AssertErrorAsync(await PostAsync(me, body, key), HttpStatusCode.Conflict, "occurrence_already_registered");
    }

    [Fact]
    public async Task The_same_key_from_another_professional_is_independent()
    {
        var (one, two) = (await SignInAsync(), await SignInAsync());
        var young = NewNumber();
        var body = Body(young, await SaveActivityAsync(-1, young, one, two));
        var key = Guid.NewGuid().ToString();
        var first = (await (await PostAsync(one, body, key)).JsonAsync()).GetProperty("id").GetGuid();
        var second = (await (await PostAsync(two, body, key)).JsonAsync()).GetProperty("id").GetGuid();
        Assert.NotEqual(first, second);
    }

    public static TheoryData<string, string, string> InvalidBodies => new()
    {
        { "participantRegistrationNumber", "null", "Selecione o participante." },
        { "activityId", "null", "Selecione a atividade." },
        { "type", "null", "Escolha o tipo de ocorrência." },
        { "chiefComplaint", "\"  \"", "Descreva a queixa principal." },
        { "occurredAt", "null", "Informe a data e o horário do atendimento." },
        { "occurredAt", "\"2026-01-10T10:00:00\"", "O horário do atendimento deve informar o fuso." },
        { "occurredAt", "\"2999-01-10T10:00:00Z\"", "O horário do atendimento está no futuro. Confira a data e a hora." },
        { "procedures", "[\" \"]", "Registre ao menos um procedimento ou a intervenção realizada." },
        { "referral", "null", "Informe o encaminhamento." },
        { "referral", """{"type":"health_unit"}""", "Informe para onde o jovem foi encaminhado." },
        { "vitalSigns", "[null]", "Informe o horário dos sinais vitais." },
        { "vitalSigns", """[{"measuredAt":"2026-01-10T10:00:00Z","heartRate":900}]""", "FC fora da faixa esperada (20–250). Confira o valor." },
        { "vitalSigns", """[{"measuredAt":"2026-01-10T10:00:00Z","temperature":29.9}]""", "Temperatura fora da faixa esperada (30–43). Confira o valor." }
    };

    [Theory]
    [MemberData(nameof(InvalidBodies))]
    public async Task Invalid_data_is_explained(string field, string value, string message)
    {
        var me = await SignInAsync();
        var young = NewNumber();
        var body = Body(young, await SaveActivityAsync(-1, young, me));
        body[field] = JsonNode.Parse(value);

        var response = await PostAsync(me, body);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal(message, (await response.JsonAsync()).Text("detail"));
        Assert.Empty(await ListAsync(me, "/api/occurrences"));
    }

    [Fact]
    public async Task Malformed_values_and_missing_key_are_refused()
    {
        var me = await SignInAsync();
        var young = NewNumber();
        var body = Body(young, await SaveActivityAsync(-1, young, me));
        await AssertErrorAsync(await PostAsync(me, body, ""), HttpStatusCode.UnprocessableEntity, "validation_error");
        await AssertErrorAsync(await PostAsync(me, body, "abc"), HttpStatusCode.BadRequest, "invalid_request");
        body["type"] = "xyz";
        await AssertErrorAsync(await PostAsync(me, body), HttpStatusCode.BadRequest, "invalid_request");
    }

    [Fact]
    public async Task Registration_requires_team_enrollment_and_period()
    {
        var (me, outsider) = (await SignInAsync(), await SignInAsync());
        var young = NewNumber();
        var activity = await SaveActivityAsync(-1, young, me);

        await AssertErrorAsync(await PostAsync(outsider, Body(young, activity)), HttpStatusCode.Forbidden, "not_in_team");
        await AssertErrorAsync(await PostAsync(me, Body(NewNumber(), activity)), HttpStatusCode.UnprocessableEntity, "participant_not_enrolled");
        await AssertErrorAsync(await PostAsync(me, Body(young, Guid.NewGuid())), HttpStatusCode.NotFound, "activity_not_found");
        await AssertErrorAsync(await PostAsync(me, Body(young, activity, DateTime.UtcNow.AddDays(-5))), HttpStatusCode.UnprocessableEntity, "outside_activity_period");
        await AssertErrorAsync(await PostAsync(me, Body(young, await SaveActivityAsync(10, young, me))), HttpStatusCode.UnprocessableEntity, "outside_activity_period");
    }

    [Fact]
    public async Task Draft_can_be_sent_after_the_activity_ended()
    {
        var me = await SignInAsync();
        var young = NewNumber();
        var activity = await SaveActivityAsync(-10, young, me);
        await RegisterAsync(me, young, activity, DateTime.UtcNow.AddDays(-8));
    }

    [Fact]
    public async Task History_is_complete_during_a_shared_activity_and_restricted_afterwards()
    {
        var (author, current, former, outsider) = (await SignInAsync(), await SignInAsync(), await SignInAsync(), await SignInAsync());
        var young = NewNumber();
        var old = await SaveActivityAsync(-20, young, author);
        var recent = await SaveActivityAsync(-1, young, author, current);
        await SaveActivityAsync(-15, young, former);
        var oldId = await RegisterAsync(author, young, old, DateTime.UtcNow.AddDays(-19));
        var recentId = await RegisterAsync(author, young, recent);
        var path = $"/api/participants/{young}/occurrences";

        Assert.Equal([recentId, oldId], (await ListAsync(current, path)).Select(o => o.GetProperty("id").GetGuid()));
        Assert.Equal(HttpStatusCode.OK, (await GetAsync(current, $"/api/occurrences/{oldId}")).StatusCode);

        // Já atuou com o jovem, mas a atividade terminou: não vê o que aconteceu em outras atividades.
        Assert.Empty(await ListAsync(former, path));
        await AssertErrorAsync(await GetAsync(former, $"/api/occurrences/{oldId}"), HttpStatusCode.NotFound, "occurrence_not_found");

        await AssertErrorAsync(await GetAsync(outsider, path), HttpStatusCode.Forbidden, "participant_not_allowed");
        await AssertErrorAsync(await GetAsync(outsider, $"/api/occurrences/{oldId}"), HttpStatusCode.NotFound, "occurrence_not_found");
        Assert.Empty(await ListAsync(current, "/api/occurrences")); // a lista é só do que a própria pessoa registrou
    }

    [Fact]
    public async Task Reading_occurrences_is_audited()
    {
        var me = await SignInAsync();
        var young = NewNumber();
        var id = await RegisterAsync(me, young, await SaveActivityAsync(-1, young, me));
        var missing = Guid.NewGuid();

        await GetAsync(me, $"/api/occurrences/{id}");
        await GetAsync(me, $"/api/participants/{young}/occurrences");
        await GetAsync(me, $"/api/occurrences/{missing}");

        var logs = await DbAsync(db => db.AccessLogs.Where(l => l.UserId == me.UserId).OrderBy(l => l.CreatedAt).ToListAsync());
        Assert.Equal(
            [
                (AccessAction.Occurrence, true, young, (Guid?)id),
                (AccessAction.ParticipantOccurrences, true, young, null),
                (AccessAction.Occurrence, false, null, missing)
            ],
            logs.Select(l => (l.Action, l.Granted, l.RegistrationNumber, l.OccurrenceId)));
    }

    [Fact]
    public async Task Dashboard_summarizes_the_professional()
    {
        var me = await SignInAsync();
        var empty = await (await GetAsync(me, "/api/me/dashboard")).JsonAsync();
        Assert.Equal(0, empty.GetProperty("totalOccurrences").GetInt32());
        Assert.Equal(JsonValueKind.Null, empty.GetProperty("currentActivity").ValueKind);
        Assert.Empty(empty.GetProperty("recentOccurrences").EnumerateArray());

        var young = NewNumber();
        var current = await SaveActivityAsync(-1, young, me);
        await SaveActivityAsync(5, null, me);
        await SaveActivityAsync(-30, null, me);
        var (invited, requested) = (await SaveActivityAsync(5, null), await SaveActivityAsync(5, null));
        await DbAsync(async db =>
        {
            db.ActivityMemberships.Add(ActivityMembership.Invite(invited, me.UserId, "Juliana", null));
            db.ActivityMemberships.Add(ActivityMembership.Request(requested, me.UserId));
            return await db.SaveChangesAsync();
        });
        var ids = new List<Guid>();
        for (var hoursAgo = 4; hoursAgo >= 1; hoursAgo--) ids.Insert(0, await RegisterAsync(me, young, current, DateTime.UtcNow.AddHours(-hoursAgo)));

        var json = await (await GetAsync(me, "/api/me/dashboard")).JsonAsync();

        Assert.Equal(4, json.GetProperty("totalOccurrences").GetInt32());
        Assert.Equal(2, json.GetProperty("linkedActivities").GetInt32());
        Assert.Equal(2, json.GetProperty("pendingItems").GetInt32());
        Assert.Equal(current, json.GetProperty("currentActivity").GetProperty("id").GetGuid());
        Assert.Equal(ids.Take(3), json.GetProperty("recentOccurrences").EnumerateArray().Select(o => o.GetProperty("id").GetGuid()));
    }

    [Theory]
    [InlineData("/api/occurrences")]
    [InlineData("/api/me/dashboard")]
    public async Task Occurrences_require_login(string path) =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync(path)).StatusCode);
}
