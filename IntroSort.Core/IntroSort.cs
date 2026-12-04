using System.Diagnostics;
using System.Numerics;

namespace IntroSortProject.Core;

/// <summary>
/// Punto de entrada público de IntroSort (implementación propia, desde cero).
/// NO utiliza Array.Sort(), List&lt;T&gt;.Sort(), OrderBy() ni librerías externas.
/// </summary>
public static class IntroSort
{
    /// <summary>
    /// Ordena <paramref name="array"/> in-place usando IntroSort.
    /// Soporta int, double, decimal, char, string (o cualquier T comparable) mediante Comparison&lt;T&gt;.
    /// <paramref name="observer"/> es opcional (solo para visualización/traza).
    /// </summary>
    public static SortMetrics Sort<T>(T[] array,
                                      SortDirection direction = SortDirection.Ascending,
                                      Comparison<T>? comparison = null,
                                      ISortObserver<T>? observer = null)
    {
        ArgumentNullException.ThrowIfNull(array);
        var sorter = new IntroSorter<T>(array, direction, comparison ?? DefaultComparison<T>(), observer);
        return sorter.Run();
    }

    /// <summary>Comparador por defecto. Para string usa comparación ordinal (determinista y rápida).</summary>
    public static Comparison<T> DefaultComparison<T>()
    {
        if (typeof(T) == typeof(string))
            return (Comparison<T>)(object)(Comparison<string>)string.CompareOrdinal;

        return Comparer<T>.Default.Compare;
    }

    /// <summary>Verifica que el arreglo esté ordenado (no cuenta en las métricas).</summary>
    public static bool IsSorted<T>(T[] array, SortDirection direction, Comparison<T>? comparison = null)
    {
        comparison ??= DefaultComparison<T>();
        for (int i = 1; i < array.Length; i++)
        {
            int c = comparison(array[i - 1], array[i]);
            if (direction == SortDirection.Ascending ? c > 0 : c < 0)
                return false;
        }
        return true;
    }
}

/// <summary>
/// IntroSort = QuickSort (mediana de 3) + HeapSort (si la recursión es muy profunda) + InsertionSort (particiones pequeñas).
/// </summary>
internal sealed class IntroSorter<T>
{
    private const int InsertionThreshold = 16;

    private readonly T[] _a;
    private readonly Comparison<T> _cmp;
    private readonly bool _desc;
    private readonly ISortObserver<T>? _obs;

    private long _comparisons;
    private long _swaps;
    private int _heapFallbacks;

    public IntroSorter(T[] array, SortDirection direction, Comparison<T> comparison, ISortObserver<T>? observer)
    {
        _a = array;
        _cmp = comparison;
        _desc = direction == SortDirection.Descending;
        _obs = observer;
    }

    public SortMetrics Run()
    {
        var sw = Stopwatch.StartNew();

        int n = _a.Length;
        if (n > 1)
        {
            int maxDepth = 2 * BitOperations.Log2((uint)n);   // 2 * floor(log2 n)
            Loop(0, n - 1, maxDepth);
        }

        sw.Stop();
        _obs?.OnPhase(SortPhase.Done, 0, n - 1);
        return new SortMetrics(_comparisons, _swaps, sw.ElapsedTicks, _heapFallbacks);
    }

    // ---------- Primitivas con instrumentación ----------

    /// <summary>Compara dos elementos respetando la dirección. Cuenta cada comparación. (ix, iy = índices, solo informativos)</summary>
    private int Compare(T x, T y, int ix, int iy)
    {
        _comparisons++;
        _obs?.OnCompare(ix, iy);
        return _desc ? _cmp(y, x) : _cmp(x, y);
    }

    private void Swap(int i, int j)
    {
        if (i == j) return;
        (_a[i], _a[j]) = (_a[j], _a[i]);
        _swaps++;
        _obs?.OnSwap(i, j);
    }

    // ---------- Bucle principal de IntroSort ----------

    private void Loop(int lo, int hi, int depthLimit)
    {
        while (hi - lo + 1 > InsertionThreshold)
        {
            if (depthLimit == 0)
            {
                // Recursión demasiado profunda → garantiza O(n log n) en el peor caso
                _heapFallbacks++;
                _obs?.OnPhase(SortPhase.HeapSort, lo, hi);
                HeapSort(lo, hi);
                return;
            }

            depthLimit--;
            _obs?.OnPhase(SortPhase.QuickSort, lo, hi);
            int p = Partition(lo, hi);
            _obs?.OnPlaced(p, p);

            Loop(p + 1, hi, depthLimit);   // derecha (recursivo)
            hi = p - 1;                    // izquierda (iterativo, evita recursión extra)
        }

        if (hi > lo) _obs?.OnPhase(SortPhase.InsertionSort, lo, hi);
        InsertionSort(lo, hi);
        if (hi >= lo) _obs?.OnPlaced(lo, hi);
    }

    // ---------- QuickSort: partición con mediana de 3 ----------

    private int Partition(int lo, int hi)
    {
        int mid = lo + (hi - lo) / 2;

        // Mediana de tres: deja a[lo] <= a[mid] <= a[hi]
        if (Compare(_a[mid], _a[lo], mid, lo) < 0) Swap(lo, mid);
        if (Compare(_a[hi], _a[lo], hi, lo) < 0) Swap(lo, hi);
        if (Compare(_a[hi], _a[mid], hi, mid) < 0) Swap(mid, hi);

        // Pivote (la mediana) se esconde en hi-1
        Swap(mid, hi - 1);
        T pivot = _a[hi - 1];
        _obs?.OnPivot(hi - 1);

        int i = lo, j = hi - 1;
        while (true)
        {
            do { i++; } while (Compare(_a[i], pivot, i, hi - 1) < 0);
            do { j--; } while (Compare(pivot, _a[j], hi - 1, j) < 0);
            if (i >= j) break;
            Swap(i, j);
        }

        Swap(i, hi - 1);   // pivote a su posición final
        return i;
    }

    // ---------- InsertionSort para particiones pequeñas ----------

    private void InsertionSort(int lo, int hi)
    {
        for (int i = lo + 1; i <= hi; i++)
        {
            T key = _a[i];
            int j = i - 1;

            while (j >= lo && Compare(_a[j], key, j, -1) > 0)
            {
                _a[j + 1] = _a[j];   // desplazamiento
                _swaps++;
                _obs?.OnWrite(j + 1, _a[j + 1]);
                j--;
            }

            if (j + 1 != i)
            {
                _a[j + 1] = key;
                _swaps++;
                _obs?.OnWrite(j + 1, key);
            }
        }
    }

    // ---------- HeapSort sobre el rango [lo, hi] ----------

    private void HeapSort(int lo, int hi)
    {
        int n = hi - lo + 1;

        for (int i = n / 2 - 1; i >= 0; i--)
            SiftDown(lo, i, n);

        for (int end = n - 1; end > 0; end--)
        {
            Swap(lo, lo + end);
            _obs?.OnPlaced(lo + end, lo + end);
            SiftDown(lo, 0, end);
        }

        _obs?.OnPlaced(lo, lo);
    }

    private void SiftDown(int lo, int i, int n)
    {
        while (true)
        {
            int child = 2 * i + 1;
            if (child >= n) break;

            if (child + 1 < n && Compare(_a[lo + child], _a[lo + child + 1], lo + child, lo + child + 1) < 0)
                child++;

            if (Compare(_a[lo + i], _a[lo + child], lo + i, lo + child) >= 0) break;

            Swap(lo + i, lo + child);
            i = child;
        }
    }
}
