using System.Data;

namespace GymFix.UI;

public enum ButtonKind { Primary, Secondary, Danger }

/// <summary>Implemented by pages that reload their data every time they are shown.</summary>
public interface IRefreshable
{
    void RefreshData();
}

/// <summary>The one design system used by every screen: colors and fonts.</summary>
public static class Theme
{
    public static readonly Color Primary = Color.FromArgb(249, 115, 22);
    public static readonly Color PrimaryDark = Color.FromArgb(234, 88, 12);
    public static readonly Color Sidebar = Color.FromArgb(15, 23, 42);
    public static readonly Color SidebarHover = Color.FromArgb(30, 41, 59);
    public static readonly Color Background = Color.FromArgb(241, 245, 249);
    public static readonly Color Card = Color.White;
    public static readonly Color Border = Color.FromArgb(226, 232, 240);
    public static readonly Color TextDark = Color.FromArgb(15, 23, 42);
    public static readonly Color TextMuted = Color.FromArgb(100, 116, 139);
    public static readonly Color Success = Color.FromArgb(22, 163, 74);
    public static readonly Color Warning = Color.FromArgb(217, 119, 6);
    public static readonly Color Danger = Color.FromArgb(220, 38, 38);

    public static readonly Font Body = new("Segoe UI", 10f);
    public static readonly Font Input = new("Segoe UI", 10.5f);
    public static readonly Font Bold = new("Segoe UI Semibold", 10f);
    public static readonly Font Small = new("Segoe UI", 9f);
    public static readonly Font Subheading = new("Segoe UI Semibold", 13f);
    public static readonly Font Heading = new("Segoe UI Semibold", 20f);
    public static readonly Font Big = new("Segoe UI Semibold", 26f);
}

/// <summary>Factory and helper methods so every screen looks and behaves the same way.</summary>
public static class Ui
{
    private static float? _scale;

    /// <summary>Scales a pixel value to the current screen DPI so layouts look right on any display.</summary>
    public static int S(int px)
    {
        if (_scale is null)
        {
            using Graphics g = Graphics.FromHwnd(IntPtr.Zero);
            _scale = g.DpiX / 96f;
        }
        return (int)Math.Round(px * _scale.Value);
    }

    public static Padding Pad(int all) => new(S(all));
    public static Padding Pad(int left, int top, int right, int bottom) => new(S(left), S(top), S(right), S(bottom));

    // ------------------------------------------------------------ basic controls

    public static Label CreateLabel(string text, Font? font = null, Color? color = null) => new()
    {
        Text = text,
        AutoSize = true,
        Font = font ?? Theme.Body,
        ForeColor = color ?? Theme.TextDark,
        BackColor = Color.Transparent,
        Margin = Padding.Empty
    };

    public static Label CreateFeedbackLabel() => new()
    {
        AutoSize = true,
        MaximumSize = new Size(S(340), 0),
        Font = Theme.Bold,
        Visible = false,
        BackColor = Color.Transparent,
        Margin = new Padding(0, 0, 0, S(10))
    };

    public static TextBox CreateTextBox(string placeholder = "", int multilineHeight = 0)
    {
        var box = new TextBox
        {
            Font = Theme.Input,
            BorderStyle = BorderStyle.FixedSingle,
            PlaceholderText = placeholder,
            Margin = Padding.Empty
        };
        if (multilineHeight > 0)
        {
            box.Multiline = true;
            box.AcceptsReturn = true;
            box.ScrollBars = ScrollBars.Vertical;
            box.Height = S(multilineHeight);
            box.MinimumSize = new Size(0, S(multilineHeight));
        }
        return box;
    }

