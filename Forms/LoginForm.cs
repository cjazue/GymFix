using GymFix.Data;
using GymFix.Models;
using GymFix.UI;

namespace GymFix.Forms;

/// <summary>Login screen for Staff and Owner. Members open "Report a Problem" without logging in.</summary>
public class LoginForm : Form
{
    private readonly DatabaseManager _db = DatabaseManager.Instance;

    private readonly TextBox _txtUsername = Ui.CreateTextBox("Username");
    private readonly TextBox _txtPassword = Ui.CreateTextBox("Password");
    private readonly CheckBox _chkShow = new()
    {
        Text = "Show password",
        AutoSize = true,
        Font = Theme.Small,
        ForeColor = Theme.TextMuted,
        Cursor = Cursors.Hand,
        Margin = new Padding(0, 0, 0, Ui.S(10))
    };
    private readonly Label _lblError = Ui.CreateFeedbackLabel();
    private readonly Button _btnLogin = Ui.CreateButton("Sign In", ButtonKind.Primary, 300, 44);
    private readonly Button _btnReport = Ui.CreateButton("Report a Problem", ButtonKind.Secondary, 300, 44);

    public User? CurrentUser { get; private set; }

    public LoginForm()
    {
        Text = "GymFix - Sign in";
        Font = Theme.Body;
        BackColor = Theme.Background;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(Ui.S(900), Ui.S(560));
        Rectangle area = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 800);
        Size = new Size(Math.Min(Ui.S(1040), area.Width), Math.Min(Ui.S(660), area.Height));

        _txtPassword.UseSystemPasswordChar = true;
        BuildLayout();

        AcceptButton = _btnLogin;
        _chkShow.CheckedChanged += (_, _) => _txtPassword.UseSystemPasswordChar = !_chkShow.Checked;
        _btnLogin.Click += (_, _) => SignIn();
        _btnReport.Click += (_, _) => OpenReportForm();
        Shown += (_, _) => _txtUsername.Focus();
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.Controls.Add(BuildBrandPanel(), 0, 0);
        root.Controls.Add(BuildLoginPanel(), 1, 0);
        Controls.Add(root);
    }

    private Control BuildBrandPanel()
    {
        var panel = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Sidebar };
        var center = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = Ui.Pad(48)
        };
        center.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        center.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        center.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        TableLayoutPanel stack = Ui.CreateStack();
        stack.Dock = DockStyle.Fill;

        Label brand = Ui.CreateLabel("GymFix", Theme.Big, Color.White);
        brand.Margin = new Padding(0, 0, 0, Ui.S(8));

        Label accent = new() { Height = Ui.S(4), Width = Ui.S(56), BackColor = Theme.Primary, Margin = new Padding(0, 0, 0, Ui.S(20)) };

        Label tagline = Ui.CreateLabel("Gym equipment issue reporting and monitoring.", Theme.Subheading, Color.FromArgb(226, 232, 240));
        tagline.MaximumSize = new Size(Ui.S(360), 0);
        tagline.Margin = new Padding(0, 0, 0, Ui.S(24));

        Label points = Ui.CreateLabel(
            "Report faulty equipment in seconds\nTrack every repair from report to fix\nKeep your gym safe and running",
            Theme.Body, Color.FromArgb(148, 163, 184));

        Ui.AddRow(stack, brand);
        Ui.AddRow(stack, accent);
        Ui.AddRow(stack, tagline);
        Ui.AddRow(stack, points);
        center.Controls.Add(stack, 0, 1);
        panel.Controls.Add(center);
        return panel;
    }

    private Control BuildLoginPanel()
    {
        var panel = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };
        var center = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 3 };
        center.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        center.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        center.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        center.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        center.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        center.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        var card = new TableLayoutPanel
        {
            ColumnCount = 1,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MinimumSize = new Size(Ui.S(380), 0),
            Padding = Ui.Pad(32),
            Anchor = AnchorStyles.None
        };
        card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Ui.ApplyCardStyle(card);

        Label title = Ui.CreateLabel("Welcome back", Theme.Heading);
        Label subtitle = Ui.CreateLabel("Staff and owners: sign in to continue.", Theme.Body, Theme.TextMuted);
        subtitle.Margin = new Padding(0, Ui.S(2), 0, Ui.S(24));

        Label memberHint = Ui.CreateLabel("Gym member? No account needed.", Theme.Small, Theme.TextMuted);
        memberHint.TextAlign = ContentAlignment.MiddleCenter;
        memberHint.AutoSize = false;
        memberHint.Height = Ui.S(24);
        memberHint.Margin = new Padding(0, Ui.S(12), 0, Ui.S(4));

        _btnLogin.Margin = new Padding(0, 0, 0, Ui.S(6));
        _btnReport.Margin = new Padding(0);

        Ui.AddRow(card, title);
        Ui.AddRow(card, subtitle);
        Ui.AddRow(card, Ui.Field("Username", _txtUsername));
        Ui.AddRow(card, Ui.Field("Password", _txtPassword));
        Ui.AddRow(card, _chkShow);
        Ui.AddRow(card, _lblError);
        Ui.AddRow(card, _btnLogin);
        Ui.AddRow(card, memberHint);
        Ui.AddRow(card, _btnReport);

        center.Controls.Add(card, 1, 1);
        panel.Controls.Add(center);
        return panel;
    }

    private void SignIn()
    {
        Ui.ClearFeedback(_lblError);
        string username = _txtUsername.Text.Trim();
        string password = _txtPassword.Text;

        if (username.Length == 0 || password.Length == 0)
        {
            Ui.ShowFeedback(_lblError, "Please enter your username and password.", false);
            return;
        }

        try
        {
            User? user = null;
            Ui.RunBusy(this, () => user = _db.ValidateLogin(username, password));

            if (user is null)
            {
                Ui.ShowFeedback(_lblError, "Incorrect username or password.", false);
                _txtPassword.Clear();
                _txtPassword.Focus();
                return;
            }

            CurrentUser = user;
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            Ui.ShowError("Could not sign in.", ex);
        }
    }

    private void OpenReportForm()
    {
        using var form = new ReportProblemForm();
        form.ShowDialog(this);
    }
}
