using System.Globalization;

namespace GymFix.Models;

/// <summary>
/// A problem reported on a piece of equipment. Holds the status rules:
/// Reported -> In Progress -> Fixed, never backwards, and Fixed is final.
/// </summary>
public class IssueReport
{
    public const string StatusReported = "Reported";
    public const string StatusInProgress = "In Progress";
    public const string StatusFixed = "Fixed";
    public static readonly string[] Statuses = { StatusReported, StatusInProgress, StatusFixed };

    private string _reporterName = string.Empty;
    private string _description = string.Empty;
    private string _status = StatusReported;

    /// <summary>Constructor for a brand-new report (status starts as Reported).</summary>
    public IssueReport(int equipmentId, string reporterName, string description)
    {
        if (equipmentId <= 0)
            throw new ArgumentException("Please select the equipment.");
        EquipmentId = equipmentId;
        ReporterName = reporterName;
        Description = description;
        DateReported = Today();
    }

    /// <summary>Constructor used when loading an existing report from the database.</summary>
    public IssueReport(int reportId, int equipmentId, string reporterName, string description,
                       string status, string actionTaken, string dateReported, string? dateFixed)
        : this(equipmentId, reporterName, description)
    {
        if (!Statuses.Contains(status))
            throw new ArgumentException("Invalid report status.");
        ReportId = reportId;
        _status = status;
        ActionTaken = actionTaken;
        DateReported = dateReported;
        DateFixed = dateFixed;
    }

    public int ReportId { get; }
    public int EquipmentId { get; }
    public string EquipmentName { get; set; } = string.Empty;
    public string ActionTaken { get; private set; } = string.Empty;
    public string DateReported { get; }
    public string? DateFixed { get; private set; }
    public string Status => _status;
    public bool IsClosed => _status == StatusFixed;

    public string ReporterName
    {
        get => _reporterName;
        set
        {
            if (string.IsNullOrWhiteSpace(value) || value.Trim().Length < 2)
                throw new ArgumentException("Please enter your name (at least 2 characters).");
            _reporterName = value.Trim();
        }
    }

    public string Description
    {
        get => _description;
        set
        {
            string v = (value ?? string.Empty).Trim();
            if (v.Length < 10)
                throw new ArgumentException("Please describe the problem (at least 10 characters).");
            if (v.Length > 500)
                throw new ArgumentException("Description must be 500 characters or fewer.");
            _description = v;
        }
    }

    /// <summary>Statuses this report may move to (the current one and anything after it).</summary>
    public IReadOnlyList<string> GetAllowedStatuses()
    {
        if (IsClosed) return new[] { StatusFixed };
        return Statuses.Skip(Array.IndexOf(Statuses, _status)).ToList();
    }

    /// <summary>Business rule for changing a report's status. Throws if the change is not allowed.</summary>
    public void ChangeStatus(string newStatus, string actionTaken)
    {
        if (IsClosed)
            throw new InvalidOperationException("This report is already fixed and can no longer be changed.");
        if (!Statuses.Contains(newStatus))
            throw new ArgumentException("Please choose a valid status.");
        if (Array.IndexOf(Statuses, newStatus) < Array.IndexOf(Statuses, _status))
            throw new InvalidOperationException($"A report cannot go back from '{_status}' to '{newStatus}'.");

        actionTaken = (actionTaken ?? string.Empty).Trim();
        if (newStatus == StatusFixed && actionTaken.Length == 0)
            throw new ArgumentException("Please describe the action taken before marking as Fixed.");

        _status = newStatus;
        ActionTaken = actionTaken;
        DateFixed = newStatus == StatusFixed ? Today() : null;
    }

    private static string Today() => DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
