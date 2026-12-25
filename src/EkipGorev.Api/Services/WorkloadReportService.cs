using EkipGorev.Api.Data;
using EkipGorev.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace EkipGorev.Api.Services;

public class WorkloadRow
{
    public int UserId { get; init; }
    public required string UserName { get; init; }
    public int OpenTaskCount { get; init; }
    public int OverdueTaskCount { get; init; }

    // Son 30 günde tamamlanan görev yoksa null.
    public double? AverageCompletionHours { get; init; }
}

public class WorkloadReportService(AppDbContext db, TimeProvider timeProvider)
{
    public Task<List<WorkloadRow>> GetAsync()
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var today = DateOnly.FromDateTime(now);
        var completedSince = now.AddDays(-30);

        // Süslü parantez içindeki değerler metne yapıştırılmaz, SQL parametresi olarak gönderilir.
        // LEFT JOIN, hiç görevi olmayan kullanıcıların da raporda kalmasını sağlar.
        return db.Database.SqlQuery<WorkloadRow>($"""
            SELECT u.Id   AS UserId,
                   u.Name AS UserName,
                   COUNT(CASE WHEN t.Status <> {TaskItemStatus.Done} THEN 1 END) AS OpenTaskCount,
                   COUNT(CASE WHEN t.Status <> {TaskItemStatus.Done} AND t.DueDate < {today} THEN 1 END) AS OverdueTaskCount,
                   ROUND(AVG(CASE WHEN t.Status = {TaskItemStatus.Done} AND t.CompletedAt >= {completedSince}
                                  THEN (julianday(t.CompletedAt) - julianday(t.StartedAt)) * 24 END), 2) AS AverageCompletionHours
            FROM Users u
            LEFT JOIN Tasks t ON t.AssigneeId = u.Id
            GROUP BY u.Id, u.Name
            ORDER BY u.Id
            """).ToListAsync();
    }
}