    public static ComboBox CreateCombo(IEnumerable<string> items)
    {
        var combo = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            FlatStyle = FlatStyle.Flat,
            Font = Theme.Input,
            BackColor = Color.White,
            Margin = Padding.Empty
        };
        foreach (string item in items) combo.Items.Add(item);
        if (combo.Items.Count > 0) combo.SelectedIndex = 0;
        return combo;
    }

    public static Button CreateButton(string text, ButtonKind kind = ButtonKind.Primary, int width = 130, int height = 40)
    {
        Color back, hover, fore;
        switch (kind)
        {
            case ButtonKind.Danger:
                back = Theme.Danger; hover = Color.FromArgb(185, 28, 28); fore = Color.White; break;
            case ButtonKind.Secondary:
                back = Color.White; hover = Color.FromArgb(241, 245, 249); fore = Theme.TextDark; break;
            default:
                back = Theme.Primary; hover = Theme.PrimaryDark; fore = Color.White; break;
        }

        var button = new Button
        {
            Text = text,
            Size = new Size(S(width), S(height)),
            FlatStyle = FlatStyle.Flat,
            BackColor = back,
            ForeColor = fore,
            Font = Theme.Bold,
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false,
            Margin = new Padding(0, 0, S(8), S(8))
        };
        button.FlatAppearance.BorderSize = kind == ButtonKind.Secondary ? 1 : 0;
        button.FlatAppearance.BorderColor = Theme.Border;
        button.FlatAppearance.MouseOverBackColor = hover;
        button.FlatAppearance.MouseDownBackColor = hover;

        // Clear "disabled" look so people know a button is not available.
        button.EnabledChanged += (_, _) =>
        {
            button.BackColor = button.Enabled ? back : Color.FromArgb(226, 232, 240);
            button.ForeColor = button.Enabled ? fore : Color.FromArgb(148, 163, 184);
            button.Cursor = button.Enabled ? Cursors.Hand : Cursors.Default;
        };
        return button;
    }

    // ------------------------------------------------------------------ layout

    public static void ApplyCardStyle(Control control)
    {
        control.BackColor = Theme.Card;
        control.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.Border);
            e.Graphics.DrawRectangle(pen, 0, 0, control.Width - 1, control.Height - 1);
        };
        control.Resize += (_, _) => control.Invalidate();
    }

    public static Panel CreateCard()
    {
        var panel = new Panel { Padding = Pad(20), Margin = Padding.Empty };
        ApplyCardStyle(panel);
        return panel;
    }

    /// <summary>A vertical stack: each row is as tall as its content, in the order added.</summary>
    public static TableLayoutPanel CreateStack()
    {
        var table = new TableLayoutPanel
        {
            ColumnCount = 1,
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = Padding.Empty
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        return table;
    }

    public static void AddRow(TableLayoutPanel stack, Control control)
    {
        int row = stack.RowStyles.Count;
        stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        stack.RowCount = row + 1;
        if (control.Dock == DockStyle.None) control.Dock = DockStyle.Fill;
        stack.Controls.Add(control, 0, row);
    }

    /// <summary>A caption above an input control.</summary>
    public static Control Field(string caption, Control input)
    {
        var table = new TableLayoutPanel
        {
            ColumnCount = 1,
            RowCount = 2,
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = new Padding(0, 0, 0, S(12))
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        Label label = CreateLabel(caption, Theme.Bold, Theme.TextDark);
        label.Margin = new Padding(0, 0, 0, S(4));
        input.Dock = DockStyle.Fill;
        table.Controls.Add(label, 0, 0);
        table.Controls.Add(input, 0, 1);
        return table;
    }

    public static FlowLayoutPanel CreateButtonRow(params Control[] buttons)
    {
        var flow = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            FlowDirection = FlowDirection.LeftToRight,
            Margin = new Padding(0, S(6), 0, 0)
        };
        flow.Controls.AddRange(buttons);
        return flow;
    }

    /// <summary>A white card with a heading and a body control (used for the dashboard tables).</summary>
    public static Panel CreateSection(string title, Control body)
    {
        Panel card = CreateCard();
        card.Dock = DockStyle.Fill;

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        Label heading = CreateLabel(title, Theme.Subheading);
        heading.Margin = new Padding(0, 0, 0, S(12));
        body.Dock = DockStyle.Fill;
        layout.Controls.Add(heading, 0, 0);
        layout.Controls.Add(body, 0, 1);
        card.Controls.Add(layout);
        return card;
    }

    // -------------------------------------------------------------------- grids

    public static DataGridView CreateGrid(string emptyText)
    {
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            AutoGenerateColumns = true,
            BackgroundColor = Theme.Card,
            BorderStyle = BorderStyle.None,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            GridColor = Theme.Border,
            EnableHeadersVisualStyles = false,
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            ColumnHeadersHeight = S(40),
            RowHeadersVisible = false,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            ReadOnly = true,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            Font = Theme.Body
        };
        grid.RowTemplate.Height = S(38);

        grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Theme.TextMuted;
        grid.ColumnHeadersDefaultCellStyle.Font = Theme.Bold;
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(248, 250, 252);
        grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Theme.TextMuted;
        grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(S(8), 0, S(8), 0);

        grid.DefaultCellStyle.BackColor = Theme.Card;
        grid.DefaultCellStyle.ForeColor = Theme.TextDark;
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(255, 237, 213);
        grid.DefaultCellStyle.SelectionForeColor = Theme.TextDark;
        grid.DefaultCellStyle.Padding = new Padding(S(8), 0, S(8), 0);

        // Empty state: a friendly message shown over the grid when there are no rows.
        var empty = new Label
        {
            Text = emptyText,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Theme.TextMuted,
            BackColor = Theme.Card,
            Font = Theme.Body,
            Visible = false
        };
        grid.Controls.Add(empty);
        grid.Tag = empty;
        return grid;
    }

    /// <summary>Binds a table to the grid and shows the empty-state message when there are no rows.</summary>
    public static void SetData(DataGridView grid, DataTable table)
    {
        grid.DataSource = table.DefaultView;
        grid.ClearSelection();
        if (grid.Tag is Label empty)
        {
            empty.Visible = table.DefaultView.Count == 0;
            if (empty.Visible) empty.BringToFront();
        }
    }

    public static void HideColumn(DataGridView grid, string name)
    {
        if (grid.Columns.Contains(name)) grid.Columns[name].Visible = false;
    }

    public static void ConfigureColumn(DataGridView grid, string name, string header, float weight)
    {
        if (!grid.Columns.Contains(name)) return;
        DataGridViewColumn column = grid.Columns[name];
        column.HeaderText = header;
        column.FillWeight = weight;
    }

    public static Color StatusColor(string status) => status switch
    {
        "Working" or "Fixed" => Theme.Success,
        "Under Repair" or "In Progress" => Theme.Warning,
        "Out of Order" or "Reported" => Theme.Danger,
        _ => Theme.TextDark
    };

    /// <summary>Colors the text of a status column (green / amber / red).</summary>
    public static void ColorizeStatus(DataGridView grid, string columnName)
    {
        grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.Value is not string value) return;
            if (grid.Columns[e.ColumnIndex].Name != columnName) return;
            Color color = StatusColor(value);
            e.CellStyle.ForeColor = color;
            e.CellStyle.SelectionForeColor = color;
            e.CellStyle.Font = Theme.Bold;
        };
    }

    // ----------------------------------------------------------------- feedback

    public static void ShowFeedback(Label label, string message, bool success)
    {
        label.ForeColor = success ? Theme.Success : Theme.Danger;
        label.Text = (success ? "\u2713  " : "\u2715  ") + message;
        label.Visible = true;
    }

    public static void ClearFeedback(Label label)
    {
        label.Text = string.Empty;
        label.Visible = false;
    }

    public static bool Confirm(string message, string title = "Please confirm") =>
        MessageBox.Show(message, title, MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                        MessageBoxDefaultButton.Button2) == DialogResult.Yes;

    public static void ShowInfo(string message, string title = "GymFix") =>
        MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Information);

    public static void ShowError(string message, Exception? ex = null) =>
        MessageBox.Show(ex is null ? message : $"{message}\n\n{ex.Message}", "GymFix",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);

    /// <summary>Shows the wait cursor while an action runs (simple loading state).</summary>
    public static void RunBusy(Control owner, Action action)
    {
        owner.UseWaitCursor = true;
        try { action(); }
        finally { owner.UseWaitCursor = false; }
    }
}
