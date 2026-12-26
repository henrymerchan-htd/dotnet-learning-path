using System.Net;
using System.Net.Http.Json;
using Library.Api.Controllers;
using Library.Api.IntegrationTests.Authorization;
using Library.Api.IntegrationTests.Database;
using Library.Application.Abstractions;
using Library.Application.Dtos;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;

namespace Library.Api.IntegrationTests.Jobs;

// Day 14 Step 8: the reminder WORK (OverdueReminderService) against real SQL, through the
// "run now" endpoint. A fake clock makes loans overdue; a fake notifier records who was "emailed".
// The database is SHARED, so every assertion is about OUR loan, never about totals.
[Collection(DatabaseCollection.Name)]
public class OverdueRemindersTests(SqlServerApiFactory factory)
{
    private const int SeedMemberId = 1;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;
    private readonly FakeTimeProvider _clock = new(DateTimeOffset.UtcNow);
    private readonly IOverdueNotifier _notifier = Substitute.For<IOverdueNotifier>();

    private HttpClient Librarian() => factory
        .WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            s.AddSingleton<TimeProvider>(_clock);
            s.AddSingleton(_notifier);
        }))
        .CreateClientAs(TestUsers.Librarian);

    private async Task<int> BorrowNewBookAsync(HttpClient client)
    {
        BookResponse book = await client.CreateBookAsync(_ct);
        return (await (await client.BorrowAsync(book.Id, SeedMemberId, _ct)).ReadAsync<LoanListItemResponse>(_ct)).LoanId;
    }

    private Task<HttpResponseMessage> RunNowAsync(HttpClient client) =>
        client.PostAsync("/api/jobs/overdue-reminders", null, _ct);

    private int RemindersFor(int loanId) =>
        _notifier.ReceivedCalls().Count(c => c.GetArguments()[0] is OverdueNotice n && n.LoanId == loanId);

    [Fact]
    public async Task OverdueLoan_GetsExactlyOneReminder_EvenWhenTheJobRunsTwice()
    {
        HttpClient client = Librarian();
        int loanId = await BorrowNewBookAsync(client);
        _clock.Advance(TimeSpan.FromDays(15));                       // the loan is for 14 days

        HttpResponseMessage first = await RunNowAsync(client);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.True((await first.ReadAsync<OverdueRemindersRunResponse>(_ct)).Sent >= 1);
        await RunNowAsync(client);                                   // the next night

        Assert.Equal(1, RemindersFor(loanId));                       // IDEMPOTENT
        var loan = await client.GetFromJsonAsync<LoanListItemResponse>($"/api/loans/{loanId}", ApiClientExtensions.Json, _ct);
        Assert.Equal(_clock.GetUtcNow().UtcDateTime, loan!.OverdueNoticeSentAt!.Value, TimeSpan.FromMilliseconds(10));
    }

    [Fact]
    public async Task TwoRunsAtTheSameMoment_StillSendOneReminder()
    {
        HttpClient client = Librarian();
        int loanId = await BorrowNewBookAsync(client);
        _clock.Advance(TimeSpan.FromDays(15));

        await Task.WhenAll(RunNowAsync(client), RunNowAsync(client), RunNowAsync(client));   // a race

        Assert.Equal(1, RemindersFor(loanId));   // the UPDATE ... WHERE OverdueNoticeSentAt IS NULL claim
    }

    [Fact]
    public async Task LoanNotYetDue_GetsNoReminder()
    {
        HttpClient client = Librarian();
        int loanId = await BorrowNewBookAsync(client);
        _clock.Advance(TimeSpan.FromDays(13));                       // 1 day left

        await RunNowAsync(client);

        Assert.Equal(0, RemindersFor(loanId));
    }

    [Fact]
    public async Task ReturnedLoan_GetsNoReminder()
    {
        HttpClient client = Librarian();
        int loanId = await BorrowNewBookAsync(client);
        await client.PostAsync($"/api/loans/{loanId}/return", null, _ct);
        _clock.Advance(TimeSpan.FromDays(30));

        await RunNowAsync(client);

        Assert.Equal(0, RemindersFor(loanId));
    }
}

// Who may press "run now"? No database needed: the request stops at authorization.
public class OverdueRemindersAuthTests(LibraryApiFactory factory) : IClassFixture<LibraryApiFactory>
{
    [Fact]
    public async Task RunNow_Anonymous401_Member403()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;

        Assert.Equal(HttpStatusCode.Unauthorized,
            (await factory.CreateClient().PostAsync("/api/jobs/overdue-reminders", null, ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await factory.CreateClientAs(TestUsers.Member2).PostAsync("/api/jobs/overdue-reminders", null, ct)).StatusCode);
    }
}
