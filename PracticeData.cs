using Microsoft.Data.SqlClient;

namespace OzonMonitor;

internal sealed class LoginForm : Form
{
    private readonly TextBox login = new() { Dock = DockStyle.Fill, MaxLength = 40 };
    private readonly Label status = new() { AutoSize = true, ForeColor = Color.Maroon,
        MaximumSize = new Size(365, 0), Margin = new Padding(0, 8, 0, 4) };

    public Account? Account { get; private set; }

    public LoginForm(PracticeData data)
    {
        Text = "Вход в учёт товаров Ozon";
        ClientSize = new Size(420, 270);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterScreen;
        MaximizeBox = false;
        MinimizeBox = false;
        Font = new Font("Segoe UI", 10);
        BackColor = ColorTranslator.FromHtml("#F3F6FB");

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5,
            Padding = new Padding(20, 15, 20, 13) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (var index = 0; index < 4; index++)
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var title = new Label { Text = "Вход", AutoSize = true, ForeColor = ColorTranslator.FromHtml("#182944"),
            Font = new Font("Segoe UI", 22, FontStyle.Bold), Margin = new Padding(0, 0, 0, 10) };
        var label = new Label { Text = "Демонстрационный логин", AutoSize = true, Margin = new Padding(0, 0, 0, 5) };
        login.AccessibleName = label.Text;
        login.Margin = new Padding(0);
        layout.Controls.Add(title, 0, 0);
        layout.Controls.Add(label, 0, 1);
        layout.Controls.Add(login, 0, 2);
        layout.Controls.Add(status, 0, 3);

        var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false, Height = 42, Margin = new Padding(0) };
        var enter = new Button { Text = "Войти", Size = new Size(105, 36), BackColor = ColorTranslator.FromHtml("#2855C9"),
            ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        var cancel = new Button { Text = "Закрыть", Size = new Size(105, 36), DialogResult = DialogResult.Cancel };
        enter.Click += (_, _) => TrySignIn(data);
        login.TextChanged += (_, _) => status.Text = "";
        actions.Controls.AddRange([enter, cancel]);
        layout.Controls.Add(actions, 0, 4);
        Controls.Add(layout);
        AcceptButton = enter;
        CancelButton = cancel;
        ActiveControl = login;
    }

    private void TrySignIn(PracticeData data)
    {
        if (string.IsNullOrWhiteSpace(login.Text))
        {
            status.Text = "Введите логин.";
            login.Focus();
            return;
        }

        try
        {
            Account = data.SignIn(login.Text.Trim());
            if (Account is null)
            {
                status.Text = "Логин не найден.";
                login.SelectAll();
                login.Focus();
                return;
            }

            DialogResult = DialogResult.OK;
        }
        catch (SqlException)
        {
            status.Text = "База данных недоступна. Проверьте подключение к SQL Server.";
        }
    }
}
