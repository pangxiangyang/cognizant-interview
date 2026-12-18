using System.Net;
using System.Text.Json.Nodes;
using Claims.Api.Data;
using Claims.Api.Notifications;
using Claims.Api.Outbox;
using Claims.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Claims.Api.Tests;

[Collection(nameof(ApiCollection))]
public class OutboxTests(ApiFixture api)
{
    [Fact]
    public async Task Every_status_change_leaves_an_event_waiting_to_be_published()
    {
        var (id, _, _) = await ClaimUnderReview();

        var events = (await MessagesFor(id)).Select(m => m.Read()).ToList();

        Assert.Equal([ClaimStatus.Submitted, ClaimStatus.UnderReview], events.Select(e => e.To));
    }

    [Fact]
    public async Task Refused_action_leaves_no_event()
    {
        var (id, _, olivia) = await ClaimUnderReview();

        await olivia.Post($"/api/staff/claims/{id}/settle", expected: HttpStatusCode.UnprocessableEntity);

        Assert.Equal(2, (await MessagesFor(id)).Count);
    }

    [Fact]
    public async Task Claimant_is_told_why_the_claim_was_rejected()
    {
        var (id, mei, olivia) = await ClaimUnderReview();
        await olivia.Post($"/api/staff/claims/{id}/reject", new { reason = "Policy lapsed" });

        await ProcessAll();

        Assert.Contains((await NotificationsFor(mei, id)), n => n.Contains("Policy lapsed"));
        Assert.All(await MessagesFor(id), m => Assert.NotNull(m.ProcessedAt));
    }

    [Fact]
    public async Task Claimant_only_sees_their_own_notifications()
    {
        var (id, _, _) = await ClaimUnderReview();
        var arjun = await api.LoginAsync(ApiFixture.Arjun);

        await ProcessAll();

        Assert.Empty(await NotificationsFor(arjun, id));
    }

    [Fact]
    public async Task Same_event_delivered_twice_notifies_once()
    {
        var (id, mei, _) = await ClaimUnderReview();
        await ProcessAll();
        var before = (await NotificationsFor(mei, id)).Count;
        var repeated = (await MessagesFor(id))[0].Read();

        await using var scope = api.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(repeated, default);

        Assert.True(before > 0);
        Assert.Equal(before, (await NotificationsFor(mei, id)).Count);
    }

    [Fact]
    public async Task Failed_delivery_is_kept_and_retried()
    {
        var (id, mei, _) = await ClaimUnderReview();

        await ProcessAll(new FailsFor(id));
        var failed = await MessagesFor(id);
        Assert.All(failed, m => Assert.Null(m.ProcessedAt));
        Assert.All(failed, m => Assert.True(m.Attempts > 0));
        Assert.All(failed, m => Assert.Contains("Broker is down", m.LastError));

        await ProcessAll();
        Assert.All(await MessagesFor(id), m => Assert.NotNull(m.ProcessedAt));
        Assert.Equal(2, (await NotificationsFor(mei, id)).Count);
    }

    [Fact]
    public async Task One_failing_event_does_not_hold_up_the_others()
    {
        var (bad, _, _) = await ClaimUnderReview();
        var (good, _, _) = await ClaimUnderReview();

        await ProcessAll(new FailsFor(bad));

        Assert.All(await MessagesFor(good), m => Assert.NotNull(m.ProcessedAt));
    }

    [Fact]
    public async Task Event_that_keeps_failing_is_given_up_on()
    {
        var (id, _, _) = await ClaimUnderReview();

        for (var run = 0; run < 5; run++) await ProcessAll(new FailsFor(id), maxAttempts: 3);

        Assert.All(await MessagesFor(id), m => Assert.Equal(3, m.Attempts));
    }

    private async Task<(Guid Id, HttpClient Mei, HttpClient Olivia)> ClaimUnderReview()
    {
        var mei = await api.LoginAsync(ApiFixture.Mei);
        var olivia = await api.LoginAsync(ApiFixture.Olivia);
        var id = await mei.SubmitClaim();
        await olivia.Post($"/api/staff/claims/{id}/pick-up");
        return (id, mei, olivia);
    }

    /// <summary>Does what the background worker does, but on demand so tests don't have to wait for it.</summary>
    private async Task ProcessAll(IEventPublisher? publisher = null, int maxAttempts = 10)
    {
        await using var scope = api.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var processor = new OutboxProcessor(
            services.GetRequiredService<ClaimsDbContext>(),
            publisher ?? services.GetRequiredService<IEventPublisher>(),
            TimeProvider.System,
            Options.Create(new OutboxOptions { MaxAttempts = maxAttempts }),
            NullLogger<OutboxProcessor>.Instance);

        while (await processor.ProcessPendingAsync(default) > 0) { }
    }

    private async Task<List<OutboxMessage>> MessagesFor(Guid claimId)
    {
        await using var scope = api.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ClaimsDbContext>().Outbox.AsNoTracking()
            .Where(m => m.ClaimId == claimId).OrderBy(m => m.Id).ToListAsync();
    }

    private static async Task<List<string>> NotificationsFor(HttpClient claimant, Guid claimId) =>
        (await claimant.GetJson("/api/my/notifications")).AsArray()
            .Where(n => (Guid)n!["claimId"]! == claimId)
            .Select(n => (string)n!["message"]!)
            .ToList();

    private sealed class FailsFor(Guid claimId) : IEventPublisher
    {
        public Task PublishAsync(ClaimStatusChanged change, CancellationToken ct) =>
            change.ClaimId == claimId ? throw new InvalidOperationException("Broker is down") : Task.CompletedTask;
    }
}
