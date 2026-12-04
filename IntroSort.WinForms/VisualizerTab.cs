using IntroSortProject.Core;

namespace IntroSortProject.WinForms;

/// <summary>
/// Pestaña de animación: graba los pasos del IntroSort propio y los reproduce poco a poco.
/// </summary>
internal sealed class VisualizerTab : TabPage
{
    private readonly BarsPanel _panel = new() { Dock = DockStyle.Fill };

    private readonly NumericUpDown _numSize = new() { Minimum = 8, Maximum = 200, Value = 40, Width = 60 };
    private readonly ComboBox _cboScenario = MakeCombo("Aleatorio", "Ordenado", "Invertido", "Casi ordenado", "Pocos únicos");
    private readonly ComboBox _cboOrder = MakeCombo("Ascendente", "Descendente");
    private readonly Button _btnGenerate = new() { Text = "Generar nuevo", AutoSize = true };
    private readonly Button _btnPlay = new() { Text = "▶ Iniciar", AutoSize = true };
    private readonly Button _btnStep = new() { Text = "Paso ▸", AutoSize = true };
    private readonly Button _btnReset = new() { Text = "Reiniciar", AutoSize = true };
    private readonly TrackBar _trackSpeed = new() { Minimum = 1, Maximum = 10, Value = 4, TickStyle = TickStyle.None, Width = 150, AutoSize = false, Height = 28 };

    private readonly Label _lblPhase = new()
    {
        Dock = DockStyle.Fill,
        Font = new Font("Segoe UI", 11f, FontStyle.Bold),
        TextAlign = ContentAlignment.MiddleLeft,
        ForeColor = Color.FromArgb(40, 60, 110)
    };
    private readonly Label _lblStats = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Consolas", 10f) };

    private readonly System.Windows.Forms.Timer _timer = new();

    private int[] _original = Array.Empty<int>();
    private List<SortStep> _steps = new();
    private SortMetrics? _metrics;
    private int _pos;

    public VisualizerTab() : base("Visualización paso a paso")
    {
        BuildUi();

        _timer.Tick += (_, _) => OnTick();
        _btnGenerate.Click += (_, _) => GenerateNew();
        _btnPlay.Click += (_, _) => TogglePlay();
        _btnStep.Click += (_, _) => StepOnce();
        _btnReset.Click += (_, _) => Reset();
        _trackSpeed.ValueChanged += (_, _) => ApplySpeed();
        _cboOrder.SelectedIndexChanged += (_, _) => GenerateNew();
        _cboScenario.SelectedIndexChanged += (_, _) => GenerateNew();

        ApplySpeed();
        GenerateNew();
    }

