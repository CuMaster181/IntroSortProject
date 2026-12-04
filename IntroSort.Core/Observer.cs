namespace IntroSortProject.Core;

public enum StepKind { Compare, Swap, Write, Pivot, Placed, Phase }

public enum SortPhase { QuickSort, HeapSort, InsertionSort, Done }

/// <summary>Un paso atómico del algoritmo (sirve para animar o trazar).</summary>
/// <remarks>
/// Compare: A,B = índices comparados (B = -1 si se compara contra la "llave" de InsertionSort).
/// Swap: A,B = índices intercambiados.   Write: A = índice, Value = valor escrito.
/// Pivot: A = índice del pivote.         Placed: A..B = rango que ya quedó en su posición final.
/// Phase: A..B = rango activo, Value = (int)SortPhase.
/// </remarks>
public readonly record struct SortStep(StepKind Kind, int A, int B, int Value);

/// <summary>Observador opcional: permite "ver" lo que hace IntroSort sin modificar su lógica.</summary>
public interface ISortObserver<T>
{
    void OnCompare(int i, int j);
    void OnSwap(int i, int j);
    void OnWrite(int index, T value);
    void OnPivot(int index);
    void OnPlaced(int lo, int hi);
    void OnPhase(SortPhase phase, int lo, int hi);
}

/// <summary>Graba los pasos de IntroSort sobre int[] para reproducirlos después.</summary>
public sealed class SortStepRecorder : ISortObserver<int>
{
    public List<SortStep> Steps { get; } = new();

    public void OnCompare(int i, int j) => Steps.Add(new(StepKind.Compare, i, j, 0));
    public void OnSwap(int i, int j) => Steps.Add(new(StepKind.Swap, i, j, 0));
    public void OnWrite(int index, int value) => Steps.Add(new(StepKind.Write, index, 0, value));
    public void OnPivot(int index) => Steps.Add(new(StepKind.Pivot, index, 0, 0));
    public void OnPlaced(int lo, int hi) => Steps.Add(new(StepKind.Placed, lo, hi, 0));
    public void OnPhase(SortPhase phase, int lo, int hi) => Steps.Add(new(StepKind.Phase, lo, hi, (int)phase));
}

public static class SortPhaseExtensions
{
    public static string Describe(this SortPhase phase, int lo, int hi) => phase switch
    {
        SortPhase.QuickSort => $"QuickSort: partición del rango [{lo}..{hi}] con pivote por mediana de 3",
        SortPhase.HeapSort => $"¡Profundidad máxima excedida! HeapSort sobre el rango [{lo}..{hi}]",
        SortPhase.InsertionSort => $"InsertionSort: partición pequeña [{lo}..{hi}]",
        SortPhase.Done => "¡Arreglo ordenado!",
        _ => ""
    };
}
