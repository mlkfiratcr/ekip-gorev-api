using EkipGorev.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace EkipGorev.Api.Data;

// Raporu gerçekçi hacimde denemek için veri üretir. 3 aktif görev sınırını bilerek uygulamaz.
public static class SampleDataGenerator
{
    public static async Task GenerateAsync(AppDbContext db, int taskCount, DateTime now)
    {
        // Sabit başlangıç değeri: her çalıştırmada aynı dağılım oluşur, ölçümler karşılaştırılabilir.
        var random = new Random(42);
        var userIds = await db.Users.OrderBy(u => u.Id).Select(u => u.Id).ToListAsync();

        for (var number = 1; number <= taskCount; number++)
            db.Tasks.Add(CreateTask(number, userIds[random.Next(userIds.Count)], random, now));

        await db.SaveChangesAsync();
    }

    private static TaskItem CreateTask(int number, int assigneeId, Random random, DateTime now)
    {
        // Yaklaşık %60 Done, %15 InProgress, %25 ToDo.
        var roll = random.Next(100);
        var status = roll < 60 ? TaskItemStatus.Done : roll < 75 ? TaskItemStatus.InProgress : TaskItemStatus.ToDo;

        var createdAt = now.AddHours(-random.Next(15 * 24, 120 * 24));

        var task = new TaskItem
        {
            Title = $"Örnek görev {number}",
            AssigneeId = assigneeId,
            Priority = (TaskPriority)random.Next(3),
            DueDate = DateOnly.FromDateTime(createdAt).AddDays(random.Next(10, 150)),
            Status = status,
            CreatedAt = createdAt
        };

        if (status != TaskItemStatus.ToDo)
        {
            task.StartedAt = createdAt.AddHours(random.Next(1, 7 * 24));
            task.StatusChanges.Add(CreateChange(TaskItemStatus.ToDo, TaskItemStatus.InProgress, task.StartedAt.Value));
        }

        if (status == TaskItemStatus.Done)
        {
            task.CompletedAt = task.StartedAt!.Value.AddHours(random.Next(1, 7 * 24));
            task.StatusChanges.Add(CreateChange(TaskItemStatus.InProgress, TaskItemStatus.Done, task.CompletedAt.Value));
        }

        if (number % 5 == 0)
            task.SubTasks.Add(new SubTask { Title = "Örnek alt görev", IsCompleted = status == TaskItemStatus.Done });

        return task;

        StatusChange CreateChange(TaskItemStatus from, TaskItemStatus to, DateTime changedAt) =>
            new() { FromStatus = from, ToStatus = to, ChangedById = assigneeId, ChangedAt = changedAt };
    }
}
