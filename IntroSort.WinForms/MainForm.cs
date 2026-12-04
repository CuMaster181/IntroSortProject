using System.Data;
using System.Globalization;
using IntroSortProject.Core;

namespace IntroSortProject.WinForms;

public sealed class MainForm : Form
{
    private const int MaxDisplayItems = 5000;

    // ----- Pestaña 1: Ordenamiento interactivo -----
    private readonly ComboBox _cboType = MakeCombo("int", "double", "char", "string");
    private readonly ComboBox _cboOrder = MakeCombo("Ascendente", "Descendente");
    private readonly ComboBox _cboScenario = MakeCombo("Aleatorio", "Ordenado", "Invertido", "Casi ordenado", "Pocos únicos");
    private readonly NumericUpDown _numSize = new() { Minimum = 1, Maximum = 1_000_000, Value = 50, Width = 90, ThousandsSeparator = true };
    private readonly Button _btnGenerate = new() { Text = "Generar datos", AutoSize = true };
    private readonly Button _btnSort = new() { Text = "Ordenar (IntroSort)", AutoSize = true };
    private readonly TextBox _txtManual = new() { Dock = DockStyle.Fill };
    private readonly Button _btnLoadManual = new() { Text = "Cargar manual", AutoSize = true };
    private readonly TextBox _txtOriginal = MakeOutputBox();
    private readonly TextBox _txtSorted = MakeOutputBox();
    private readonly Label _lblMetrics = new() { Dock = DockStyle.Fill, AutoSize = false, Font = new Font("Consolas", 10f), TextAlign = ContentAlignment.MiddleLeft };

    private Array? _original;