    private void BuildUi()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(8) };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var top = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
        top.Controls.AddRange(new Control[]
        {
            MakeLabel("Elementos:"), _numSize,
            MakeLabel("Escenario:"), _cboScenario,
            MakeLabel("Orden:"), _cboOrder,
            _btnGenerate,
            MakeLabel("Velocidad:"), _trackSpeed,
            _btnPlay, _btnStep, _btnReset
        });

        var legend = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
        AddLegend(legend, Color.SteelBlue, "Rango activo");
        AddLegend(legend, Color.FromArgb(176, 196, 222), "Fuera del rango");
        AddLegend(legend, Color.Orange, "Comparando");
        AddLegend(legend, Color.Crimson, "Intercambio / movimiento");
        AddLegend(legend, Color.MediumOrchid, "Pivote");
        AddLegend(legend, Color.MediumSeaGreen, "Ya en posición final");
        AddLegend(legend, Color.FromArgb(255, 247, 214), "Fondo = partición actual");

        layout.Controls.Add(top, 0, 0);
        layout.Controls.Add(_lblPhase, 0, 1);
        layout.Controls.Add(_panel, 0, 2);
        layout.Controls.Add(_lblStats, 0, 3);
        layout.Controls.Add(legend, 0, 4);
        Controls.Add(layout);
    }

    // =====================================================================

    private SortDirection Direction => _cboOrder.SelectedIndex == 1 ? SortDirection.Descending : SortDirection.Ascending;

    private void GenerateNew()
    {
        _timer.Stop();

        int n = (int)_numSize.Value;
        var scenario = (DataScenario)_cboScenario.SelectedIndex;
        _original = Rescale(DataGenerator.Generate<int>(n, scenario, Environment.TickCount));

        // Se graba la ejecución completa del IntroSort propio (sin Array.Sort / OrderBy)
        var copy = (int[])_original.Clone();
        var recorder = new SortStepRecorder();
        _metrics = IntroSort.Sort(copy, Direction, null, recorder);
        _steps = recorder.Steps;

        Reset();
    }

    private void Reset()
    {
        _timer.Stop();
        _pos = 0;
        _panel.Load(_original);
        _btnPlay.Text = "▶ Iniciar";
        UpdateLabels();
    }

    private void TogglePlay()
    {
        if (_timer.Enabled)
        {
            _timer.Stop();
            _btnPlay.Text = "▶ Continuar";
            return;
        }

        if (_pos >= _steps.Count) Reset();

        ApplySpeed();
        _timer.Start();
        _btnPlay.Text = "Pausar";
    }

    private void StepOnce()
    {
        _timer.Stop();
        _btnPlay.Text = "▶ Continuar";
        if (_pos >= _steps.Count) Reset();
        ApplyNext();
    }

    private void OnTick()
    {
        int perTick = _trackSpeed.Value <= 8 ? 1 : (_trackSpeed.Value - 8) * 4;
        for (int k = 0; k < perTick && _pos < _steps.Count; k++)
            ApplyNext();
    }

    private void ApplyNext()
    {
        _panel.Apply(_steps[_pos++]);
        if (_pos >= _steps.Count) Finish();
        UpdateLabels();
    }

    private void Finish()
    {
        _timer.Stop();
        _panel.MarkAllSorted();
        _btnPlay.Text = "▶ Repetir";
    }

    private void ApplySpeed()
    {
        // velocidad 1 ≈ 500 ms por paso ... velocidad 10 = muy rápido
        _timer.Interval = (int)Math.Max(10, 500 * Math.Pow(0.72, _trackSpeed.Value - 1));
    }

    private void UpdateLabels()
    {
        _lblPhase.Text = _panel.PhaseText;
        _lblStats.Text =
            $"Paso {_pos:N0}/{_steps.Count:N0}  |  Comparaciones: {_panel.Comparisons:N0}/{_metrics?.Comparisons:N0}  |  " +
            $"Intercambios/movimientos: {_panel.Moves:N0}/{_metrics?.Swaps:N0}";
    }

    /// <summary>Ajusta los valores a 1..99 para que se vean bien como barras (solo visualización).</summary>
    private static int[] Rescale(int[] src)
    {
        int min = src.Min(), max = src.Max();
        if (min == max) return src.Select(_ => 50).ToArray();
        return src.Select(v => 1 + (int)((long)(v - min) * 98 / (max - min))).ToArray();
    }

    // =====================================================================

    private static ComboBox MakeCombo(params string[] items)
    {
        var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 };
        c.Items.AddRange(items);
        c.SelectedIndex = 0;
        return c;
    }

    private static Label MakeLabel(string text) => new()
    {
        Text = text,
        AutoSize = true,
        Anchor = AnchorStyles.Left,
        Margin = new Padding(8, 8, 2, 0)
    };

    private static void AddLegend(FlowLayoutPanel flow, Color color, string text)
    {
        flow.Controls.Add(new Label { BackColor = color, Width = 14, Height = 14, Margin = new Padding(8, 5, 2, 0), BorderStyle = BorderStyle.FixedSingle });
        flow.Controls.Add(new Label { Text = text, AutoSize = true, Margin = new Padding(0, 3, 4, 0) });
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }
}
