using System.Data;
using System.Globalization;
using Microsoft.Data.Sqlite;
using GymFix.Models;

namespace GymFix.Data;

/// <summary>
/// The ONLY class that contains SQL. Forms and models never talk to the database directly.
/// All queries are parameterized (@name) to prevent SQL injection.
/// </summary>
public class DatabaseManager
{
    private static readonly Lazy<DatabaseManager> _instance = new(() => new DatabaseManager());
    public static DatabaseManager Instance => _instance.Value;

    private readonly string _connectionString;

    public DatabaseManager()
    {
        DatabasePath = Path.Combine(AppContext.BaseDirectory, "gymfix.db");
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = DatabasePath,
            ForeignKeys = true
        }.ToString();
    }

    public string DatabasePath { get; }

    // ------------------------------------------------------------------ setup

    /// <summary>Creates the tables on first run and inserts default accounts and sample equipment.</summary>
    public void Initialize()
    {
        using var conn = OpenConnection();

        Execute(conn, null, @"CREATE TABLE IF NOT EXISTS Users (
            UserId INTEGER PRIMARY KEY AUTOINCREMENT,
            FullName TEXT NOT NULL,
            Username TEXT NOT NULL UNIQUE,
            Password TEXT NOT NULL,
            Role TEXT NOT NULL)");

        Execute(conn, null, @"CREATE TABLE IF NOT EXISTS Equipment (
            EquipmentId INTEGER PRIMARY KEY AUTOINCREMENT,
            Name TEXT NOT NULL,
            Category TEXT NOT NULL,
            Location TEXT,
            Status TEXT NOT NULL DEFAULT 'Working')");

        Execute(conn, null, @"CREATE TABLE IF NOT EXISTS IssueReports (
            ReportId INTEGER PRIMARY KEY AUTOINCREMENT,
            EquipmentId INTEGER NOT NULL,
            ReporterName TEXT NOT NULL,
            Description TEXT NOT NULL,
            Status TEXT NOT NULL DEFAULT 'Reported',
            ActionTaken TEXT,
            DateReported TEXT NOT NULL,
            DateFixed TEXT,
            FOREIGN KEY (EquipmentId) REFERENCES Equipment(EquipmentId))");

        if (ScalarLong(conn, null, "SELECT COUNT(*) FROM Users") == 0)
        {
            InsertUser(conn, "Gym Staff", "staff1", "staff123", "Staff");
            InsertUser(conn, "Gym Owner", "owner1", "owner123", "Owner");
        }

        if (ScalarLong(conn, null, "SELECT COUNT(*) FROM Equipment") == 0)
        {
            InsertSampleEquipment(conn, "Treadmill 01", "Cardio", "Cardio Area");
            InsertSampleEquipment(conn, "Stationary Bike 02", "Cardio", "Cardio Area");
            InsertSampleEquipment(conn, "Leg Press Machine", "Strength", "Strength Zone");
            InsertSampleEquipment(conn, "Cable Crossover", "Strength", "Strength Zone");
            InsertSampleEquipment(conn, "Olympic Barbell Rack", "Free Weights", "Free Weights Area");
        }
    }

    private void InsertUser(SqliteConnection conn, string fullName, string username, string password, string role) =>
        Execute(conn, null,
            "INSERT INTO Users (FullName, Username, Password, Role) VALUES (@n, @u, @p, @r)",
            ("@n", fullName), ("@u", username), ("@p", User.HashPassword(password)), ("@r", role));

    private void InsertSampleEquipment(SqliteConnection conn, string name, string category, string location) =>
        Execute(conn, null,
            "INSERT INTO Equipment (Name, Category, Location, Status) VALUES (@n, @c, @l, 'Working')",
            ("@n", name), ("@c", category), ("@l", location));

    // -------------------------------------------------------------- equipment

    public DataTable GetAllEquipment() => SearchEquipment(string.Empty);

    public DataTable SearchEquipment(string keyword) =>
        Query(@"SELECT EquipmentId, Name, Category, Location, Status
                FROM Equipment
                WHERE Name LIKE @kw OR Category LIKE @kw OR IFNULL(Location, '') LIKE @kw
                ORDER BY Name",
            ("@kw", "%" + keyword + "%"));

    public List<Equipment> GetEquipmentList()
    {
        var list = new List<Equipment>();
        foreach (DataRow r in GetAllEquipment().Rows)
        {
            list.Add(new Equipment(
                Convert.ToInt32(r["EquipmentId"]),
                Convert.ToString(r["Name"]) ?? string.Empty,
                Convert.ToString(r["Category"]) ?? string.Empty,
                Convert.ToString(r["Location"]) ?? string.Empty,
                Convert.ToString(r["Status"]) ?? "Working"));
        }
        return list;
    }

    public void AddEquipment(Equipment e)
    {
        Execute(
            "INSERT INTO Equipment (Name, Category, Location, Status) VALUES (@n, @c, @l, @s)",
            ("@n", e.Name), ("@c", e.Category), ("@l", e.Location.Trim()), ("@s", e.Status));
    }

    public void UpdateEquipment(Equipment e)
    {
        Execute(
            "UPDATE Equipment SET Name = @n, Category = @c, Location = @l, Status = @s WHERE EquipmentId = @id",
            ("@n", e.Name), ("@c", e.Category), ("@l", e.Location.Trim()), ("@s", e.Status), ("@id", e.EquipmentId));
    }

    public void DeleteEquipment(int id)
    {
        using var conn = OpenConnection();
        long reports = ScalarLong(conn, null,
            "SELECT COUNT(*) FROM IssueReports WHERE EquipmentId = @id", ("@id", id));
        if (reports > 0)
            throw new InvalidOperationException(
                "This equipment has report history and cannot be deleted. Set its status to Out of Order instead.");
        Execute(conn, null, "DELETE FROM Equipment WHERE EquipmentId = @id", ("@id", id));
    }

    public int GetEquipmentCount(string? status = null)
    {
        using var conn = OpenConnection();
        return status is null
            ? (int)ScalarLong(conn, null, "SELECT COUNT(*) FROM Equipment")
            : (int)ScalarLong(conn, null, "SELECT COUNT(*) FROM Equipment WHERE Status = @s", ("@s", status));
    }

    // ---------------------------------------------------------------- reports

    private const string ReportSelect = @"
        SELECT r.ReportId, e.Name AS Equipment, r.ReporterName AS ReportedBy, r.Description,
               r.Status, r.DateReported, r.DateFixed, r.ActionTaken
        FROM IssueReports r
        JOIN Equipment e ON e.EquipmentId = r.EquipmentId";

    public DataTable GetAllReports() => SearchReports(string.Empty, string.Empty, string.Empty);

    /// <param name="equipment">Part of the equipment name ("" = any).</param>
    /// <param name="status">Exact report status ("" = any).</param>
    /// <param name="date">Date reported as yyyy-MM-dd ("" = any).</param>
    public DataTable SearchReports(string equipment, string status, string date) =>
        Query(ReportSelect + @"
            WHERE (@eq = '' OR e.Name LIKE @eqlike)
              AND (@st = '' OR r.Status = @st)
              AND (@dt = '' OR r.DateReported = @dt)
            ORDER BY r.ReportId DESC",
            ("@eq", equipment), ("@eqlike", "%" + equipment + "%"), ("@st", status), ("@dt", date));

    public IssueReport? GetReportById(int reportId)
    {
        DataTable t = Query(@"
            SELECT r.ReportId, r.EquipmentId, e.Name AS EquipmentName, r.ReporterName, r.Description,
                   r.Status, r.ActionTaken, r.DateReported, r.DateFixed
            FROM IssueReports r
            JOIN Equipment e ON e.EquipmentId = r.EquipmentId
            WHERE r.ReportId = @id", ("@id", reportId));
        if (t.Rows.Count == 0) return null;

        DataRow r = t.Rows[0];
        return new IssueReport(
            Convert.ToInt32(r["ReportId"]),
            Convert.ToInt32(r["EquipmentId"]),
            Convert.ToString(r["ReporterName"]) ?? string.Empty,
            Convert.ToString(r["Description"]) ?? string.Empty,
            Convert.ToString(r["Status"]) ?? IssueReport.StatusReported,
            Convert.ToString(r["ActionTaken"]) ?? string.Empty,
            Convert.ToString(r["DateReported"]) ?? string.Empty,
            r["DateFixed"] is DBNull ? null : Convert.ToString(r["DateFixed"]))
        {
            EquipmentName = Convert.ToString(r["EquipmentName"]) ?? string.Empty
        };
    }

    public void AddReport(IssueReport report)
    {
        using var conn = OpenConnection();
        using var tx = conn.BeginTransaction();
        Execute(conn, tx,
            @"INSERT INTO IssueReports (EquipmentId, ReporterName, Description, Status, ActionTaken, DateReported, DateFixed)
              VALUES (@eq, @rep, @desc, @st, '', @dr, NULL)",
            ("@eq", report.EquipmentId), ("@rep", report.ReporterName), ("@desc", report.Description),
            ("@st", report.Status), ("@dr", report.DateReported));
        SyncEquipmentStatus(conn, tx, report.EquipmentId, report.Status);
        tx.Commit();
    }

    /// <summary>
    /// Applies the status rules in IssueReport, saves the change, and updates the equipment status
    /// in the same transaction so the two can never disagree.
    /// </summary>
    public void UpdateReportStatus(int reportId, string status, string actionTaken)
    {
        IssueReport report = GetReportById(reportId)
            ?? throw new InvalidOperationException("The selected report no longer exists.");
        report.ChangeStatus(status, actionTaken);

        using var conn = OpenConnection();
        using var tx = conn.BeginTransaction();
        Execute(conn, tx,
            "UPDATE IssueReports SET Status = @st, ActionTaken = @act, DateFixed = @df WHERE ReportId = @id",
            ("@st", report.Status), ("@act", report.ActionTaken), ("@df", report.DateFixed), ("@id", reportId));
        SyncEquipmentStatus(conn, tx, report.EquipmentId, report.Status);
        tx.Commit();
    }

    /// <summary>
    /// Equipment status rules (change them here if your teacher wants different behavior):
    /// new report -> Out of Order (only if it was Working); In Progress -> Under Repair;
    /// Fixed -> Working (only when the equipment has no other open reports).
    /// </summary>
    private void SyncEquipmentStatus(SqliteConnection conn, SqliteTransaction tx, int equipmentId, string reportStatus)
    {
        string? target = null;
        switch (reportStatus)
        {
            case IssueReport.StatusReported:
                string? current = Convert.ToString(ScalarObject(conn, tx,
                    "SELECT Status FROM Equipment WHERE EquipmentId = @id", ("@id", equipmentId)));
                if (current == "Working") target = "Out of Order";
                break;
            case IssueReport.StatusInProgress:
                target = "Under Repair";
                break;
            case IssueReport.StatusFixed:
                long open = ScalarLong(conn, tx,
                    "SELECT COUNT(*) FROM IssueReports WHERE EquipmentId = @id AND Status <> 'Fixed'",
                    ("@id", equipmentId));
                if (open == 0) target = "Working";
                break;
        }

        if (target is not null)
            Execute(conn, tx, "UPDATE Equipment SET Status = @s WHERE EquipmentId = @id",
                ("@s", target), ("@id", equipmentId));
    }

    // ---------------------------------------------------------------- summary

    public DataTable GetMostReportedEquipment() =>
        Query(@"SELECT e.Name AS Equipment, COUNT(r.ReportId) AS Reports,
                       SUM(CASE WHEN r.Status <> 'Fixed' THEN 1 ELSE 0 END) AS Unresolved
                FROM Equipment e
                JOIN IssueReports r ON r.EquipmentId = e.EquipmentId
                GROUP BY e.EquipmentId, e.Name
                ORDER BY Reports DESC, e.Name
                LIMIT 5");

    public int GetUnresolvedCount()
    {
        using var conn = OpenConnection();
        return (int)ScalarLong(conn, null, "SELECT COUNT(*) FROM IssueReports WHERE Status <> 'Fixed'");
    }

    public DataTable GetUnresolvedReports(int limit) =>
        Query(@"SELECT r.ReportId, e.Name AS Equipment, r.ReporterName AS ReportedBy, r.Status, r.DateReported
                FROM IssueReports r
                JOIN Equipment e ON e.EquipmentId = r.EquipmentId
                WHERE r.Status <> 'Fixed'
                ORDER BY r.ReportId DESC
                LIMIT @n", ("@n", limit));

    // ------------------------------------------------------------------ users

    /// <summary>Returns the logged-in user (Staff or Owner), or null if the credentials are wrong.</summary>
    public User? ValidateLogin(string username, string password)
    {
        string hash = User.HashPassword(password);
        DataTable t = Query(
            @"SELECT UserId, FullName, Username, Role FROM Users
              WHERE Username = @u COLLATE NOCASE AND Password = @p",
            ("@u", username.Trim()), ("@p", hash));
        if (t.Rows.Count == 0) return null;

        DataRow r = t.Rows[0];
        return User.Create(
            Convert.ToString(r["Role"]) ?? string.Empty,
            Convert.ToInt32(r["UserId"]),
            Convert.ToString(r["FullName"]) ?? string.Empty,
            Convert.ToString(r["Username"]) ?? string.Empty,
            hash);
    }

    public DataTable GetAllStaff() =>
        Query("SELECT UserId, FullName, Username FROM Users WHERE Role = 'Staff' ORDER BY FullName");

    public void AddStaff(User user)
    {
        using var conn = OpenConnection();
        long exists = ScalarLong(conn, null,
            "SELECT COUNT(*) FROM Users WHERE Username = @u COLLATE NOCASE", ("@u", user.Username));
        if (exists > 0)
            throw new InvalidOperationException("That username is already taken.");

        Execute(conn, null,
            "INSERT INTO Users (FullName, Username, Password, Role) VALUES (@n, @u, @p, @r)",
            ("@n", user.FullName), ("@u", user.Username), ("@p", user.PasswordHash), ("@r", user.Role));
    }

    /// <summary>Deletes a staff account (the owner account can never be deleted this way).</summary>
    public void DeleteUser(int id) =>
        Execute("DELETE FROM Users WHERE UserId = @id AND Role = 'Staff'", ("@id", id));

    // ---------------------------------------------------------------- helpers

    private SqliteConnection OpenConnection()
    {
        var conn = new SqliteConnection(_connectionString);
        conn.Open();
        return conn;
    }

    private static SqliteCommand CreateCommand(SqliteConnection conn, SqliteTransaction? tx, string sql,
                                               (string Name, object? Value)[] args)
    {
        SqliteCommand cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        foreach (var (name, value) in args)
            cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return cmd;
    }

    private DataTable Query(string sql, params (string Name, object? Value)[] args)
    {
        using var conn = OpenConnection();
        using var cmd = CreateCommand(conn, null, sql, args);
        using var reader = cmd.ExecuteReader();
        var table = new DataTable();
        table.Load(reader);
        return table;
    }

    private void Execute(string sql, params (string Name, object? Value)[] args)
    {
        using var conn = OpenConnection();
        Execute(conn, null, sql, args);
    }

    private static void Execute(SqliteConnection conn, SqliteTransaction? tx, string sql,
                                params (string Name, object? Value)[] args)
    {
        using var cmd = CreateCommand(conn, tx, sql, args);
        cmd.ExecuteNonQuery();
    }

    private static object? ScalarObject(SqliteConnection conn, SqliteTransaction? tx, string sql,
                                        params (string Name, object? Value)[] args)
    {
        using var cmd = CreateCommand(conn, tx, sql, args);
        return cmd.ExecuteScalar();
    }

    private static long ScalarLong(SqliteConnection conn, SqliteTransaction? tx, string sql,
                                   params (string Name, object? Value)[] args) =>
        Convert.ToInt64(ScalarObject(conn, tx, sql, args) ?? 0L, CultureInfo.InvariantCulture);
}
