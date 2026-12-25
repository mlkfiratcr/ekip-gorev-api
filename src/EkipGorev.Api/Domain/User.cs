namespace EkipGorev.Api.Domain;

public enum UserRole
{
    Member,
    Manager
}

public class User
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public UserRole Role { get; set; }
}
