namespace GymFix.Models;

/// <summary>Gym owner (Super Admin): everything staff can do, plus staff accounts and the summary.</summary>
public class Owner : User
{
    private static readonly string[] OwnerPermissions =
    {
        Permissions.ManageEquipment,
        Permissions.UpdateIssues,
        Permissions.ManageStaff,
        Permissions.ViewSummary
    };

    public Owner(int userId, string fullName, string username, string passwordHash)
        : base(userId, fullName, username, passwordHash) { }

    public override string Role => "Owner";

    public override IReadOnlyList<string> GetPermissions() => OwnerPermissions;

    public override string GetDashboardTitle() => "Owner Dashboard";
}
