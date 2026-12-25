using EkipGorev.Api.Contracts;
using EkipGorev.Api.Data;
using EkipGorev.Api.Domain;
using EkipGorev.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace EkipGorev.Api.Services;

public class TaskService(AppDbContext db, TimeProvider timeProvider)
{
    private const int MaxActiveTasks = 3;

    public async Task<PagedResponse<TaskResponse>> ListAsync(TaskListQuery query)
    {
        var tasks = db.Tasks.AsNoTracking();

        if (query.Status is not null)
            tasks = tasks.Where(t => t.Status == query.Status);

        if (query.AssigneeId is not null)
            tasks = tasks.Where(t => t.AssigneeId == query.AssigneeId);

        var totalCount = await tasks.CountAsync();

        var items = await tasks
            .OrderBy(t => t.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Include(t => t.Assignee)
            .Include(t => t.SubTasks)
            .ToListAsync();

        return new PagedResponse<TaskResponse>(
            items.Select(TaskResponse.From).ToList(), query.Page, query.PageSize, totalCount);
    }

    public async Task<TaskResponse> GetAsync(int taskId) => TaskResponse.From(await FindTaskAsync(taskId));

    public async Task<TaskResponse> CreateAsync(SaveTaskRequest request)
    {
        var task = new TaskItem
        {
            Title = request.Title!,
            Description = request.Description,
            Assignee = await FindAssigneeAsync(request.AssigneeId!.Value),
            Priority = request.Priority!.Value,
            DueDate = request.DueDate!.Value,
            CreatedAt = UtcNow
        };

        db.Tasks.Add(task);
        await db.SaveChangesAsync();
        return TaskResponse.From(task);
    }

    public async Task<TaskResponse> UpdateAsync(int taskId, SaveTaskRequest request)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        var task = await FindTaskAsync(taskId);
        var assignee = await FindAssigneeAsync(request.AssigneeId!.Value);

        if (task.Status == TaskItemStatus.InProgress && task.AssigneeId != assignee.Id)
            await EnsureActiveTaskLimitAsync(assignee);

        task.Title = request.Title!;
        task.Description = request.Description;
        task.Assignee = assignee;
        task.Priority = request.Priority!.Value;
        task.DueDate = request.DueDate!.Value;

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return TaskResponse.From(task);
    }

    public async Task DeleteAsync(int taskId)
    {
        // Alt görevler ve durum geçmişi veritabanındaki cascade kuralıyla birlikte silinir.
        var deletedCount = await db.Tasks.Where(t => t.Id == taskId).ExecuteDeleteAsync();

        if (deletedCount == 0)
            throw TaskNotFound(taskId);
    }

    public async Task<TaskResponse> ChangeStatusAsync(int taskId, TaskItemStatus newStatus, User currentUser)
    {
        // SQLite'ta EF Core'un başlattığı transaction yazma kilidini hemen alır. Böylece aynı anda gelen
        // iki istek sırayla çalışır ve ikincisi, sınırı birincinin kaydettiği görevle birlikte sayar.
        await using var transaction = await db.Database.BeginTransactionAsync();

        var task = await FindTaskAsync(taskId);

        EnsureCanChangeStatus(task, currentUser);
        EnsureNextStep(task, newStatus);

        var now = UtcNow;

        if (newStatus == TaskItemStatus.InProgress)
        {
            await EnsureActiveTaskLimitAsync(task.Assignee!);
            task.StartedAt = now;
        }
        else
        {
            EnsureSubTasksCompleted(task);
            task.CompletedAt = now;
        }

        task.StatusChanges.Add(new StatusChange
        {
            FromStatus = task.Status,
            ToStatus = newStatus,
            ChangedById = currentUser.Id,
            ChangedAt = now
        });
        task.Status = newStatus;

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return TaskResponse.From(task);
    }

