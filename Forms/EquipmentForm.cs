using System.Data;
using GymFix.Data;
using GymFix.Models;
using GymFix.UI;

namespace GymFix.Forms;

/// <summary>Equipment module: full CRUD (add, view, edit, delete) with search and a status filter.</summary>
public class EquipmentForm : Form, IRefreshable
{
    private readonly DatabaseManager _db = DatabaseManager.Instance;

    // List side
    private readonly TextBox _txtSearch = Ui.CreateTextBox("Search by name, category or location...");
    private readonly ComboBox _cboFilter = Ui.CreateCombo(new[] { "All statuses" }.Concat(Equipment.ValidStatuses));
    private readonly DataGridView _grid = Ui.CreateGrid("No equipment found.\nTry another search or add new equipment.");
    private readonly Label _lblCount = Ui.CreateLabel("", Theme.Small, Theme.TextMuted);

    // Form side
    private readonly Label _lblFormTitle = Ui.CreateLabel("Add equipment", Theme.Subheading);
    private readonly TextBox _txtName = Ui.CreateTextBox("e.g. Treadmill 03");
    private readonly ComboBox _cboCategory = Ui.CreateCombo(Equipment.Categories);
    private readonly TextBox _txtLocation = Ui.CreateTextBox("e.g. Cardio Area");
    private readonly ComboBox _cboStatus = Ui.CreateCombo(Equipment.ValidStatuses);
    private readonly Label _lblFeedback = Ui.CreateFeedbackLabel();
    private readonly Button _btnSave = Ui.CreateButton("Add Equipment", ButtonKind.Primary, 140);
    private readonly Button _btnDelete = Ui.CreateButton("Delete", ButtonKind.Danger, 90);
    private readonly Button _btnClear = Ui.CreateButton("Clear", ButtonKind.Secondary, 90);

    private int? _selectedId; // null = adding a new record, otherwise editing this record

    public EquipmentForm()
    {
        Text = "Equipment";
        Font = Theme.Body;
        BackColor = Theme.Background;

        BuildLayout();
        _btnDelete.Enabled = false;
        Ui.ColorizeStatus(_grid, "Status");

        _txtSearch.TextChanged += (_, _) => LoadGrid();
        _cboFilter.SelectedIndexChanged += (_, _) => LoadGrid();
        _grid.CellClick += (_, e) => { if (e.RowIndex >= 0) LoadSelected(); };
        _grid.KeyUp += (_, e) => { if (e.KeyCode is Keys.Up or Keys.Down) LoadSelected(); };
        _btnSave.Click += (_, _) => Save();
        _btnDelete.Click += (_, _) => DeleteSelected();
        _btnClear.Click += (_, _) => ClearForm(clearFeedback: true);
    }

    public void RefreshData()
    {
        LoadGrid();
        ClearForm(clearFeedback: true);
    }

    // ------------------------------------------------------------------ layout

