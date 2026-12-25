using EkipGorev.Api.Data;
using EkipGorev.Api.Domain;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EkipGorev.Tests;

// Her test kendi geçici SQLite dosyasında çalışır. Kurallar gerçek veritabanı davranışıyla denenir.
public sealed class TestDatabase : IDisposable
{
    public const int Ayse = 1; // Yönetici
    public const int Mehmet = 2;
    public const int Zeynep = 3;
    public const int Can = 4;

    private readonly string _path = Path.Combine(Path.GetTempPath(), $"ekip-gorev-test-{Guid.NewGuid():N}.db");

    public TestDatabase()
    {
        using var db = CreateContext();
        db.Database.EnsureCreated();
    }

    public AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite($"Data Source={_path}").Options);

    public async Task<User> GetUserAsync(int userId)
    {
        await using var db = CreateContext();
        return await db.Users.SingleAsync(u => u.Id == userId);
    }

    public async Task<int> AddTaskAsync(
        int assigneeId,
        TaskItemStatus status = TaskItemStatus.ToDo,
        DateOnly? dueDate = null,
        DateTime? startedAt = null,
        DateTime? completedAt = null,
        params bool[] subTasksCompleted)
    {
        await using var db = CreateContext();

        var task = new TaskItem
        {
            Title = "Test görevi",
            AssigneeId = assigneeId,
            Status = status,
            DueDate = dueDate ?? new DateOnly(2030, 1, 1),
            StartedAt = startedAt,
            CompletedAt = completedAt,
            SubTasks = subTasksCompleted
                .Select(isCompleted => new SubTask { Title = "Alt görev", IsCompleted = isCompleted })
                .ToList()
        };

        db.Tasks.Add(task);
        await db.SaveChangesAsync();
        return task.Id;
    }

    public async Task<TaskItem> LoadTaskAsync(int taskId)
    {
        await using var db = CreateContext();
        return await db.Tasks.Include(t => t.StatusChanges).SingleAsync(t => t.Id == taskId);
    }

    public async Task<int> CountActiveTasksAsync(int userId)
    {
        await using var db = CreateContext();
        return await db.Tasks.CountAsync(t => t.AssigneeId == userId && t.Status == TaskItemStatus.InProgress);
    }

    public void Dispose()
    {
        // Havuzdaki bağlantılar kapanmadan Windows dosyayı silmeye izin vermez.
        SqliteConnection.ClearAllPools();
        File.Delete(_path);
    }
}