    // ----- Pestaña 2: Benchmark -----
    private readonly ComboBox _cboBenchType = MakeCombo("int", "double", "char", "string");
    private readonly ComboBox _cboBenchOrder = MakeCombo("Ascendente", "Descendente");
    private readonly TextBox _txtSizes = new() { Text = "100, 1000, 10000, 50000, 100000", Width = 260 };
    private readonly NumericUpDown _numRuns = new() { Minimum = 1, Maximum = 20, Value = 3, Width = 50 };
    private readonly Button _btnRunBench = new() { Text = "Ejecutar benchmark", AutoSize = true };
    private readonly Button _btnCancelBench = new() { Text = "Cancelar", AutoSize = true, Enabled = false };
    private readonly ProgressBar _progress = new() { Dock = DockStyle.Fill, Style = ProgressBarStyle.Continuous };
    private readonly DataGridView _grid = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells,
        RowHeadersVisible = false,
        BackgroundColor = SystemColors.Window
    };
    private readonly Label _lblBenchInfo = new() { Dock = DockStyle.Fill, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft };
    private readonly DataTable _table = new();
    private CancellationTokenSource? _cts;

    public MainForm()
    {
        Text = "IntroSort — Ordenamiento y Benchmark (C# .NET 10)";
        MinimumSize = new Size(1000, 640);
        Size = new Size(1150, 720);
        StartPosition = FormStartPosition.CenterScreen;

        var tabs = new TabControl { Dock = DockStyle.Fill };
        var tabSort = new TabPage("Ordenamiento interactivo");
        var tabBench = new TabPage("Benchmark");
        tabs.TabPages.Add(tabSort);
        tabs.TabPages.Add(tabBench);
        tabs.TabPages.Add(new VisualizerTab());
        Controls.Add(tabs);

        BuildSortTab(tabSort);
        BuildBenchTab(tabBench);
        SetupTable();

        _btnGenerate.Click += (_, _) => GenerateData();
        _btnSort.Click += (_, _) => SortData();
        _btnLoadManual.Click += (_, _) => LoadManual();
        _cboType.SelectedIndexChanged += (_, _) => { _original = null; _txtOriginal.Clear(); _txtSorted.Clear(); _lblMetrics.Text = ""; };
        _btnRunBench.Click += async (_, _) => await RunBenchmarkAsync();
        _btnCancelBench.Click += (_, _) => _cts?.Cancel();

        GenerateData();
    }

    // =====================================================================
    // Construcción de la interfaz
    // =====================================================================

    private void BuildSortTab(TabPage page)
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(8) };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));

        var top = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
        top.Controls.AddRange(new Control[]
        {
            MakeLabel("Tipo:"), _cboType,
            MakeLabel("Orden:"), _cboOrder,
            MakeLabel("Tamaño:"), _numSize,
            MakeLabel("Escenario:"), _cboScenario,
            _btnGenerate, _btnSort
        });

        var manual = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 3, RowCount = 1 };
        manual.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        manual.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        manual.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        manual.Controls.Add(MakeLabel("Datos manuales (separados por coma, espacio o salto de línea):"), 0, 0);
        manual.Controls.Add(_txtManual, 1, 0);
        manual.Controls.Add(_btnLoadManual, 2, 0);

        var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical };
        var gbOriginal = new GroupBox { Text = "Lista original", Dock = DockStyle.Fill };
        var gbSorted = new GroupBox { Text = "Lista ordenada", Dock = DockStyle.Fill };
        gbOriginal.Controls.Add(_txtOriginal);
        gbSorted.Controls.Add(_txtSorted);
        split.Panel1.Controls.Add(gbOriginal);
        split.Panel2.Controls.Add(gbSorted);
        Shown += (_, _) => split.SplitterDistance = split.Width / 2;

        layout.Controls.Add(top, 0, 0);
        layout.Controls.Add(manual, 0, 1);
        layout.Controls.Add(split, 0, 2);
        layout.Controls.Add(_lblMetrics, 0, 3);
        page.Controls.Add(layout);
    }

    private void BuildBenchTab(TabPage page)
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(8) };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));

        var top = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
        top.Controls.AddRange(new Control[]
        {
            MakeLabel("Tipo:"), _cboBenchType,
            MakeLabel("Orden:"), _cboBenchOrder,
            MakeLabel("Tamaños:"), _txtSizes,
            MakeLabel("Repeticiones:"), _numRuns,
            _btnRunBench, _btnCancelBench
        });

        layout.Controls.Add(top, 0, 0);
        layout.Controls.Add(_progress, 0, 1);
        layout.Controls.Add(_grid, 0, 2);
        layout.Controls.Add(_lblBenchInfo, 0, 3);
        page.Controls.Add(layout);

        _lblBenchInfo.Text = "Escenarios: Aleatorio, Ordenado, Invertido, Casi ordenado y Pocos únicos. " +
                             "Array.Sort se usa solo como referencia de tiempo. Si cmp/(n·lg n) es casi constante → O(n log n).";
    }

    private void SetupTable()
    {
        _table.Columns.Add("Escenario", typeof(string));
        _table.Columns.Add("N", typeof(int));
        _table.Columns.Add("Tiempo (ms)", typeof(string));
        _table.Columns.Add("Ticks", typeof(long));
        _table.Columns.Add("Comparaciones", typeof(long));
        _table.Columns.Add("Intercambios", typeof(long));
        _table.Columns.Add("cmp/(n·lg n)", typeof(string));
        _table.Columns.Add("HeapSort", typeof(int));
        _table.Columns.Add("Array.Sort ref (ms)", typeof(string));
        _table.Columns.Add("Correcto", typeof(string));
        _grid.DataSource = _table;
    }

    // =====================================================================
    // Pestaña 1: lógica
    // =====================================================================

    private SortDirection Direction => _cboOrder.SelectedIndex == 1 ? SortDirection.Descending : SortDirection.Ascending;

    private void GenerateData()
    {
        int n = (int)_numSize.Value;
        var scenario = (DataScenario)_cboScenario.SelectedIndex;

        _original = _cboType.Text switch
        {
            "int" => DataGenerator.Generate<int>(n, scenario, Environment.TickCount),
            "double" => DataGenerator.Generate<double>(n, scenario, Environment.TickCount),
            "char" => DataGenerator.Generate<char>(n, scenario, Environment.TickCount),
            _ => DataGenerator.Generate<string>(n, scenario, Environment.TickCount)
        };

        ShowOriginal();
    }

    private void SortData()
    {
        if (_original is null || _original.Length == 0)
        {
            MessageBox.Show("Primero genera o carga datos.", "Sin datos", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        SortMetrics m;
        Array sorted;
        switch (_cboType.Text)
        {
            case "int": m = SortTyped<int>(out sorted); break;
            case "double": m = SortTyped<double>(out sorted); break;
            case "char": m = SortTyped<char>(out sorted); break;
            default: m = SortTyped<string>(out sorted); break;
        }

        _txtSorted.Text = Format(sorted);
        _lblMetrics.Text =
            $"N = {_original.Length:N0}   |   Comparaciones: {m.Comparisons:N0}   |   Intercambios/movimientos: {m.Swaps:N0}   |   " +
            $"Tiempo: {m.ElapsedMs:F4} ms ({m.ElapsedTicks:N0} ticks)   |   Fallback a HeapSort: {m.HeapSortFallbacks}";
    }

    private SortMetrics SortTyped<T>(out Array sorted)
    {
        var copy = (T[])((T[])_original!).Clone();
        var metrics = IntroSort.Sort(copy, Direction);
        sorted = copy;
        return metrics;
    }

    private void LoadManual()
    {
        string[] tokens = _txtManual.Text.Split(new[] { ',', ';', ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length == 0)
        {
            MessageBox.Show("Escribe al menos un valor.", "Sin datos", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            _original = _cboType.Text switch
            {
                "int" => tokens.Select(t => int.Parse(t, CultureInfo.InvariantCulture)).ToArray(),
                "double" => tokens.Select(t => double.Parse(t, CultureInfo.InvariantCulture)).ToArray(),
                "char" => tokens.SelectMany(t => t.ToCharArray()).ToArray(),
                _ => tokens
            };
            _numSize.Value = Math.Min(_numSize.Maximum, _original.Length);
            ShowOriginal();
        }
        catch (FormatException)
        {
            MessageBox.Show($"Hay valores que no son válidos para el tipo '{_cboType.Text}'.", "Formato inválido",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (OverflowException)
        {
            MessageBox.Show("Hay valores fuera del rango permitido para el tipo seleccionado.", "Desbordamiento",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ShowOriginal()
    {
        _txtOriginal.Text = Format(_original!);
        _txtSorted.Clear();
        _lblMetrics.Text = "";
    }

    private static string Format(Array a)
    {
        var items = a.Cast<object>().Take(MaxDisplayItems)
                     .Select(x => Convert.ToString(x, CultureInfo.InvariantCulture));
        string text = string.Join(", ", items);
        if (a.Length > MaxDisplayItems)
            text += $"{Environment.NewLine}… (+{a.Length - MaxDisplayItems:N0} elementos más)";
        return text;
    }

    // =====================================================================
    // Pestaña 2: benchmark
    // =====================================================================

    private async Task RunBenchmarkAsync()
    {
        int[] sizes;
        try
        {
            sizes = _txtSizes.Text
                .Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => int.Parse(s, CultureInfo.InvariantCulture))
                .Where(n => n > 0)
                .ToArray();
            if (sizes.Length == 0) throw new FormatException();
        }
        catch
        {
            MessageBox.Show("Tamaños inválidos. Ejemplo: 100, 1000, 10000, 50000, 100000", "Error",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var scenarios = Enum.GetValues<DataScenario>();
        var direction = _cboBenchOrder.SelectedIndex == 1 ? SortDirection.Descending : SortDirection.Ascending;
        string type = _cboBenchType.Text;
        int runs = (int)_numRuns.Value;

        _table.Rows.Clear();
        _progress.Maximum = sizes.Length * scenarios.Length;
        _progress.Value = 0;
        _btnRunBench.Enabled = false;
        _btnCancelBench.Enabled = true;
        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        // Progress<T> se crea en el hilo de UI → el callback corre en el hilo de UI
        var progress = new Progress<BenchmarkRow>(AddRow);

        try
        {
            await Task.Run(() =>
            {
                switch (type)
                {
                    case "int": BenchmarkRunner.Run<int>(sizes, scenarios, direction, runs, 42, progress, token); break;
                    case "double": BenchmarkRunner.Run<double>(sizes, scenarios, direction, runs, 42, progress, token); break;
                    case "char": BenchmarkRunner.Run<char>(sizes, scenarios, direction, runs, 42, progress, token); break;
                    default: BenchmarkRunner.Run<string>(sizes, scenarios, direction, runs, 42, progress, token); break;
                }
            }, token);
        }
        catch (OperationCanceledException)
        {
            // cancelado por el usuario
        }
        finally
        {
            _btnRunBench.Enabled = true;
            _btnCancelBench.Enabled = false;
            _cts?.Dispose();
            _cts = null;
        }
    }

    private void AddRow(BenchmarkRow r)
    {
        _table.Rows.Add(
            r.Scenario.ToSpanish(), r.N, r.Ms.ToString("F3"), r.Ticks, r.Comparisons, r.Swaps,
            r.ComparisonsPerNLogN.ToString("F2"), r.HeapFallbacks, r.ReferenceMs.ToString("F3"),
            r.Correct ? "✔" : "✘");

        if (_progress.Value < _progress.Maximum) _progress.Value++;
    }

    // =====================================================================
    // Helpers de UI
    // =====================================================================

    private static ComboBox MakeCombo(params string[] items)
    {
        var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 };
        c.Items.AddRange(items);
        c.SelectedIndex = 0;
        return c;
    }

    private static TextBox MakeOutputBox() => new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Vertical,
        Font = new Font("Consolas", 10f),
        BackColor = SystemColors.Window
    };

    private static Label MakeLabel(string text) => new()
    {
        Text = text,
        AutoSize = true,
        Anchor = AnchorStyles.Left,
        Margin = new Padding(8, 8, 2, 0)
    };
}