    private void BuildLayout()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 66));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.Controls.Add(BuildListCard(), 0, 0);
        root.Controls.Add(BuildEditCard(), 1, 0);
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
            Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, RowCount = 1,
            Margin = new Padding(0, 0, 0, Ui.S(12))
        };
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Ui.S(170)));
        _txtSearch.Dock = DockStyle.Fill;
        _txtSearch.Margin = new Padding(0, 0, Ui.S(10), 0);
        _cboFilter.Dock = DockStyle.Fill;
        toolbar.Controls.Add(_txtSearch, 0, 0);
        toolbar.Controls.Add(_cboFilter, 1, 0);

        _lblCount.Margin = new Padding(0, Ui.S(8), 0, 0);

        layout.Controls.Add(toolbar, 0, 0);
        layout.Controls.Add(_grid, 0, 1);
        layout.Controls.Add(_lblCount, 0, 2);
        card.Controls.Add(layout);
        return card;
    }

    private Control BuildEditCard()
    {
        Panel card = Ui.CreateCard();
        card.Dock = DockStyle.Fill;
        card.AutoScroll = true;

        TableLayoutPanel stack = Ui.CreateStack();
        _lblFormTitle.Margin = new Padding(0, 0, 0, Ui.S(16));

        Ui.AddRow(stack, _lblFormTitle);
        Ui.AddRow(stack, Ui.Field("Equipment name", _txtName));
        Ui.AddRow(stack, Ui.Field("Category", _cboCategory));
        Ui.AddRow(stack, Ui.Field("Location in gym", _txtLocation));
        Ui.AddRow(stack, Ui.Field("Status", _cboStatus));
        Ui.AddRow(stack, _lblFeedback);
        Ui.AddRow(stack, Ui.CreateButtonRow(_btnSave, _btnDelete, _btnClear));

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
                DataTable table = _db.SearchEquipment(_txtSearch.Text.Trim());
                table.DefaultView.RowFilter = _cboFilter.SelectedIndex > 0
                    ? $"Status = '{_cboFilter.Text}'"
                    : string.Empty;

                Ui.SetData(_grid, table);
                Ui.HideColumn(_grid, "EquipmentId");
                Ui.ConfigureColumn(_grid, "Name", "Equipment", 130);
                Ui.ConfigureColumn(_grid, "Category", "Category", 80);
                Ui.ConfigureColumn(_grid, "Location", "Location", 110);
                Ui.ConfigureColumn(_grid, "Status", "Status", 80);
                _lblCount.Text = $"{table.DefaultView.Count} item(s)";
            });
        }
        catch (Exception ex)
        {
            Ui.ShowError("Could not load the equipment list.", ex);
        }
    }

    private void LoadSelected()
    {
        if (_grid.CurrentRow?.DataBoundItem is not DataRowView view) return;
        DataRow row = view.Row;

        _selectedId = Convert.ToInt32(row["EquipmentId"]);
        _txtName.Text = Convert.ToString(row["Name"]) ?? string.Empty;
        _cboCategory.SelectedItem = Convert.ToString(row["Category"]);
        _txtLocation.Text = Convert.ToString(row["Location"]) ?? string.Empty;
        _cboStatus.SelectedItem = Convert.ToString(row["Status"]);

        SetMode(editing: true);
        Ui.ClearFeedback(_lblFeedback);
    }

    private void Save()
    {
        Ui.ClearFeedback(_lblFeedback);
        try
        {
            // The Equipment class validates the values and throws ArgumentException if something is wrong.
            var equipment = new Equipment(_selectedId ?? 0, _txtName.Text, _cboCategory.Text,
                                          _txtLocation.Text, _cboStatus.Text);
            bool isNew = _selectedId is null;

            if (isNew) _db.AddEquipment(equipment);
            else _db.UpdateEquipment(equipment);

            LoadGrid();
            ClearForm(clearFeedback: true);
            Ui.ShowFeedback(_lblFeedback,
                isNew ? $"\"{equipment.Name}\" was added." : $"\"{equipment.Name}\" was updated.", true);
        }
        catch (ArgumentException ex)
        {
            Ui.ShowFeedback(_lblFeedback, ex.Message, false);
        }
        catch (Exception ex)
        {
            Ui.ShowError("Could not save the equipment.", ex);
        }
    }

    private void DeleteSelected()
    {
        if (_selectedId is null) return;
        string name = _txtName.Text;
        if (!Ui.Confirm($"Delete \"{name}\"?\nThis cannot be undone.", "Delete equipment")) return;

        try
        {
            _db.DeleteEquipment(_selectedId.Value);
            LoadGrid();
            ClearForm(clearFeedback: true);
            Ui.ShowFeedback(_lblFeedback, $"\"{name}\" was deleted.", true);
        }
        catch (InvalidOperationException ex)
        {
            Ui.ShowFeedback(_lblFeedback, ex.Message, false);
        }
        catch (Exception ex)
        {
            Ui.ShowError("Could not delete the equipment.", ex);
        }
    }

    private void ClearForm(bool clearFeedback)
    {
        _selectedId = null;
        _txtName.Clear();
        _txtLocation.Clear();
        _cboCategory.SelectedIndex = 0;
        _cboStatus.SelectedIndex = 0;
        _grid.ClearSelection();
        _grid.CurrentCell = null;
        if (clearFeedback) Ui.ClearFeedback(_lblFeedback);
        SetMode(editing: false);
    }

    private void SetMode(bool editing)
    {
        _lblFormTitle.Text = editing ? "Edit equipment" : "Add equipment";
        _btnSave.Text = editing ? "Save Changes" : "Add Equipment";
        _btnDelete.Enabled = editing;
    }
}
