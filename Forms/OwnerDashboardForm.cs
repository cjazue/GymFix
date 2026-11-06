using GymFix.Data;
using GymFix.UI;

namespace GymFix.Forms;

/// <summary>Owner summary: equipment health, unresolved issues, and the most reported equipment.</summary>
public class OwnerDashboardForm : Form, IRefreshable
{
    private readonly DatabaseManager _db = DatabaseManager.Instance;

    private readonly Label _lblTotal = Ui.CreateLabel("0", Theme.Big, Theme.TextDark);
    private readonly Label _lblWorking = Ui.CreateLabel("0", Theme.Big, Theme.Success);
    private readonly Label _lblAttention = Ui.CreateLabel("0", Theme.Big, Theme.Warning);
    private readonly Label _lblUnresolved = Ui.CreateLabel("0", Theme.Big, Theme.Danger);
    private readonly DataGridView _gridMost = Ui.CreateGrid("No reports yet.\nReports from members will appear here.");
    private readonly DataGridView _gridOpen = Ui.CreateGrid("All caught up.\nThere are no unresolved reports.");
    private readonly Button _btnRefresh = Ui.CreateButton("Refresh", ButtonKind.Secondary, 100, 36);

    public OwnerDashboardForm()
    {
        Text = "Dashboard";
        Font = Theme.Body;
        BackColor = Theme.Background;

        BuildLayout();
        Ui.ColorizeStatus(_gridOpen, "Status");
        _btnRefresh.Click += (_, _) => RefreshData();
    }

    public void RefreshData()
    {
        try
        {
            Ui.RunBusy(this, () =>
            {
                int total = _db.GetEquipmentCount();
                int working = _db.GetEquipmentCount("Working");
                _lblTotal.Text = total.ToString();
                _lblWorking.Text = working.ToString();
                _lblAttention.Text = (total - working).ToString();
                _lblUnresolved.Text = _db.GetUnresolvedCount().ToString();

                Ui.SetData(_gridMost, _db.GetMostReportedEquipment());
                Ui.ConfigureColumn(_gridMost, "Equipment", "Equipment", 140);
                Ui.ConfigureColumn(_gridMost, "Reports", "Total Reports", 70);
                Ui.ConfigureColumn(_gridMost, "Unresolved", "Unresolved", 70);

                Ui.SetData(_gridOpen, _db.GetUnresolvedReports(8));
                Ui.ConfigureColumn(_gridOpen, "ReportId", "ID", 35);
                Ui.ConfigureColumn(_gridOpen, "Equipment", "Equipment", 110);
                Ui.ConfigureColumn(_gridOpen, "ReportedBy", "Reported By", 90);
                Ui.ConfigureColumn(_gridOpen, "Status", "Status", 80);
                Ui.ConfigureColumn(_gridOpen, "DateReported", "Reported", 85);
            });
        }
        catch (Exception ex)
        {
            Ui.ShowError("Could not load the dashboard.", ex);
        }
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Refresh button (right aligned)
        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft,
            Margin = new Padding(0, 0, 0, Ui.S(8))
        };
        _btnRefresh.Margin = Padding.Empty;
        toolbar.Controls.Add(_btnRefresh);

        // Four stat cards
        var stats = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 4, RowCount = 1,
            Margin = new Padding(0, 0, 0, Ui.S(16))
        };
        for (int i = 0; i < 4; i++) stats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        stats.Controls.Add(CreateStatCard("Total equipment", _lblTotal, "Registered in the gym", true), 0, 0);
        stats.Controls.Add(CreateStatCard("Working", _lblWorking, "Ready to use", true), 1, 0);
        stats.Controls.Add(CreateStatCard("Needs attention", _lblAttention, "Under repair or out of order", true), 2, 0);
        stats.Controls.Add(CreateStatCard("Unresolved issues", _lblUnresolved, "Reported or in progress", false), 3, 0);

        // Two tables
        var tables = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        tables.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        tables.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        tables.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Panel most = Ui.CreateSection("Most reported equipment", _gridMost);
        most.Margin = new Padding(0, 0, Ui.S(16), 0);
        Panel open = Ui.CreateSection("Unresolved reports", _gridOpen);
        tables.Controls.Add(most, 0, 0);
        tables.Controls.Add(open, 1, 0);

        root.Controls.Add(toolbar, 0, 0);
        root.Controls.Add(stats, 0, 1);
        root.Controls.Add(tables, 0, 2);
        Controls.Add(root);
    }

    private static Panel CreateStatCard(string caption, Label value, string hint, bool gapAfter)
    {
        Panel card = Ui.CreateCard();
        card.Dock = DockStyle.Fill;
        card.Height = Ui.S(130);
        card.Margin = new Padding(0, 0, gapAfter ? Ui.S(16) : 0, 0);

        TableLayoutPanel stack = Ui.CreateStack();
        Label captionLabel = Ui.CreateLabel(caption, Theme.Bold, Theme.TextMuted);
        Label hintLabel = Ui.CreateLabel(hint, Theme.Small, Theme.TextMuted);
        value.Margin = new Padding(0, Ui.S(2), 0, Ui.S(2));
        Ui.AddRow(stack, captionLabel);
        Ui.AddRow(stack, value);
        Ui.AddRow(stack, hintLabel);
        card.Controls.Add(stack);
        return card;
    }
}
