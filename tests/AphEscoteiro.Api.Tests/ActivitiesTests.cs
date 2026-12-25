using System.Net;
using System.Text.Json;
using AphEscoteiro.Domain.Entities;
using AphEscoteiro.Domain.Enums;
using AphEscoteiro.Infrastructure.Persistences;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AphEscoteiro.Api.Tests;

public class ActivitiesTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateHttpsClient();

    private record Session(Guid UserId, string Access);

    private async Task<Session> SignInAsync()
    {
        var json = await (await _client.LoginAsync(await factory.CreateUserAsync(), ApiFactory.Password)).JsonAsync();
        return new Session(json.GetProperty("user").GetProperty("id").GetGuid(), json.Text("accessToken"));
    }

    private async Task<Guid> SaveAsync(int startsInDays, params Func<Guid, ActivityMembership>[] memberships)
    {
        var start = DateTime.UtcNow.AddDays(startsInDays);
        var activity = new Activity(Guid.NewGuid(), "Acampamento", "Descrição", "Atibaia/SP", start, start.AddDays(2), ["Carlos", "Fernanda"], 30);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Activities.Add(activity);
        db.ActivityMemberships.AddRange(memberships.Select(create => create(activity.Id)));
        await db.SaveChangesAsync();
        return activity.Id;
    }

    private static Func<Guid, ActivityMembership> Invited(Session s) => id => ActivityMembership.Invite(id, s.UserId, "Juliana Prado", "Socorrista");
    private static Func<Guid, ActivityMembership> Requested(Session s) => id => ActivityMembership.Request(id, s.UserId);
    private static Func<Guid, ActivityMembership> Rejected(Session s) => id => { var m = ActivityMembership.Request(id, s.UserId); m.Reject(); return m; };
    private static Func<Guid, ActivityMembership> Approved(Session s) => id => { var m = ActivityMembership.Request(id, s.UserId); m.Approve("Coordenador de APH"); return m; };

    private Task<HttpResponseMessage> GetAsync(Session s, string path) => _client.SendAsync(HttpMethod.Get, path, s.Access);
    private Task<HttpResponseMessage> PostAsync(Session s, string path) => _client.SendAsync(HttpMethod.Post, path, s.Access);
    private async Task<JsonElement> ActivityAsync(Session s, Guid id) => await (await GetAsync(s, $"/api/activities/{id}")).JsonAsync();

    private async Task<List<Guid>> IdsAsync(Session s, string scope) =>
        [.. (await (await GetAsync(s, $"/api/activities?scope={scope}")).JsonAsync()).EnumerateArray().Select(a => a.GetProperty("id").GetGuid())];

    private async Task<Guid> InvitationIdAsync(Session s) =>
        (await (await GetAsync(s, "/api/me/invitations")).JsonAsync()).EnumerateArray().Single().GetProperty("id").GetGuid();

    [Fact]
    public async Task Scopes_split_activities_like_the_app_expects()
    {
        var me = await SignInAsync();
        var approved = await SaveAsync(-1, Approved(me));
        var requested = await SaveAsync(5, Requested(me));
        var invited = await SaveAsync(5, Invited(me));
        var open = await SaveAsync(5);
        var finishedMine = await SaveAsync(-10, Approved(me));
        var finishedOther = await SaveAsync(-10);

        var mine = await IdsAsync(me, "mine");
        var available = await IdsAsync(me, "available");

        Assert.Equal([finishedMine, approved, requested], mine);
        Assert.Superset(new HashSet<Guid> { requested, invited, open }, available.ToHashSet());
        Assert.DoesNotContain(approved, available);
        Assert.DoesNotContain(finishedMine, available);
        Assert.DoesNotContain(finishedOther, available);
        Assert.Equal(HttpStatusCode.BadRequest, (await GetAsync(me, "/api/activities?scope=xyz")).StatusCode);
    }

    [Fact]
    public async Task Detail_follows_the_contract()
    {
        var me = await SignInAsync();
        var pending = await SignInAsync();
        var id = await SaveAsync(-1, Approved(me), Requested(pending));

        var json = await ActivityAsync(me, id);

        Assert.Equal("in_progress", json.Text("status"));
        Assert.EndsWith("Z", json.Text("startsAt"));
        Assert.Equal(["Carlos", "Fernanda"], json.GetProperty("coordinators").EnumerateArray().Select(c => c.GetString()));
        Assert.Equal(1, json.GetProperty("aphTeamCount").GetInt32());
        var membership = json.GetProperty("myMembership");
        Assert.Equal("approved", membership.Text("status"));
        Assert.Contains("medical_record.read", membership.GetProperty("permissions").EnumerateArray().Select(p => p.GetString()));

        var other = (await ActivityAsync(pending, id)).GetProperty("myMembership");
        Assert.Equal("requested", other.Text("status"));
        Assert.Empty(other.GetProperty("permissions").EnumerateArray());

        // Só quem foi aprovado aparece na equipe.
        var member = Assert.Single((await (await GetAsync(pending, $"/api/activities/{id}/members")).JsonAsync()).EnumerateArray());
        Assert.Equal(me.UserId, member.GetProperty("id").GetGuid());
        Assert.Equal("Coordenador de APH", member.Text("role"));
    }

    [Fact]
    public async Task Accepting_an_invitation_joins_the_team_and_can_be_retried()
    {
        var me = await SignInAsync();
        var id = await SaveAsync(3, Invited(me));
        var invitation = await InvitationIdAsync(me);
        Assert.Equal(invitation, (await ActivityAsync(me, id)).GetProperty("myMembership").GetProperty("invitationId").GetGuid());

        for (var attempt = 0; attempt < 2; attempt++)
            Assert.Equal(HttpStatusCode.NoContent, (await PostAsync(me, $"/api/invitations/{invitation}/accept")).StatusCode);

        var membership = (await ActivityAsync(me, id)).GetProperty("myMembership");
        Assert.Equal("approved", membership.Text("status"));
        Assert.Equal("Socorrista", membership.Text("role"));
        Assert.Empty((await (await GetAsync(me, "/api/me/invitations")).JsonAsync()).EnumerateArray());
        Assert.Equal(HttpStatusCode.Conflict, (await PostAsync(me, $"/api/invitations/{invitation}/decline")).StatusCode);
    }

    [Fact]
    public async Task Declined_invitation_cannot_be_accepted_or_turned_into_a_request()
    {
        var me = await SignInAsync();
        var id = await SaveAsync(3, Invited(me));
        var invitation = await InvitationIdAsync(me);

        Assert.Equal(HttpStatusCode.NoContent, (await PostAsync(me, $"/api/invitations/{invitation}/decline")).StatusCode);

        Assert.Equal(HttpStatusCode.Conflict, (await PostAsync(me, $"/api/invitations/{invitation}/accept")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await PostAsync(me, $"/api/activities/{id}/requests")).StatusCode);
        Assert.Equal("declined", (await ActivityAsync(me, id)).GetProperty("myMembership").Text("status"));
    }

    [Fact]
    public async Task Invitation_of_someone_else_is_not_found()
    {
        var owner = await SignInAsync();
        var intruder = await SignInAsync();
        var id = await SaveAsync(3, Invited(owner));
        var invitation = await InvitationIdAsync(owner);

        Assert.Equal(HttpStatusCode.NotFound, (await PostAsync(intruder, $"/api/invitations/{invitation}/accept")).StatusCode);
        Assert.Equal(JsonValueKind.Null, (await ActivityAsync(intruder, id)).GetProperty("myMembership").ValueKind);
    }

    [Fact]
    public async Task A_request_cannot_be_self_approved_through_the_invitation_route()
    {
        var me = await SignInAsync();
        var id = await SaveAsync(3, Requested(me));
        await using var scope = factory.Services.CreateAsyncScope();
        var membership = await scope.ServiceProvider.GetRequiredService<AppDbContext>().ActivityMemberships.SingleAsync(m => m.ActivityId == id);

        Assert.Equal(HttpStatusCode.NotFound, (await PostAsync(me, $"/api/invitations/{membership.Id}/accept")).StatusCode);
    }

    [Fact]
    public async Task Requesting_participation_twice_creates_a_single_request()
    {
        var me = await SignInAsync();
        var id = await SaveAsync(3);

        var simultaneous = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => PostAsync(me, $"/api/activities/{id}/requests")));
        Assert.All(simultaneous, r => Assert.Contains(r.StatusCode, new[] { HttpStatusCode.NoContent, HttpStatusCode.Conflict }));
        Assert.Equal(HttpStatusCode.NoContent, (await PostAsync(me, $"/api/activities/{id}/requests")).StatusCode);

        Assert.Equal("requested", (await ActivityAsync(me, id)).GetProperty("myMembership").Text("status"));
    }

    [Fact]
    public async Task Requests_are_refused_when_they_make_no_sense()
    {
        var me = await SignInAsync();
        foreach (var id in new[]
                 {
                     await SaveAsync(-10), await SaveAsync(3, Approved(me)), await SaveAsync(3, Invited(me)), await SaveAsync(3, Rejected(me))
                 })
            Assert.Equal(HttpStatusCode.Conflict, (await PostAsync(me, $"/api/activities/{id}/requests")).StatusCode);

        var missing = await PostAsync(me, $"/api/activities/{Guid.NewGuid()}/requests");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal("activity_not_found", (await missing.JsonAsync()).Text("code"));
    }

    [Fact]
    public async Task Invitations_of_finished_activities_expire()
    {
        var me = await SignInAsync();
        var id = await SaveAsync(-10, Invited(me));
        var invitation = (await ActivityAsync(me, id)).GetProperty("myMembership").GetProperty("invitationId").GetGuid();

        Assert.Empty((await (await GetAsync(me, "/api/me/invitations")).JsonAsync()).EnumerateArray());
        Assert.Equal(HttpStatusCode.Conflict, (await PostAsync(me, $"/api/invitations/{invitation}/accept")).StatusCode);
    }

    [Theory]
    [InlineData("/api/activities")]
    [InlineData("/api/me/invitations")]
    public async Task Activities_require_login(string path) =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync(path)).StatusCode);
}
