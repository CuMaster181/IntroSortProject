using System.Diagnostics;

namespace IntroSortProject.Core;

/// <summary>Dirección del ordenamiento.</summary>
public enum SortDirection
{
    Ascending,   // A → Z, 0 → 9
    Descending   // Z → A, 9 → 0
}

/// <summary>Escenarios de datos usados en el benchmark.</summary>
public enum DataScenario
{
    Random,
    Sorted,
    Reversed,
    NearlySorted,
    FewUnique
}

public static class ScenarioExtensions
{
    public static string ToSpanish(this DataScenario s) => s switch
    {
        DataScenario.Random => "Aleatorio",
        DataScenario.Sorted => "Ordenado",
        DataScenario.Reversed => "Invertido",
        DataScenario.NearlySorted => "Casi ordenado",
        DataScenario.FewUnique => "Pocos únicos",
        _ => s.ToString()
    };
}

/// <summary>Métricas de una ejecución del algoritmo.</summary>
/// <param name="Comparisons">Número exacto de comparaciones entre elementos.</param>
/// <param name="Swaps">Intercambios/movimientos de elementos (swaps + desplazamientos de inserción).</param>
/// <param name="ElapsedTicks">Tiempo medido con Stopwatch, en ticks.</param>
/// <param name="HeapSortFallbacks">Cuántas veces se activó HeapSort por exceder la profundidad máxima.</param>
public sealed record SortMetrics(long Comparisons, long Swaps, long ElapsedTicks, int HeapSortFallbacks)
{
    public double ElapsedMs => ElapsedTicks * 1000.0 / Stopwatch.Frequency;
}