    public async Task<List<StatusChangeResponse>> GetHistoryAsync(int taskId)
    {
        if (!await db.Tasks.AnyAsync(t => t.Id == taskId))
            throw TaskNotFound(taskId);

        return await db.StatusChanges
            .Where(c => c.TaskItemId == taskId)
            .OrderBy(c => c.Id)
            .Select(c => new StatusChangeResponse(
                c.FromStatus, c.ToStatus, c.ChangedById, c.ChangedBy!.Name, c.ChangedAt))
            .ToListAsync();
    }

    public async Task<SubTaskResponse> AddSubTaskAsync(int taskId, AddSubTaskRequest request)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        var task = await FindTaskAsync(taskId);

        // Aksi halde Done bir görevin tamamlanmamış alt görevi olurdu (2. kural).
        if (task.Status == TaskItemStatus.Done)
            throw AppException.Conflict("Tamamlanmış göreve alt görev eklenemez.");

        var subTask = new SubTask { Title = request.Title! };
        task.SubTasks.Add(subTask);

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return SubTaskResponse.From(subTask);
    }

    public async Task<SubTaskResponse> CompleteSubTaskAsync(int taskId, int subTaskId)
    {
        var subTask = await db.SubTasks.FirstOrDefaultAsync(s => s.Id == subTaskId && s.TaskItemId == taskId)
            ?? throw AppException.NotFound($"{taskId} numaralı görevde {subTaskId} numaralı alt görev bulunamadı.");

        subTask.IsCompleted = true;
        await db.SaveChangesAsync();
        return SubTaskResponse.From(subTask);
    }

    // 1. kural: durum yalnızca bir sonraki adıma geçer.
    private static void EnsureNextStep(TaskItem task, TaskItemStatus newStatus)
    {
        if (newStatus != task.Status + 1)
            throw AppException.Conflict(
                $"Görev {task.Status} durumundan {newStatus} durumuna geçemez. Sıra: ToDo, InProgress, Done.");
    }

    // 2. kural: tamamlanmamış alt görevi olan görev bitirilemez.
    private static void EnsureSubTasksCompleted(TaskItem task)
    {
        var openCount = task.SubTasks.Count(s => !s.IsCompleted);

        if (openCount > 0)
            throw AppException.Conflict(
                $"Görev tamamlanamaz: {task.SubTasks.Count} alt görevin {openCount} tanesi tamamlanmadı.");
    }

    // 3. kural: bir kişinin aynı anda en fazla 3 aktif görevi olabilir.
    // Hem görev başlatılırken hem de başlamış bir görev başkasına atanırken çağrılır.
    private async Task EnsureActiveTaskLimitAsync(User assignee)
    {
        var activeCount = await db.Tasks.CountAsync(
            t => t.AssigneeId == assignee.Id && t.Status == TaskItemStatus.InProgress);

        if (activeCount >= MaxActiveTasks)
            throw AppException.Conflict(
                $"{assignee.Name} adlı kullanıcının {activeCount} aktif görevi var. Sınır {MaxActiveTasks}.");
    }

    // 4. kural: durumu yalnızca atanan kişi veya bir yönetici değiştirir.
    private static void EnsureCanChangeStatus(TaskItem task, User currentUser)
    {
        if (task.AssigneeId != currentUser.Id && currentUser.Role != UserRole.Manager)
            throw AppException.Forbidden("Görevin durumunu yalnızca atanan kişi veya bir yönetici değiştirebilir.");
    }

    private DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    private async Task<TaskItem> FindTaskAsync(int taskId) =>
        await db.Tasks
            .Include(t => t.Assignee)
            .Include(t => t.SubTasks)
            .FirstOrDefaultAsync(t => t.Id == taskId)
        ?? throw TaskNotFound(taskId);

    private async Task<User> FindAssigneeAsync(int userId) =>
        await db.Users.FindAsync(userId)
        ?? throw AppException.BadRequest($"Atanan kişi bulunamadı: {userId}.");

    private static AppException TaskNotFound(int taskId) =>
        AppException.NotFound($"{taskId} numaralı görev bulunamadı.");
}
