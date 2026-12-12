namespace Identity.Api.Models;

public static class Roles
{
    public const string Student = "Student";
    public const string Organizer = "Organizer";
    public const string Admin = "Admin";

    public static readonly string[] All = { Student, Organizer, Admin };

    public static bool IsValid(string role) => All.Contains(role);
}

public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = Roles.Student;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
