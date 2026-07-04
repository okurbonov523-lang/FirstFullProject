namespace Domain.Constants;

public static class Roles
{
    public const string Admin = "Admin";
    public const string Instructor = "Instructor";
    public const string Student = "Student";

    public static readonly string[] All = [Admin, Instructor, Student];

    public static bool IsValid(string? role) => role is not null && All.Contains(role);
}