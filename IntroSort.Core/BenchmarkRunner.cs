using System.Diagnostics;

namespace IntroSortProject.Core;

public sealed record BenchmarkRow(
    DataScenario Scenario,
    int N,
    double Ms,
    long Ticks,
    long Comparisons,
    long Swaps,
    int HeapFallbacks,
    double ReferenceMs,
    bool Correct)
{
    /// <summary>Comparaciones normalizadas por n·log2(n): si ~constante, confirma O(n log n).</summary>
    public double ComparisonsPerNLogN => N > 1 ? Comparisons / (N * Math.Log2(N)) : 0;
}

public static class BenchmarkRunner
{
    /// <summary>
    /// Ejecuta el benchmark de IntroSort para varios tamaños y escenarios.
    /// Array.Sort se usa ÚNICAMENTE como referencia de tiempo/validación (permitido en el benchmark).
    /// </summary>
    public static List<BenchmarkRow> Run<T>(
        IEnumerable<int> sizes,
        IEnumerable<DataScenario> scenarios,
        SortDirection direction,
        int runs = 3,
        int seed = 42,
        IProgress<BenchmarkRow>? progress = null,
        CancellationToken ct = default)
    {
        var results = new List<BenchmarkRow>();
        var cmp = IntroSort.DefaultComparison<T>();
        var scenarioList = scenarios.ToList();

        // Calentamiento (JIT) para no contaminar la primera medición
        var warm = DataGenerator.Generate<T>(2000, DataScenario.Random, seed);
        IntroSort.Sort(warm, direction, cmp);
        Array.Sort(DataGenerator.Generate<T>(2000, DataScenario.Random, seed), cmp);

        foreach (int n in sizes)
        {
            foreach (var scenario in scenarioList)
            {
                ct.ThrowIfCancellationRequested();

                var original = DataGenerator.Generate<T>(n, scenario, seed);

                var ticks = new List<long>();
                SortMetrics? last = null;
                bool ok = true;

                for (int r = 0; r < runs; r++)
                {
                    var copy = (T[])original.Clone();
                    last = IntroSort.Sort(copy, direction, cmp);
                    ticks.Add(last.ElapsedTicks);
                    ok &= IntroSort.IsSorted(copy, direction, cmp);
                }

                // Referencia: Array.Sort (solo para comparar tiempos)
                var refTimes = new List<double>();
                for (int r = 0; r < runs; r++)
                {
                    var copy = (T[])original.Clone();
                    var sw = Stopwatch.StartNew();
                    Array.Sort(copy, cmp);
                    sw.Stop();
                    refTimes.Add(sw.Elapsed.TotalMilliseconds);
                }

                ticks.Sort();
                refTimes.Sort();
                long medTicks = ticks[ticks.Count / 2];

                var row = new BenchmarkRow(
                    scenario, n,
                    medTicks * 1000.0 / Stopwatch.Frequency,
                    medTicks,
                    last!.Comparisons, last.Swaps, last.HeapSortFallbacks,
                    refTimes[refTimes.Count / 2],
                    ok);

                results.Add(row);
                progress?.Report(row);
            }
        }

        return results;
    }
}
