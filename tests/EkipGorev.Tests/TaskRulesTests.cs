using EkipGorev.Api.Contracts;
using EkipGorev.Api.Domain;
using EkipGorev.Api.Infrastructure;
using EkipGorev.Api.Services;
using static EkipGorev.Tests.TestDatabase;

namespace EkipGorev.Tests;

public sealed class TaskRulesTests : IDisposable
{
    private readonly TestDatabase _database = new();

    public void Dispose() => _database.Dispose();

    [Theory]
    [InlineData(TaskItemStatus.ToDo, TaskItemStatus.Done)]
    [InlineData(TaskItemStatus.ToDo, TaskItemStatus.ToDo)]
    [InlineData(TaskItemStatus.InProgress, TaskItemStatus.ToDo)]
    [InlineData(TaskItemStatus.Done, TaskItemStatus.InProgress)]
    public async Task Kural1_Durum_atlanamaz_ve_geri_alinamaz(TaskItemStatus from, TaskItemStatus to)
    {
        var taskId = await _database.AddTaskAsync(Mehmet, from);

        await AssertRejectedAsync(409, () => ChangeStatusAsync(taskId, to, Mehmet));

        Assert.Equal(from, (await _database.LoadTaskAsync(taskId)).Status);
    }

    [Fact]
    public async Task Kural2_Tamamlanmamis_alt_gorev_varken_gorev_bitirilemez()
    {
        var taskId = await _database.AddTaskAsync(
            Mehmet, TaskItemStatus.InProgress, subTasksCompleted: [true, true, false]);

        await AssertRejectedAsync(409, () => ChangeStatusAsync(taskId, TaskItemStatus.Done, Mehmet));
    }

    [Fact]
    public async Task Kural2_Butun_alt_gorevler_tamamlandiysa_gorev_bitirilir()
    {
        var taskId = await _database.AddTaskAsync(
            Mehmet, TaskItemStatus.InProgress, subTasksCompleted: [true, true]);

        await ChangeStatusAsync(taskId, TaskItemStatus.Done, Mehmet);

        Assert.Equal(TaskItemStatus.Done, (await _database.LoadTaskAsync(taskId)).Status);
    }

    [Fact]
    public async Task Kural2_Tamamlanmis_goreve_alt_gorev_eklenemez()
    {
        var taskId = await _database.AddTaskAsync(Mehmet, TaskItemStatus.Done);

        await using var db = _database.CreateContext();
        var service = new TaskService(db, TimeProvider.System);

        await AssertRejectedAsync(409, () => service.AddSubTaskAsync(taskId, new AddSubTaskRequest("Yeni")));
    }

    [Theory]
    [InlineData(Mehmet)]
    [InlineData(Ayse)] // Sınır yönetici için de geçerlidir.
    public async Task Kural3_Dorduncu_gorev_baslatilamaz(int userId)
    {
        await AddActiveTasksAsync(userId, 3);
        var taskId = await _database.AddTaskAsync(userId);

        await AssertRejectedAsync(409, () => ChangeStatusAsync(taskId, TaskItemStatus.InProgress, userId));
    }

    [Fact]
    public async Task Kural3_Sinir_gorevi_baslatana_degil_atanan_kisiye_uygulanir()
    {
        await AddActiveTasksAsync(Mehmet, 3);
        var taskId = await _database.AddTaskAsync(Mehmet);

        await AssertRejectedAsync(409, () => ChangeStatusAsync(taskId, TaskItemStatus.InProgress, Ayse));
    }

