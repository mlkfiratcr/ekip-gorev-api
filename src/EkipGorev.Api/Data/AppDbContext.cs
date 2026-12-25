using EkipGorev.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EkipGorev.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<TaskItem> Tasks => Set<TaskItem>();
    public DbSet<SubTask> SubTasks => Set<SubTask>();
    public DbSet<StatusChange> StatusChanges => Set<StatusChange>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>().HasData(
            new User { Id = 1, Name = "Ayşe", Role = UserRole.Manager },
            new User { Id = 2, Name = "Mehmet", Role = UserRole.Member },
            new User { Id = 3, Name = "Zeynep", Role = UserRole.Member },
            new User { Id = 4, Name = "Can", Role = UserRole.Member });

        modelBuilder.Entity<TaskItem>(task =>
        {
            task.Property(t => t.Title).HasMaxLength(200);
            task.HasOne(t => t.Assignee).WithMany().HasForeignKey(t => t.AssigneeId).OnDelete(DeleteBehavior.Restrict);

            // Duruma göre listeleme için.
            task.HasIndex(t => t.Status);

            // Rapor bu indeksteki sütunlardan başka bir şey okumaz. İlk iki sütun
            // 3 aktif görev sınırı kontrolünde ve kişiye göre filtrelemede de kullanılır.
            task.HasIndex(t => new { t.AssigneeId, t.Status, t.DueDate, t.StartedAt, t.CompletedAt });
        });

        modelBuilder.Entity<SubTask>().Property(s => s.Title).HasMaxLength(200);

        modelBuilder.Entity<StatusChange>()
            .HasOne(c => c.ChangedBy).WithMany().HasForeignKey(c => c.ChangedById).OnDelete(DeleteBehavior.Restrict);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    // SQLite saat dilimi bilgisini saklamaz. Bütün zamanlar UTC yazıldığı için okurken de UTC olarak işaretlenir.
    private class UtcDateTimeConverter()
        : ValueConverter<DateTime, DateTime>(value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
