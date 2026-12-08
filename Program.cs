using System.Data;
using Microsoft.Data.SqlClient;

namespace OzonMonitor;

internal sealed class MainForm : Form
{
    private static readonly Color Canvas = ColorTranslator.FromHtml("#F3F6FB");
    private static readonly Color Slate = ColorTranslator.FromHtml("#1B2B45");
    private static readonly Color Accent = ColorTranslator.FromHtml("#2855C9");
    private static readonly Color PaleBlue = ColorTranslator.FromHtml("#E7EEFF");
    private static readonly Color Border = ColorTranslator.FromHtml("#CBD6E8");
    private static readonly Color LowStock = ColorTranslator.FromHtml("#FBE1E5");
    private static readonly Color Ink = ColorTranslator.FromHtml("#182944");
    private static readonly Color Muted = ColorTranslator.FromHtml("#526581");

    private readonly PracticeData data;
    private readonly Label status = LabelFor("Загрузка каталога…");
    private readonly DataGridView catalog = Grid();
    private readonly List<Image> catalogImages = [];

    public MainForm(PracticeData data, string company, Account account)
    {
        this.data = data;
        Text = $"{company} — Мониторинг продаж и фиксация товаров Ozon";
        Size = new Size(1160, 750);
        MinimumSize = new Size(970, 580);
        StartPosition = FormStartPosition.CenterScreen;
        SetStyle(this);
        var shell = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 190));
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(shell);
        shell.Controls.Add(BuildSidebar(account), 0, 0);
        shell.Controls.Add(BuildCatalog(company), 1, 0);

        Shown += (_, _) => Run(RefreshCatalog);
        catalog.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0)
                Run(ShowProduct);
        };
        FormClosed += (_, _) =>
        {
            catalogImages.ForEach(image => image.Dispose());
        };
    }

    private TableLayoutPanel BuildSidebar(Account account)
    {
        var sidebar = CreateLayout(4);
        sidebar.RowStyles[2] = new RowStyle(SizeType.Percent, 100);
        sidebar.BackColor = Slate;
        sidebar.Margin = new Padding(0);
        sidebar.Padding = new Padding(16, 20, 16, 16);

        var brand = LabelFor("Ozon");
        brand.ForeColor = Color.White;
        brand.Font = new Font("Segoe UI", 26, FontStyle.Bold);
        brand.Margin = new Padding(0);
        sidebar.Controls.Add(brand, 0, 0);

        var subtitle = LabelFor("Учёт продавца");
        subtitle.ForeColor = Color.LightSteelBlue;
        subtitle.Margin = new Padding(2, 2, 0, 24);
        sidebar.Controls.Add(subtitle, 0, 1);
        var identity = LabelFor($"{account.FullName}\n{account.Role}");
        identity.ForeColor = Color.LightSteelBlue;
        identity.MaximumSize = new Size(144, 0);
        sidebar.Controls.Add(identity, 0, 3);
        return sidebar;
    }

    private TableLayoutPanel BuildCatalog(string company)
    {
        var content = CreateLayout(3);
        content.RowStyles[1] = new RowStyle(SizeType.Percent, 100);
        content.Margin = new Padding(0);
        content.Padding = new Padding(23, 16, 23, 13);
        var header = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown, Margin = new Padding(0, 0, 0, 11) };
        var title = LabelFor("Каталог товаров");
        title.Font = new Font("Segoe UI", 22, FontStyle.Bold);
        title.Margin = new Padding(0);
        var subtitle = LabelFor(company);
        subtitle.ForeColor = Muted;
        subtitle.Margin = new Padding(0, 3, 0, 0);
        header.Controls.AddRange([title, subtitle]);
        content.Controls.Add(header, 0, 0);
        content.Controls.Add(catalog, 0, 1);
        var footer = new TableLayoutPanel { ColumnCount = 4, RowCount = 1, AutoSize = true, Dock = DockStyle.Fill };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.Controls.Add(status, 0, 0);
        var legend = LabelFor("Розовые строки — до 3 шт.");
        legend.ForeColor = Muted;
        footer.Controls.Add(legend, 1, 0);
        footer.Controls.Add(MakeButton("Обновить", RefreshCatalog), 2, 0);
        footer.Controls.Add(MakeButton("Открыть карточку", ShowProduct, true), 3, 0);
        content.Controls.Add(footer, 0, 2);
        return content;
    }

    private void RefreshCatalog()
    {
        var table = data.Catalog();
        var oldImages = catalogImages.ToArray();
        catalogImages.Clear();
        table.Columns.Add("Фото", typeof(Image)).SetOrdinal(1);
        foreach (DataRow row in table.Rows)
        {
            var image = DecodePicture(row["Изображение"], 90, 45);
            row["Фото"] = image;
            catalogImages.Add(image);
        }
        Bind(catalog, table, "Id", "Изображение", "Остаток", "Описание", "Подкатегория");
        foreach (DataGridViewRow row in catalog.Rows)
        {
            row.Height = 52;
            if (row.DataBoundItem is DataRowView view && view.Row.Field<long>("Остаток") <= 3)
                row.DefaultCellStyle.BackColor = LowStock;
        }
        if (catalog.Columns["Фото"] is DataGridViewImageColumn photos)
        {
            photos.ImageLayout = DataGridViewImageCellLayout.Zoom;
            photos.FillWeight = 53;
        }
        if (catalog.Columns["Модель"] is { } model)
            model.FillWeight = 143;
        if (catalog.Columns["Наличие"] is { } availability)
            availability.FillWeight = 60;
        foreach (var old in oldImages)
            old.Dispose();
        if (table.Rows.Count > 0)
            catalog.Rows[0].Selected = true;
        status.Text = table.Rows.Count == 0 ? "Совпадений нет" : $"Моделей в каталоге: {table.Rows.Count}";
    }

    private void ShowProduct()
    {
        if (catalog.SelectedRows.Count == 0 || catalog.SelectedRows[0].DataBoundItem is not DataRowView selected)
        {
            MessageBox.Show(this, "Выберите товар в каталоге.", "Карточка товара");
            return;
        }

        var row = selected.Row;
        var variants = data.Variants(row.Field<int>("Id"));
        using var dialog = new Form { Text = "Карточка товара", Size = new Size(760, 470),
            MinimumSize = new Size(650, 400), StartPosition = FormStartPosition.CenterParent,
            MinimizeBox = false, ShowInTaskbar = false };
        SetStyle(dialog);
        using var preview = DecodePicture(row["Изображение"], 150, 88);
        var layout = CreateLayout(3);
        layout.RowStyles[1] = new RowStyle(SizeType.Percent, 100);
        var summary = Row();
        summary.Controls.Add(new PictureBox { Image = preview, Width = 150, Height = 88,
            SizeMode = PictureBoxSizeMode.Zoom, Margin = new Padding(0, 0, 12, 0) });
        var details = LabelFor($"{row["Модель"]}\n{row["Категория"]} / {row["Подкатегория"]}\n"
            + $"{row["Материал"]}, {row.Field<decimal>("Цена, руб."):N2} руб.\n{row["Описание"]}");
        details.MaximumSize = new Size(480, 0);
        summary.Controls.Add(details);
        layout.Controls.Add(summary, 0, 0);
        var table = Grid();
        Bind(table, variants, "Id");
        layout.Controls.Add(table, 0, 1);
        var close = MakeButton("Закрыть", dialog.Close);
        close.Anchor = AnchorStyles.Right;
        dialog.CancelButton = close;
        layout.Controls.Add(close, 0, 2);
        dialog.Controls.Add(layout);
        dialog.ShowDialog(this);
    }

    private Button MakeButton(string title, Action action, bool primary = false)
    {
        var button = new Button { Text = title, AutoSize = true, MinimumSize = new Size(85, 36),
            Padding = new Padding(7, 0, 7, 0), FlatStyle = FlatStyle.Flat,
            BackColor = primary ? Accent : Color.White, ForeColor = primary ? Color.White : Ink };
        button.FlatAppearance.BorderColor = primary ? Accent : Border;
        button.Click += (_, _) => Run(action);
        return button;
    }

    private void Run(Action operation)
    {
        try
        {
            operation();
        }
        catch (SqlException)
        {
            status.Text = "Каталог недоступен. Проверьте LocalDB и настройки подключения.";
        }
    }

    private static void Bind(DataGridView grid, DataTable data, params string[] hidden)
    {
        grid.DataSource = null;
        grid.Columns.Clear();
        grid.Tag = hidden;
        grid.DataSource = data;
        ConfigureColumns(grid);
    }

    private static void ConfigureColumns(DataGridView grid)
    {
        var hidden = (string[]?)grid.Tag ?? [];
        foreach (DataGridViewColumn column in grid.Columns)
        {
            column.Visible = !hidden.Contains(column.Name);
            column.SortMode = DataGridViewColumnSortMode.NotSortable;
            if (column.ValueType == typeof(decimal))
                column.DefaultCellStyle.Format = "N2";
            if (column.ValueType == typeof(DateTime))
                column.DefaultCellStyle.Format = column.Name == "Дата" ? "dd.MM.yyyy" : "dd.MM.yyyy HH:mm";
        }
    }

    private static TableLayoutPanel CreateLayout(int rows)
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = rows, ColumnCount = 1, Padding = new Padding(16) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (var index = 0; index < rows; index++)
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        return layout;
    }

    private static FlowLayoutPanel Row() =>
        new() { AutoSize = true, Dock = DockStyle.Fill, WrapContents = false, Margin = new Padding(0, 4, 0, 4) };

    private static Label LabelFor(string value) =>
        new() { Text = value, AutoSize = true, ForeColor = Ink, Margin = new Padding(3, 8, 8, 4) };

    private static DataGridView Grid()
    {
        var grid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, BackgroundColor = Color.White,
            AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false,
            BorderStyle = BorderStyle.FixedSingle, GridColor = Border,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
            EnableHeadersVisualStyles = false, ColumnHeadersHeight = 38,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing };
        grid.ColumnHeadersDefaultCellStyle.BackColor = PaleBlue;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Ink;
        grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(5, 0, 3, 0);
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(249, 251, 255);
        grid.DefaultCellStyle.ForeColor = Ink;
        grid.DefaultCellStyle.Padding = new Padding(5, 0, 3, 0);
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(47, 81, 155);
        grid.RowTemplate.Height = 31;
        grid.DataBindingComplete += (_, _) => ConfigureColumns(grid);
        return grid;
    }

    private static void SetStyle(Form form)
    {
        form.Font = new Font("Segoe UI", 10);
        form.BackColor = Canvas;
        form.ForeColor = Ink;
    }

    private static Image DecodePicture(object data, int width, int height)
    {
        if (data is byte[] bytes && bytes.Length > 0)
        {
            try
            {
                using var stream = new MemoryStream(bytes);
                using var original = Image.FromStream(stream);
                return new Bitmap(original);
            }
            catch (ArgumentException) { }
        }
        return Placeholder(width, height);
    }

    private static Bitmap Placeholder(int width, int height)
    {
        var image = new Bitmap(width, height);
        using var graphics = Graphics.FromImage(image);
        graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        graphics.Clear(PaleBlue);
        using var pen = new Pen(Ink);
        var size = Math.Min(width, height) * 0.47f;
        var left = (width - size) / 2;
        var top = (height - size) / 2;
        graphics.DrawRectangle(pen, left, top, size, size);
        graphics.DrawLine(pen, left, top + size / 3, left + size, top + size / 3);
        graphics.DrawLine(pen, left + size / 2, top, left + size / 2, top + size / 3);
        return image;
    }
}
