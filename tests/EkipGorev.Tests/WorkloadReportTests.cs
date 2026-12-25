using EkipGorev.Api.Domain;
using EkipGorev.Api.Services;
using static EkipGorev.Tests.TestDatabase;

namespace EkipGorev.Tests;

public sealed class WorkloadReportTests : IDisposable
{
    private static readonly DateTime Now = new(2026, 1, 31, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Today = DateOnly.FromDateTime(Now);

    private readonly TestDatabase _database = new();

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task Rapor_acik_geciken_ve_ortalama_sureyi_dogru_hesaplar()
    {
        await _database.AddTaskAsync(Mehmet, TaskItemStatus.ToDo, Today.AddDays(-1));
        await _database.AddTaskAsync(Mehmet, TaskItemStatus.InProgress, Today); // Son günü bugün olan görev gecikmiş sayılmaz.

        // Ortalamaya girenler: 2 ve 4 saat.
        await AddDoneTaskAsync(completedAt: Now.AddDays(-1), hours: 2);
        await AddDoneTaskAsync(completedAt: Now.AddDays(-29), hours: 4);

        // 30 günden eski olduğu için ortalamaya girmez.
        await AddDoneTaskAsync(completedAt: Now.AddDays(-31), hours: 100);

        var rows = await GetReportAsync();
        var mehmet = rows.Single(r => r.UserId == Mehmet);

        Assert.Equal(2, mehmet.OpenTaskCount);
        Assert.Equal(1, mehmet.OverdueTaskCount);
        Assert.Equal(3.0, mehmet.AverageCompletionHours!.Value, 2);
    }

    [Fact]
    public async Task Hic_gorevi_olmayan_kullanicilar_da_raporda_yer_alir()
    {
        var rows = await GetReportAsync();

        Assert.Equal(new[] { Ayse, Mehmet, Zeynep, Can }, rows.Select(r => r.UserId).ToArray());
        Assert.True(rows.All(r => r.OpenTaskCount == 0 && r.OverdueTaskCount == 0 && r.AverageCompletionHours is null));
    }

    private Task AddDoneTaskAsync(DateTime completedAt, int hours) =>
        _database.AddTaskAsync(
            Mehmet, TaskItemStatus.Done, Today.AddDays(-5), completedAt.AddHours(-hours), completedAt);

    private async Task<List<WorkloadRow>> GetReportAsync()
    {
        await using var db = _database.CreateContext();
        return await new WorkloadReportService(db, new FixedTimeProvider(Now)).GetAsync();
    }

    private class FixedTimeProvider(DateTime utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(utcNow);
    }
}