    [Fact]
    public async Task Kural3_Sinir_atanan_kisi_degistirilerek_asilamaz()
    {
        await AddActiveTasksAsync(Mehmet, 3);
        var activeTaskId = await _database.AddTaskAsync(Zeynep, TaskItemStatus.InProgress);
        var toDoTaskId = await _database.AddTaskAsync(Zeynep);

        await AssertRejectedAsync(409, () => AssignAsync(activeTaskId, Mehmet));
        await AssignAsync(toDoTaskId, Mehmet); // Başlamamış görev sınırı etkilemez.

        Assert.Equal(3, await _database.CountActiveTasksAsync(Mehmet));
        Assert.Equal(Mehmet, (await _database.LoadTaskAsync(toDoTaskId)).AssigneeId);
    }

    [Fact]
    public async Task Kural3_Siniri_dolu_kisinin_aktif_gorevi_duzenlenebilir()
    {
        await AddActiveTasksAsync(Mehmet, 2);
        var taskId = await _database.AddTaskAsync(Mehmet, TaskItemStatus.InProgress);

        await AssignAsync(taskId, Mehmet, title: "Yeni başlık");

        Assert.Equal("Yeni başlık", (await _database.LoadTaskAsync(taskId)).Title);
    }

    [Fact]
    public async Task Kural3_Ayni_anda_gelen_istekler_siniri_asamaz()
    {
        await AddActiveTasksAsync(Mehmet, 2);
        var taskA = await _database.AddTaskAsync(Mehmet);
        var taskB = await _database.AddTaskAsync(Mehmet);

        var results = await Task.WhenAll(
            Task.Run(() => TryStartAsync(taskA, Mehmet)),
            Task.Run(() => TryStartAsync(taskB, Ayse)));

        Assert.Equal(1, results.Count(succeeded => succeeded));
        Assert.Equal(3, await _database.CountActiveTasksAsync(Mehmet));
    }

    [Fact]
    public async Task Kural4_Baska_bir_uye_durumu_degistiremez()
    {
        var taskId = await _database.AddTaskAsync(Mehmet);

        await AssertRejectedAsync(403, () => ChangeStatusAsync(taskId, TaskItemStatus.InProgress, Zeynep));
    }

    [Fact]
    public async Task Kural4_ve_5_Yonetici_durumu_degistirir_ve_degisiklik_kaydedilir()
    {
        var taskId = await _database.AddTaskAsync(Mehmet);

        await ChangeStatusAsync(taskId, TaskItemStatus.InProgress, Ayse);

        var task = await _database.LoadTaskAsync(taskId);
        var change = Assert.Single(task.StatusChanges);
        Assert.Equal(TaskItemStatus.ToDo, change.FromStatus);
        Assert.Equal(TaskItemStatus.InProgress, change.ToStatus);
        Assert.Equal(Ayse, change.ChangedById);
        Assert.Equal(task.StartedAt, change.ChangedAt);
    }

    private async Task ChangeStatusAsync(int taskId, TaskItemStatus status, int userId)
    {
        var user = await _database.GetUserAsync(userId);
        await using var db = _database.CreateContext();
        await new TaskService(db, TimeProvider.System).ChangeStatusAsync(taskId, status, user);
    }

    private async Task AssignAsync(int taskId, int assigneeId, string title = "Test görevi")
    {
        await using var db = _database.CreateContext();
        await new TaskService(db, TimeProvider.System).UpdateAsync(
            taskId, new SaveTaskRequest(title, null, assigneeId, TaskPriority.Medium, new DateOnly(2030, 1, 1)));
    }

    private async Task<bool> TryStartAsync(int taskId, int userId)
    {
        try
        {
            await ChangeStatusAsync(taskId, TaskItemStatus.InProgress, userId);
            return true;
        }
        catch (AppException)
        {
            return false;
        }
    }

    private async Task AddActiveTasksAsync(int userId, int count)
    {
        for (var i = 0; i < count; i++)
            await _database.AddTaskAsync(userId, TaskItemStatus.InProgress);
    }

    private static async Task AssertRejectedAsync(int statusCode, Func<Task> action)
    {
        var exception = await Assert.ThrowsAsync<AppException>(action);
        Assert.Equal(statusCode, exception.StatusCode);
    }
}
