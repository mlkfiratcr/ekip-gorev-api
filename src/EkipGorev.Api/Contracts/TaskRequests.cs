using System.ComponentModel.DataAnnotations;
using EkipGorev.Api.Domain;

namespace EkipGorev.Api.Contracts;

// Zorunlu alanlar bilerek nullable: gönderilmeyen alan varsayılan değere (0, ilk enum) düşmek yerine 400 döner.
// Oluşturma ve güncelleme aynı alanları alır. Durum burada yoktur, ayrı bir adresten değişir.
public record SaveTaskRequest(
    [Required(ErrorMessage = "Başlık zorunludur.")]
    [MaxLength(200, ErrorMessage = "Başlık en fazla 200 karakter olabilir.")]
    string? Title,

    [MaxLength(2000, ErrorMessage = "Açıklama en fazla 2000 karakter olabilir.")]
    string? Description,

    [Required(ErrorMessage = "Atanan kişi zorunludur.")]
    int? AssigneeId,

    [Required(ErrorMessage = "Öncelik zorunludur.")]
    TaskPriority? Priority,

    [Required(ErrorMessage = "Son tarih zorunludur.")]
    DateOnly? DueDate);

public record ChangeStatusRequest(
    [Required(ErrorMessage = "Yeni durum zorunludur.")]
    TaskItemStatus? Status);

public record AddSubTaskRequest(
    [Required(ErrorMessage = "Başlık zorunludur.")]
    [MaxLength(200, ErrorMessage = "Başlık en fazla 200 karakter olabilir.")]
    string? Title);

public class TaskListQuery
{
    public TaskItemStatus? Status { get; set; }

    public int? AssigneeId { get; set; }

    [Range(1, 1_000_000, ErrorMessage = "Sayfa numarası 1 ile 1.000.000 arasında olmalıdır.")]
    public int Page { get; set; } = 1;

    [Range(1, 100, ErrorMessage = "Sayfa boyutu 1 ile 100 arasında olmalıdır.")]
    public int PageSize { get; set; } = 20;
}
