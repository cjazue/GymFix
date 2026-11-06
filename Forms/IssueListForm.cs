using System.Data;
using System.Globalization;
using GymFix.Data;
using GymFix.Models;
using GymFix.UI;

namespace GymFix.Forms;

/// <summary>Issue reports: search/history by equipment, status and date, and status updates by staff.</summary>
public class IssueListForm : Form, IRefreshable
{
    private readonly DatabaseManager _db = DatabaseManager.Instance;
    private readonly bool _canUpdate;
    private IssueReport? _selected;

    // Filters and list
    private readonly TextBox _txtEquipment = Ui.CreateTextBox("Search equipment name...");
    private readonly ComboBox _cboStatusFilter = Ui.CreateCombo(new[] { "All statuses" }.Concat(IssueReport.Statuses));
    private readonly DateTimePicker _dtpDate = new()
    {
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "yyyy-MM-dd",
        ShowCheckBox = true,
        Checked = false,
        Font = Theme.Input,
        Margin = Padding.Empty
    };
    private readonly Button _btnClearFilters = Ui.CreateButton("Clear", ButtonKind.Secondary, 80, 32);
    private readonly DataGridView _grid = Ui.CreateGrid("No reports match your filters.");
    private readonly Label _lblCount = Ui.CreateLabel("", Theme.Small, Theme.TextMuted);

    // Details panel
    private readonly Label _lblFeedback = Ui.CreateFeedbackLabel();
    private readonly Label _lblEmpty = Ui.CreateLabel("Select a report from the list to view or update it.", Theme.Body, Theme.TextMuted);
    private readonly TableLayoutPanel _details = Ui.CreateStack();
    private readonly Label _lblEquipment = Ui.CreateLabel("", Theme.Body);
    private readonly Label _lblReporter = Ui.CreateLabel("", Theme.Body);
    private readonly TextBox _txtDescription = Ui.CreateTextBox("", 90);
    private readonly ComboBox _cboNewStatus = Ui.CreateCombo(IssueReport.Statuses);
    private readonly TextBox _txtAction = Ui.CreateTextBox("What was done? (required when marking as Fixed)", 90);
    private readonly Label _lblNote = Ui.CreateLabel("", Theme.Small, Theme.TextMuted);
    private readonly Button _btnUpdate = Ui.CreateButton("Update Report", ButtonKind.Primary, 150);

    public IssueListForm(User user)
    {
        _canUpdate = user.Can(Permissions.UpdateIssues);

        Text = "Issue Reports";
        Font = Theme.Body;
        BackColor = Theme.Background;

        _txtDescription.ReadOnly = true;
        _txtDescription.BackColor = Color.FromArgb(248, 250, 252);
        _txtAction.MaximumSize = new Size(0, 0);
        _lblNote.MaximumSize = new Size(Ui.S(340), 0);
        _lblNote.Margin = new Padding(0, 0, 0, Ui.S(10));
        _lblEmpty.MaximumSize = new Size(Ui.S(300), 0);

        BuildLayout();
        Ui.ColorizeStatus(_grid, "Status");

        _txtEquipment.TextChanged += (_, _) => LoadGrid();
        _cboStatusFilter.SelectedIndexChanged += (_, _) => LoadGrid();
        _dtpDate.ValueChanged += (_, _) => LoadGrid();
        _btnClearFilters.Click += (_, _) => ClearFilters();
        _grid.CellClick += (_, e) => { if (e.RowIndex >= 0) LoadSelectedRow(); };
        _grid.KeyUp += (_, e) => { if (e.KeyCode is Keys.Up or Keys.Down) LoadSelectedRow(); };
        _btnUpdate.Click += (_, _) => UpdateReport();
    }

    public void RefreshData()
    {
        LoadGrid();
        ClearDetails();
        Ui.ClearFeedback(_lblFeedback);
    }

    // ------------------------------------------------------------------ layout

