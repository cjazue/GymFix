namespace GymFix.Models;

/// <summary>
/// A gym machine or item. The status field is private and can only be changed through
/// ChangeStatus(), which accepts valid statuses only (encapsulation).
/// </summary>
public class Equipment
{
    public static readonly string[] Categories = { "Cardio", "Strength", "Free Weights" };
    public static readonly string[] ValidStatuses = { "Working", "Under Repair", "Out of Order" };

    private string _name = string.Empty;
    private string _category = Categories[0];
    private string _status = "Working";

    public Equipment(int equipmentId, string name, string category, string location, string status)
    {
        EquipmentId = equipmentId;
        Name = name;
        Category = category;
        Location = location;
        ChangeStatus(status);
    }

    public int EquipmentId { get; }

    public string Name
    {
        get => _name;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Equipment name is required.");
            if (value.Trim().Length > 60)
                throw new ArgumentException("Equipment name must be 60 characters or fewer.");
            _name = value.Trim();
        }
    }

    public string Category
    {
        get => _category;
        set
        {
            if (!Categories.Contains(value))
                throw new ArgumentException("Please choose a category.");
            _category = value;
        }
    }

    public string Location { get; set; } = string.Empty;

    public string Status => _status;

    /// <summary>Name shown in drop-down lists.</summary>
    public string DisplayName =>
        string.IsNullOrWhiteSpace(Location) ? Name : $"{Name} ({Location})";

    /// <summary>The only way to change the status; rejects anything that is not valid.</summary>
    public void ChangeStatus(string newStatus)
    {
        if (!ValidStatuses.Contains(newStatus))
            throw new ArgumentException("Please choose a valid status.");
        _status = newStatus;
    }
}
