using System.Data;
using GymFix.Data;
using GymFix.Models;
using GymFix.UI;

namespace GymFix.Forms;

/// <summary>Owner-only: create and delete staff accounts.</summary>
public class StaffManagementForm : Form, IRefreshable
{
    private readonly DatabaseManager _db = DatabaseManager.Instance;

    private readonly DataGridView _grid = Ui.CreateGrid("No staff accounts yet.\nCreate one using the form on the right.");
    private readonly Label _lblCount = Ui.CreateLabel("", Theme.Small, Theme.TextMuted);
    private readonly Button _btnDelete = Ui.CreateButton("Delete Selected", ButtonKind.Danger, 150, 36);

    private readonly TextBox _txtFullName = Ui.CreateTextBox("e.g. Juan Dela Cruz");
    private readonly TextBox _txtUsername = Ui.CreateTextBox("e.g. juan.staff");
    private readonly TextBox _txtPassword = Ui.CreateTextBox("At least 6 characters");
    private readonly TextBox _txtConfirm = Ui.CreateTextBox("Type the password again");
    private readonly Label _lblFeedback = Ui.CreateFeedbackLabel();
    private readonly Button _btnAdd = Ui.CreateButton("Add Staff", ButtonKind.Primary, 120);
    private readonly Button _btnClear = Ui.CreateButton("Clear", ButtonKind.Secondary, 90);

    private int? _selectedId;
    private string _selectedName = string.Empty;

    public StaffManagementForm()
    {
        Text = "Staff Accounts";
        Font = Theme.Body;
        BackColor = Theme.Background;

        _txtPassword.UseSystemPasswordChar = true;
        _txtConfirm.UseSystemPasswordChar = true;
        _btnDelete.Enabled = false;

        BuildLayout();

        _grid.CellClick += (_, e) => { if (e.RowIndex >= 0) SelectCurrentRow(); };
        _grid.KeyUp += (_, e) => { if (e.KeyCode is Keys.Up or Keys.Down) SelectCurrentRow(); };
        _btnDelete.Click += (_, _) => DeleteSelected();
        _btnAdd.Click += (_, _) => AddStaff();
        _btnClear.Click += (_, _) => ClearForm(clearFeedback: true);
    }

    public void RefreshData()
    {
        LoadGrid();
        ClearForm(clearFeedback: true);
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.Controls.Add(BuildListCard(), 0, 0);
        root.Controls.Add(BuildAddCard(), 1, 0);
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

        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, RowCount = 1,
            Margin = new Padding(0, 0, 0, Ui.S(12))
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        Label title = Ui.CreateLabel("Staff accounts", Theme.Subheading);
        title.Anchor = AnchorStyles.Left;
        _btnDelete.Margin = Padding.Empty;
        header.Controls.Add(title, 0, 0);
        header.Controls.Add(_btnDelete, 1, 0);

        _lblCount.Margin = new Padding(0, Ui.S(8), 0, 0);

        layout.Controls.Add(header, 0, 0);
        layout.Controls.Add(_grid, 0, 1);
        layout.Controls.Add(_lblCount, 0, 2);
        card.Controls.Add(layout);
        return card;
    }

    private Control BuildAddCard()
    {
        Panel card = Ui.CreateCard();
        card.Dock = DockStyle.Fill;
        card.AutoScroll = true;

        TableLayoutPanel stack = Ui.CreateStack();
        Label title = Ui.CreateLabel("Add staff account", Theme.Subheading);
        title.Margin = new Padding(0, 0, 0, Ui.S(16));

        Ui.AddRow(stack, title);
        Ui.AddRow(stack, Ui.Field("Full name", _txtFullName));
        Ui.AddRow(stack, Ui.Field("Username", _txtUsername));
        Ui.AddRow(stack, Ui.Field("Password", _txtPassword));
        Ui.AddRow(stack, Ui.Field("Confirm password", _txtConfirm));
        Ui.AddRow(stack, _lblFeedback);
        Ui.AddRow(stack, Ui.CreateButtonRow(_btnAdd, _btnClear));

        card.Controls.Add(stack);
        return card;
    }

    private void LoadGrid()
    {
        try
        {
            Ui.RunBusy(this, () =>
            {
                DataTable table = _db.GetAllStaff();
                Ui.SetData(_grid, table);
                Ui.HideColumn(_grid, "UserId");
                Ui.ConfigureColumn(_grid, "FullName", "Full Name", 120);
                Ui.ConfigureColumn(_grid, "Username", "Username", 100);
                _lblCount.Text = $"{table.DefaultView.Count} staff account(s)";
            });
            _selectedId = null;
            _btnDelete.Enabled = false;
        }
        catch (Exception ex)
        {
            Ui.ShowError("Could not load the staff accounts.", ex);
        }
    }

    private void SelectCurrentRow()
    {
        if (_grid.CurrentRow?.DataBoundItem is not DataRowView view) return;
        _selectedId = Convert.ToInt32(view.Row["UserId"]);
        _selectedName = Convert.ToString(view.Row["FullName"]) ?? string.Empty;
        _btnDelete.Enabled = true;
    }

    private void AddStaff()
    {
        Ui.ClearFeedback(_lblFeedback);
        try
        {
            string password = _txtPassword.Text;
            if (password.Length < 6)
                throw new ArgumentException("Password must be at least 6 characters.");
            if (password != _txtConfirm.Text)
                throw new ArgumentException("Passwords do not match.");

            // The Staff class validates the name and username.
            var staff = new Staff(0, _txtFullName.Text, _txtUsername.Text, User.HashPassword(password));
            _db.AddStaff(staff);

            LoadGrid();
            ClearForm(clearFeedback: true);
            Ui.ShowFeedback(_lblFeedback, $"Staff account \"{staff.Username}\" was created.", true);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            Ui.ShowFeedback(_lblFeedback, ex.Message, false);
        }
        catch (Exception ex)
        {
            Ui.ShowError("Could not create the staff account.", ex);
        }
    }

    private void DeleteSelected()
    {
        if (_selectedId is null) return;
        if (!Ui.Confirm($"Delete the staff account of \"{_selectedName}\"?\nThey will no longer be able to log in.",
                        "Delete staff account")) return;

        try
        {
            string name = _selectedName;
            _db.DeleteUser(_selectedId.Value);
            LoadGrid();
            Ui.ShowFeedback(_lblFeedback, $"\"{name}\" was deleted.", true);
        }
        catch (Exception ex)
        {
            Ui.ShowError("Could not delete the staff account.", ex);
        }
    }

    private void ClearForm(bool clearFeedback)
    {
        _txtFullName.Clear();
        _txtUsername.Clear();
        _txtPassword.Clear();
        _txtConfirm.Clear();
        if (clearFeedback) Ui.ClearFeedback(_lblFeedback);
    }
}
