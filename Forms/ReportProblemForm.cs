using GymFix.Data;
using GymFix.Models;
using GymFix.UI;

namespace GymFix.Forms;

/// <summary>Form for gym members (no login) to report faulty equipment.</summary>
public class ReportProblemForm : Form
{
    private readonly DatabaseManager _db = DatabaseManager.Instance;

    private readonly ComboBox _cboEquipment = Ui.CreateCombo(Array.Empty<string>());
    private readonly Label _lblStatus = Ui.CreateLabel("", Theme.Bold);
    private readonly TextBox _txtName = Ui.CreateTextBox("Your full name");
    private readonly TextBox _txtDescription = Ui.CreateTextBox("What is wrong? (e.g. belt keeps slipping, display not working)", 110);
    private readonly Label _lblFeedback = Ui.CreateFeedbackLabel();
    private readonly Button _btnSubmit = Ui.CreateButton("Submit Report", ButtonKind.Primary, 150);
    private readonly Button _btnCancel = Ui.CreateButton("Cancel", ButtonKind.Secondary, 100);

    public ReportProblemForm()
    {
        Text = "Report a Problem";
        Font = Theme.Body;
        BackColor = Theme.Background;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoScroll = true;
        ClientSize = new Size(Ui.S(520), Ui.S(640));

        BuildLayout();
        LoadEquipment();

        AcceptButton = _btnSubmit;
        CancelButton = _btnCancel;
        _cboEquipment.SelectedIndexChanged += (_, _) => UpdateStatusLabel();
        _btnSubmit.Click += (_, _) => Submit();
        _btnCancel.Click += (_, _) => DialogResult = DialogResult.Cancel;
    }

    private void BuildLayout()
    {
        var outer = new Panel { Dock = DockStyle.Fill, Padding = Ui.Pad(24) };
        Panel card = Ui.CreateCard();
        card.Dock = DockStyle.Fill;
        card.Padding = Ui.Pad(24);

        TableLayoutPanel stack = Ui.CreateStack();

        Label title = Ui.CreateLabel("Report a problem", Theme.Heading);
        Label subtitle = Ui.CreateLabel("Help us keep the gym safe. Tell us which equipment is faulty.", Theme.Body, Theme.TextMuted);
        subtitle.MaximumSize = new Size(Ui.S(420), 0);
        subtitle.Margin = new Padding(0, Ui.S(4), 0, Ui.S(20));

        _lblStatus.Margin = new Padding(0, 0, 0, Ui.S(14));

        Ui.AddRow(stack, title);
        Ui.AddRow(stack, subtitle);
        Ui.AddRow(stack, Ui.Field("Equipment", _cboEquipment));
        Ui.AddRow(stack, _lblStatus);
        Ui.AddRow(stack, Ui.Field("Your name", _txtName));
        Ui.AddRow(stack, Ui.Field("Describe the problem", _txtDescription));
        Ui.AddRow(stack, _lblFeedback);
        Ui.AddRow(stack, Ui.CreateButtonRow(_btnSubmit, _btnCancel));

        card.Controls.Add(stack);
        outer.Controls.Add(card);
        Controls.Add(outer);
    }

    private void LoadEquipment()
    {
        try
        {
            List<Equipment> list = _db.GetEquipmentList();
            _cboEquipment.DisplayMember = nameof(Equipment.DisplayName);
            _cboEquipment.ValueMember = nameof(Equipment.EquipmentId);
            _cboEquipment.DataSource = list;

            if (list.Count == 0)
            {
                _btnSubmit.Enabled = false;
                Ui.ShowFeedback(_lblFeedback, "No equipment has been registered yet. Please tell the gym staff.", false);
            }
            UpdateStatusLabel();
        }
        catch (Exception ex)
        {
            _btnSubmit.Enabled = false;
            Ui.ShowError("Could not load the equipment list.", ex);
        }
    }

    private void UpdateStatusLabel()
    {
        if (_cboEquipment.SelectedItem is Equipment equipment)
        {
            _lblStatus.Text = $"Current status: {equipment.Status}";
            _lblStatus.ForeColor = Ui.StatusColor(equipment.Status);
        }
        else
        {
            _lblStatus.Text = string.Empty;
        }
    }

    private void Submit()
    {
        Ui.ClearFeedback(_lblFeedback);
        if (_cboEquipment.SelectedItem is not Equipment equipment)
        {
            Ui.ShowFeedback(_lblFeedback, "Please select the equipment.", false);
            return;
        }

        try
        {
            var report = new IssueReport(equipment.EquipmentId, _txtName.Text, _txtDescription.Text);
            _db.AddReport(report);
            Ui.ShowInfo(
                $"Thank you, {report.ReporterName}!\n\nYour report for \"{equipment.Name}\" was submitted. The staff will check it soon.",
                "Report submitted");
            DialogResult = DialogResult.OK;
        }
        catch (ArgumentException ex)
        {
            Ui.ShowFeedback(_lblFeedback, ex.Message, false);
        }
        catch (Exception ex)
        {
            Ui.ShowError("Could not submit your report.", ex);
        }
    }
}
