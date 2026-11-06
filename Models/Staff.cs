namespace GymFix.Models;

/// <summary>Gym staff (Admin): manages equipment and resolves issue reports.</summary>
public class Staff : User
{
    private static readonly string[] StaffPermissions =
    {
        Permissions.ManageEquipment,
        Permissions.UpdateIssues
    };

    public Staff(int userId, string fullName, string username, string passwordHash)
        : base(userId, fullName, username, passwordHash) { }

    public override string Role => "Staff";

    public override IReadOnlyList<string> GetPermissions() => StaffPermissions;

    public override string GetDashboardTitle() => "Staff Dashboard";
}
