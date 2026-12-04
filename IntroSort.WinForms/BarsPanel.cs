using IntroSortProject.Core;

namespace IntroSortProject.WinForms;

/// <summary>Dibuja el arreglo como barras y reproduce los pasos grabados de IntroSort.</summary>
internal sealed class BarsPanel : Panel
{
    private static readonly SolidBrush BrushNormal = new(Color.SteelBlue);
    private static readonly SolidBrush BrushDim = new(Color.FromArgb(176, 196, 222));
    private static readonly SolidBrush BrushCompare = new(Color.Orange);
    private static readonly SolidBrush BrushSwap = new(Color.Crimson);
    private static readonly SolidBrush BrushPivot = new(Color.MediumOrchid);
    private static readonly SolidBrush BrushPlaced = new(Color.MediumSeaGreen);
    private static readonly SolidBrush BrushRange = new(Color.FromArgb(255, 247, 214));
    private static readonly StringFormat Centered = new() { Alignment = StringAlignment.Center };

    private readonly Font _font = new("Segoe UI", 8f);

    private int[] _values = Array.Empty<int>();
    private bool[] _placed = Array.Empty<bool>();
    private int _min, _max;
    private int _cmpA = -1, _cmpB = -1, _swapA = -1, _swapB = -1, _pivot = -1;
    private int _rangeLo, _rangeHi = -1;

    public long Comparisons { get; private set; }
    public long Moves { get; private set; }
    public string PhaseText { get; private set; } = "";

    public BarsPanel()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Color.White;
        BorderStyle = BorderStyle.FixedSingle;
    }

    public void Load(int[] data)
    {
        _values = (int[])data.Clone();
        _placed = new bool[data.Length];
        _min = data.Length > 0 ? data.Min() : 0;
        _max = data.Length > 0 ? data.Max() : 0;
        _cmpA = _cmpB = _swapA = _swapB = _pivot = -1;
        _rangeLo = 0;
        _rangeHi = data.Length - 1;
        Comparisons = 0;
        Moves = 0;
        PhaseText = "Listo. Presiona «Iniciar» o «Paso» para comenzar.";
        Invalidate();
    }

    public void Apply(SortStep s)
    {
        _cmpA = _cmpB = _swapA = _swapB = -1;

        switch (s.Kind)
        {
            case StepKind.Compare:
                _cmpA = s.A; _cmpB = s.B;
                Comparisons++;
                break;

            case StepKind.Swap:
                (_values[s.A], _values[s.B]) = (_values[s.B], _values[s.A]);
                _swapA = s.A; _swapB = s.B;
                Moves++;
                break;

            case StepKind.Write:
                _values[s.A] = s.Value;
                _swapA = s.A;
                Moves++;
                break;

            case StepKind.Pivot:
                _pivot = s.A;
                break;

            case StepKind.Placed:
                for (int i = s.A; i <= s.B; i++) _placed[i] = true;
                if (_pivot >= s.A && _pivot <= s.B) _pivot = -1;
                break;

            case StepKind.Phase:
                var phase = (SortPhase)s.Value;
                _pivot = -1;
                if (phase == SortPhase.Done)
                {
                    _rangeLo = 0; _rangeHi = -1;
                    Array.Fill(_placed, true);
                }
                else
                {
                    _rangeLo = s.A; _rangeHi = s.B;
                }
                PhaseText = phase.Describe(s.A, s.B);
                break;
        }

        Invalidate();
    }

    public void MarkAllSorted()
    {
        _cmpA = _cmpB = _swapA = _swapB = _pivot = -1;
        _rangeLo = 0; _rangeHi = -1;
        Array.Fill(_placed, true);
        PhaseText = SortPhase.Done.Describe(0, _values.Length - 1);
        Invalidate();
    }

    private Brush Pick(int i)
    {
        if (i == _swapA || i == _swapB) return BrushSwap;
        if (i == _cmpA || i == _cmpB) return BrushCompare;
        if (i == _pivot) return BrushPivot;
        if (_placed[i]) return BrushPlaced;
        if (i >= _rangeLo && i <= _rangeHi) return BrushNormal;
        return BrushDim;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        int n = _values.Length;
        if (n == 0) return;

        var g = e.Graphics;
        const int margin = 10;
        const int headroom = 16;

        float slot = (ClientSize.Width - 2f * margin) / n;
        float gap = slot >= 8 ? 2f : 0.5f;
        float maxH = ClientSize.Height - 2f * margin - headroom;
        int baseline = ClientSize.Height - margin;

        // Fondo del rango activo
        if (_rangeHi >= _rangeLo && _rangeLo >= 0)
        {
            g.FillRectangle(BrushRange, margin + _rangeLo * slot, 0, (_rangeHi - _rangeLo + 1) * slot, ClientSize.Height);
        }

        bool showNumbers = slot >= 24;

        for (int i = 0; i < n; i++)
        {
            double ratio = _max == _min ? 0.5 : (double)(_values[i] - _min) / (_max - _min);
            float h = (float)(maxH * (0.06 + 0.94 * ratio));
            float x = margin + i * slot + gap / 2;
            float y = baseline - h;

            g.FillRectangle(Pick(i), x, y, slot - gap, h);

            if (showNumbers)
                g.DrawString(_values[i].ToString(), _font, Brushes.Black, new RectangleF(x - 4, y - 15, slot - gap + 8, 15), Centered);
        }
    }
}