    private void BuildLayout()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.Controls.Add(BuildListCard(), 0, 0);
        root.Controls.Add(BuildDetailsCard(), 1, 0);
        Controls.Add(root);
    }

    private Control BuildListCard()
    {
        Panel card = Ui.CreateCard();
        card.Dock = DockStyle.Fill;
        card.Margin = new Padding(0, 0, Ui.S(16), 0);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var toolbar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 4, RowCount = 1,
            Margin = new Padding(0, 0, 0, Ui.S(12))
        };
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Ui.S(140)));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Ui.S(170)));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        _txtEquipment.Dock = DockStyle.Fill;
        _txtEquipment.Margin = new Padding(0, 0, Ui.S(10), 0);
        _cboStatusFilter.Dock = DockStyle.Fill;
        _cboStatusFilter.Margin = new Padding(0, 0, Ui.S(10), 0);
        _dtpDate.Dock = DockStyle.Fill;
        _dtpDate.Margin = new Padding(0, 0, Ui.S(10), 0);
        _btnClearFilters.Margin = Padding.Empty;

        toolbar.Controls.Add(_txtEquipment, 0, 0);
        toolbar.Controls.Add(_cboStatusFilter, 1, 0);
        toolbar.Controls.Add(_dtpDate, 2, 0);
        toolbar.Controls.Add(_btnClearFilters, 3, 0);

        _lblCount.Margin = new Padding(0, Ui.S(8), 0, 0);

        layout.Controls.Add(toolbar, 0, 0);
        layout.Controls.Add(_grid, 0, 1);
        layout.Controls.Add(_lblCount, 0, 2);
        card.Controls.Add(layout);
        return card;
    }

    private Control BuildDetailsCard()
    {
        Panel card = Ui.CreateCard();
        card.Dock = DockStyle.Fill;
        card.AutoScroll = true;

        TableLayoutPanel stack = Ui.CreateStack();
        Label title = Ui.CreateLabel("Report details", Theme.Subheading);
        title.Margin = new Padding(0, 0, 0, Ui.S(16));

        _lblEquipment.Font = Theme.Bold;

        Ui.AddRow(_details, Ui.Field("Equipment", _lblEquipment));
        Ui.AddRow(_details, Ui.Field("Reported by", _lblReporter));
        Ui.AddRow(_details, Ui.Field("Problem description", _txtDescription));
        Ui.AddRow(_details, Ui.Field("Status", _cboNewStatus));
        Ui.AddRow(_details, Ui.Field("Action taken", _txtAction));
        Ui.AddRow(_details, _lblNote);
        Ui.AddRow(_details, Ui.CreateButtonRow(_btnUpdate));
        _details.Visible = false;

        Ui.AddRow(stack, title);
        Ui.AddRow(stack, _lblFeedback);
        Ui.AddRow(stack, _lblEmpty);
        Ui.AddRow(stack, _details);

        card.Controls.Add(stack);
        return card;
    }

    // -------------------------------------------------------------------- data

    private void LoadGrid()
    {
        try
        {
            Ui.RunBusy(this, () =>
            {
                string status = _cboStatusFilter.SelectedIndex > 0 ? _cboStatusFilter.Text : string.Empty;
                string date = _dtpDate.Checked
                    ? _dtpDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                    : string.Empty;

                DataTable table = _db.SearchReports(_txtEquipment.Text.Trim(), status, date);
                Ui.SetData(_grid, table);

                Ui.ConfigureColumn(_grid, "ReportId", "ID", 35);
                Ui.ConfigureColumn(_grid, "Equipment", "Equipment", 100);
                Ui.ConfigureColumn(_grid, "ReportedBy", "Reported By", 90);
                Ui.ConfigureColumn(_grid, "Description", "Description", 170);
                Ui.ConfigureColumn(_grid, "Status", "Status", 80);
                Ui.ConfigureColumn(_grid, "DateReported", "Reported", 85);
                Ui.ConfigureColumn(_grid, "DateFixed", "Fixed", 85);
                Ui.ConfigureColumn(_grid, "ActionTaken", "Action Taken", 130);
                _lblCount.Text = $"{table.DefaultView.Count} report(s)";
            });
        }
        catch (Exception ex)
        {
            Ui.ShowError("Could not load the reports.", ex);
        }
    }

    private void ClearFilters()
    {
        _txtEquipment.Clear();
        _cboStatusFilter.SelectedIndex = 0;
        _dtpDate.Checked = false;
        LoadGrid();
    }

    private void LoadSelectedRow()
    {
        if (_grid.CurrentRow?.DataBoundItem is not DataRowView view) return;
        LoadDetails(Convert.ToInt32(view.Row["ReportId"]));
    }

    private void LoadDetails(int reportId)
    {
        try
        {
            IssueReport? report = _db.GetReportById(reportId);
            if (report is null)
            {
                ClearDetails();
                return;
            }

            _selected = report;
            _lblEquipment.Text = report.EquipmentName;
            _lblReporter.Text = $"{report.ReporterName}  |  {report.DateReported}";
            _txtDescription.Text = report.Description;

            _cboNewStatus.Items.Clear();
            foreach (string status in report.GetAllowedStatuses()) _cboNewStatus.Items.Add(status);
            _cboNewStatus.SelectedItem = report.Status;
            _txtAction.Text = report.ActionTaken;

            bool editable = _canUpdate && !report.IsClosed;
            _cboNewStatus.Enabled = editable;
            _txtAction.ReadOnly = !editable;
            _btnUpdate.Enabled = editable;

            _lblNote.Text = !_canUpdate
                ? "You do not have permission to update reports."
                : report.IsClosed
                    ? $"Fixed on {report.DateFixed}. This report is closed."
                    : "Reports move forward only: Reported, In Progress, then Fixed.";

            Ui.ClearFeedback(_lblFeedback);
            _lblEmpty.Visible = false;
            _details.Visible = true;
        }
        catch (Exception ex)
        {
            Ui.ShowError("Could not load the report details.", ex);
        }
    }

    private void ClearDetails()
    {
        _selected = null;
        _details.Visible = false;
        _lblEmpty.Visible = true;
    }

    private void UpdateReport()
    {
        if (_selected is null) return;
        int id = _selected.ReportId;
        string status = _cboNewStatus.Text;

        try
        {
            // IssueReport.ChangeStatus (called inside the database method) enforces the rules.
            _db.UpdateReportStatus(id, status, _txtAction.Text);
            LoadGrid();
            SelectRow(id);
            LoadDetails(id);
            Ui.ShowFeedback(_lblFeedback, $"Report #{id} updated to \"{status}\".", true);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            Ui.ShowFeedback(_lblFeedback, ex.Message, false);
        }
        catch (Exception ex)
        {
            Ui.ShowError("Could not update the report.", ex);
        }
    }

    private void SelectRow(int reportId)
    {
        foreach (DataGridViewRow row in _grid.Rows)
        {
            if (Convert.ToInt32(row.Cells["ReportId"].Value) != reportId) continue;
            _grid.CurrentCell = row.Cells["ReportId"];
            row.Selected = true;
            return;
        }
    }
}
