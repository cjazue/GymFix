using System.Security.Cryptography;
using System.Text;

namespace GymFix.Models;

/// <summary>Permission names that decide what each role is allowed to do.</summary>
public static class Permissions
{
    public const string ManageEquipment = "ManageEquipment";
    public const string UpdateIssues = "UpdateIssues";
    public const string ManageStaff = "ManageStaff";
    public const string ViewSummary = "ViewSummary";
}

/// <summary>
/// Base class for everyone who logs in. Staff and Owner inherit from it and override
/// GetPermissions() and GetDashboardTitle() (polymorphism).
/// Fields are private and validated through properties (encapsulation).
/// </summary>
public abstract class User
{
    private string _fullName = string.Empty;
    private string _username = string.Empty;

    protected User(int userId, string fullName, string username, string passwordHash)
    {
        UserId = userId;
        FullName = fullName;
        Username = username;
        PasswordHash = passwordHash;
    }

    public int UserId { get; }
    public string PasswordHash { get; }
    public abstract string Role { get; }

    public string FullName
    {
        get => _fullName;
        set
        {
            if (string.IsNullOrWhiteSpace(value) || value.Trim().Length < 2)
                throw new ArgumentException("Full name must be at least 2 characters.");
            _fullName = value.Trim();
        }
    }

    public string Username
    {
        get => _username;
        set
        {
            string v = (value ?? string.Empty).Trim();
            if (v.Length < 3 || v.Length > 30)
                throw new ArgumentException("Username must be 3 to 30 characters.");
            if (v.Any(char.IsWhiteSpace))
                throw new ArgumentException("Username cannot contain spaces.");
            _username = v;
        }
    }

    /// <summary>The list of permissions this role has. Each role overrides it.</summary>
    public abstract IReadOnlyList<string> GetPermissions();

    /// <summary>Title shown in the sidebar for this role.</summary>
    public abstract string GetDashboardTitle();

    public bool Can(string permission) => GetPermissions().Contains(permission);

    /// <summary>One-way SHA256 hash so plain passwords are never stored.</summary>
    public static string HashPassword(string password)
    {
        byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
        return Convert.ToHexString(bytes);
    }

    /// <summary>Creates the right derived class from the role text saved in the database.</summary>
    public static User Create(string role, int userId, string fullName, string username, string passwordHash) =>
        role switch
        {
            "Owner" => new Owner(userId, fullName, username, passwordHash),
            "Staff" => new Staff(userId, fullName, username, passwordHash),
            _ => throw new ArgumentException($"Unknown role: {role}")
        };
}
