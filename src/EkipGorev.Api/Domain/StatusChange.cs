namespace EkipGorev.Api.Domain;

public class StatusChange
{
    public int Id { get; set; }
    public int TaskItemId { get; set; }
    public TaskItemStatus FromStatus { get; set; }
    public TaskItemStatus ToStatus { get; set; }
    public int ChangedById { get; set; }
    public User? ChangedBy { get; set; }
    public DateTime ChangedAt { get; set; }
}
