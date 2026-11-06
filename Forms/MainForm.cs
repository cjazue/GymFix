using GymFix.Models;
using GymFix.UI;

namespace GymFix.Forms;

/// <summary>
/// Main window for Staff and Owner: sidebar navigation plus a content area that hosts the pages.
/// What shows in the sidebar depends on the logged-in user's permissions (polymorphism in User).
/// </summary>
public class MainForm : Form
{
    private sealed record NavItem(string Key, string Title, string Subtitle, Func<Form> Create);

    private readonly User _user;
    private readonly Dictionary<string, Form> _pages = new();
    private readonly Dictionary<string, Button> _navButtons = new();
    private readonly Panel _host = new();
    private readonly Label _lblTitle = Ui.CreateLabel("", Theme.Heading);
    private readonly Label _lblSubtitle = Ui.CreateLabel("", Theme.Body, Theme.TextMuted);
    private readonly List<NavItem> _items = new();

    public MainForm(User user)
    {
        _user = user;

        Text = $"GymFix - {user.GetDashboardTitle()}";
        Font = Theme.Body;
        BackColor = Theme.Background;
        MinimumSize = new Size(Ui.S(1000), Ui.S(640));
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;

        BuildNavItems();

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Ui.S(250)));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.Controls.Add(BuildSidebar(), 0, 0);
        root.Controls.Add(BuildContent(), 1, 0);
        Controls.Add(root);

        Load += (_, _) => NavigateTo(_items[0]);
    }

    private void BuildNavItems()
    {
        if (_user.Can(Permissions.ViewSummary))
            _items.Add(new NavItem("dashboard", "Dashboard", "Overview of equipment health and open issues.",
                () => new OwnerDashboardForm()));
        if (_user.Can(Permissions.UpdateIssues))
            _items.Add(new NavItem("issues", "Issue Reports", "Review member reports and track repairs.",
                () => new IssueListForm(_user)));
        if (_user.Can(Permissions.ManageEquipment))
            _items.Add(new NavItem("equipment", "Equipment", "Manage the gym's equipment inventory.",
                () => new EquipmentForm()));
        if (_user.Can(Permissions.ManageStaff))
            _items.Add(new NavItem("staff", "Staff Accounts", "Create and remove staff accounts.",
                () => new StaffManagementForm()));
    }

    private Control BuildSidebar()
    {
        var panel = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Sidebar };
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = Ui.Pad(16)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        Label brand = Ui.CreateLabel("GymFix", Theme.Heading, Color.White);
        brand.Margin = new Padding(Ui.S(6), Ui.S(8), 0, Ui.S(18));

        // Signed-in user block
        TableLayoutPanel userBlock = Ui.CreateStack();
        userBlock.Margin = new Padding(0, 0, 0, Ui.S(18));
        userBlock.Padding = Ui.Pad(12);
        userBlock.BackColor = Theme.SidebarHover;
        Label name = Ui.CreateLabel(_user.FullName, Theme.Bold, Color.White);
        Label role = Ui.CreateLabel($"{_user.Role}  |  {_user.GetDashboardTitle()}", Theme.Small, Color.FromArgb(148, 163, 184));
        role.Margin = new Padding(0, Ui.S(2), 0, 0);
        Ui.AddRow(userBlock, name);
        Ui.AddRow(userBlock, role);

        // Navigation
        var navHost = new Panel { Dock = DockStyle.Fill };
        TableLayoutPanel navStack = Ui.CreateStack();
        foreach (NavItem item in _items)
        {
            Button button = CreateNavButton(item);
            _navButtons[item.Key] = button;
            Ui.AddRow(navStack, button);
        }
        navHost.Controls.Add(navStack);

        Button logout = Ui.CreateButton("Log out", ButtonKind.Secondary, 200, 42);
        logout.Margin = new Padding(0);
        logout.Dock = DockStyle.Fill;
        logout.Click += (_, _) => LogOut();

        layout.Controls.Add(brand, 0, 0);
        layout.Controls.Add(userBlock, 0, 1);
        layout.Controls.Add(navHost, 0, 2);
        layout.Controls.Add(logout, 0, 3);
        panel.Controls.Add(layout);
        return panel;
    }

    private Button CreateNavButton(NavItem item)
    {
        var button = new Button
        {
            Text = item.Title,
            Height = Ui.S(46),
            FlatStyle = FlatStyle.Flat,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = Theme.Input,
            ForeColor = Color.FromArgb(203, 213, 225),
            BackColor = Theme.Sidebar,
            Cursor = Cursors.Hand,
            Padding = new Padding(Ui.S(14), 0, 0, 0),
            Margin = new Padding(0, 0, 0, Ui.S(4)),
            UseVisualStyleBackColor = false
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = Theme.SidebarHover;
        button.FlatAppearance.MouseDownBackColor = Theme.SidebarHover;
        button.Click += (_, _) => NavigateTo(item);
        return button;
    }

    private Control BuildContent()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 1, RowCount = 2,
            Padding = Ui.Pad(28, 22, 28, 14)
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.Controls.Add(_lblTitle, 0, 0);
        header.Controls.Add(_lblSubtitle, 0, 1);

        _host.Dock = DockStyle.Fill;
        _host.Padding = Ui.Pad(28, 0, 28, 24);

        layout.Controls.Add(header, 0, 0);
        layout.Controls.Add(_host, 0, 1);
        return layout;
    }

    private void NavigateTo(NavItem item)
    {
        if (!_pages.TryGetValue(item.Key, out Form? page))
        {
            page = item.Create();
            page.TopLevel = false;
            page.FormBorderStyle = FormBorderStyle.None;
            page.Dock = DockStyle.Fill;
            _pages[item.Key] = page;
            _host.Controls.Add(page);
        }

        foreach (var pair in _pages)
        {
            if (pair.Value == page) pair.Value.Show();
            else pair.Value.Hide();
        }

        (page as IRefreshable)?.RefreshData();

        _lblTitle.Text = item.Title;
        _lblSubtitle.Text = item.Subtitle;
        SetActiveButton(item.Key);
    }

    private void SetActiveButton(string key)
    {
        foreach (var pair in _navButtons)
        {
            bool active = pair.Key == key;
            pair.Value.BackColor = active ? Theme.Primary : Theme.Sidebar;
            pair.Value.ForeColor = active ? Color.White : Color.FromArgb(203, 213, 225);
            pair.Value.FlatAppearance.MouseOverBackColor = active ? Theme.PrimaryDark : Theme.SidebarHover;
        }
    }

    private void LogOut()
    {
        if (!Ui.Confirm("Log out of GymFix?", "Log out")) return;
        DialogResult = DialogResult.Retry; // tells Program.cs to show the login screen again
        Close();
    }
}
