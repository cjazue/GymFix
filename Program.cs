using GymFix.Data;
using GymFix.Forms;

namespace GymFix;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        try
        {
            DatabaseManager.Instance.Initialize();
        }
        catch (Exception ex)
        {
            MessageBox.Show("GymFix could not open its database.\n\n" + ex.Message, "GymFix",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        // Login -> main window -> (log out) -> login again, until the window is closed.
        while (true)
        {
            using var login = new LoginForm();
            if (login.ShowDialog() != DialogResult.OK || login.CurrentUser is null) break;

            using var main = new MainForm(login.CurrentUser);
            if (main.ShowDialog() != DialogResult.Retry) break;
        }
    }
}
