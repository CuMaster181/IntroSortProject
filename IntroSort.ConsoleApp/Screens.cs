using System.Globalization;
using IntroSortProject.Core;

namespace IntroSortProject.ConsoleApp;

internal static class Screens
{
    private static readonly int[] DefaultSizes = { 100, 1_000, 10_000, 50_000, 100_000 };

    // =====================================================================
    // 1) Demostración rápida
    // =====================================================================
    public static void Demo()
    {
        ConsoleUi.Title("Demostración rápida: soporte genérico y ambas direcciones");

        DemoOne("int", new[] { 38, 5, 99, -4, 17, 23, 8, 61, 2, 45, 77, 13, 90, 31, 6, 54, 28, 70, 1, 49 });
        DemoOne("double", new[] { 3.14, -2.5, 9.99, 0.001, 7.5, 1.25, -8.75, 4.4, 6.02, 2.71, 8.8, -1.1, 5.5, 0.5, 9.1, 3.3, -4.4, 7.7, 2.2, 6.6 });
        DemoOne("char", "INTROSORTALGORITMO".ToCharArray());
        DemoOne("string", new[] { "pera", "manzana", "uva", "kiwi", "fresa", "mango", "limón", "sandía", "melón", "durazno",
                                  "plátano", "cereza", "naranja", "papaya", "guayaba", "ciruela", "higo", "coco", "lima" });
    }

    private static void DemoOne<T>(string name, T[] data)
    {
        ConsoleUi.WriteLine($"── {name} ──", ConsoleColor.Green);
        ConsoleUi.WriteLine("  Original    : " + string.Join(", ", data));
        ShowResult("Ascendente ", data, SortDirection.Ascending);
        ShowResult("Descendente", data, SortDirection.Descending);
        ConsoleUi.WriteLine();
    }

    private static void ShowResult<T>(string label, T[] data, SortDirection dir)
    {
        var copy = (T[])data.Clone();
        var m = IntroSort.Sort(copy, dir);
        ConsoleUi.Write($"  {label} : ", ConsoleColor.White);
        ConsoleUi.WriteLine(string.Join(", ", copy), ConsoleColor.Green);
        ConsoleUi.WriteLine($"                comparaciones={m.Comparisons:N0}  intercambios={m.Swaps:N0}  tiempo={m.ElapsedMs:F4} ms ({m.ElapsedTicks:N0} ticks)", ConsoleColor.DarkGray);
    }

    // =====================================================================
    // 2) Ordenar mis propios datos
    // =====================================================================
    public static void Custom()
    {
        ConsoleUi.Title("Ordenar mis propios datos");
        string type = ConsoleUi.AskType();
        var dir = ConsoleUi.AskDirection();

        ConsoleUi.WriteLine();
        ConsoleUi.WriteLine("Escribe los valores separados por coma o espacio y presiona Enter:");
        ConsoleUi.Write("> ", ConsoleColor.Yellow);

        string[] tokens = (Console.ReadLine() ?? "")
            .Split(new[] { ',', ';', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);

        if (tokens.Length == 0)
        {
            ConsoleUi.WriteLine("No escribiste ningún valor.", ConsoleColor.Red);
            return;
        }

        ConsoleUi.WriteLine();
        try
        {
            switch (type)
            {
                case "int": CustomShow(tokens.Select(t => int.Parse(t, CultureInfo.InvariantCulture)).ToArray(), dir); break;
                case "double": CustomShow(tokens.Select(t => double.Parse(t, CultureInfo.InvariantCulture)).ToArray(), dir); break;
                case "char": CustomShow(tokens.SelectMany(t => t.ToCharArray()).ToArray(), dir); break;
                default: CustomShow(tokens, dir); break;
            }
        }
        catch (FormatException)
        {
            ConsoleUi.WriteLine($"Hay valores que no son válidos para el tipo '{type}'.", ConsoleColor.Red);
        }
        catch (OverflowException)
        {
            ConsoleUi.WriteLine("Hay valores fuera del rango permitido para ese tipo.", ConsoleColor.Red);
        }
    }

    private static void CustomShow<T>(T[] data, SortDirection dir)
    {
        var copy = (T[])data.Clone();
        var m = IntroSort.Sort(copy, dir);

        ConsoleUi.WriteLine("  Original : " + string.Join(", ", data));
        ConsoleUi.Write("  Ordenado : ", ConsoleColor.White);
        ConsoleUi.WriteLine(string.Join(", ", copy), ConsoleColor.Green);
        ConsoleUi.WriteLine();
        ConsoleUi.WriteLine($"  N = {data.Length:N0}   comparaciones = {m.Comparisons:N0}   intercambios = {m.Swaps:N0}", ConsoleColor.Yellow);
        ConsoleUi.WriteLine($"  Tiempo = {m.ElapsedMs:F4} ms ({m.ElapsedTicks:N0} ticks)   Fallback a HeapSort = {m.HeapSortFallbacks}", ConsoleColor.Yellow);
        bool ok = IntroSort.IsSorted(copy, dir);
        ConsoleUi.WriteLine(ok ? "  ✔ Verificación: resultado correctamente ordenado." : "  ✘ Verificación fallida.", ok ? ConsoleColor.Green : ConsoleColor.Red);
    }

    // =====================================================================
    // 3) Benchmark completo
    // =====================================================================
    public static void FullBenchmark()
    {
        ConsoleUi.Title("Benchmark completo de IntroSort");
        string type = ConsoleUi.AskType();
        var dir = ConsoleUi.AskDirection();
        int[] sizes = AskSizes();
        int runs = ConsoleUi.AskInt("Repeticiones por prueba (1-15) [3]: ", 3, 1, 15);

        RunByType(type, sizes, dir, runs);
    }

    private static int[] AskSizes()
    {
        ConsoleUi.Write("Tamaños separados por coma (Enter = 100, 1000, 10000, 50000, 100000): ", ConsoleColor.Yellow);
        string? line = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(line)) return DefaultSizes;

        var list = new List<int>();
        foreach (var t in line.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries))
        {
            if (int.TryParse(t, NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out int n) && n > 0)
                list.Add(n);
        }
        return list.Count > 0 ? list.ToArray() : DefaultSizes;
    }

    // =====================================================================
    // 4) Comparar tipos
    // =====================================================================
    public static void CompareTypes()
    {
        ConsoleUi.Title("Comparar los 4 tipos con un tamaño fijo");
        var dir = ConsoleUi.AskDirection();
        int n = ConsoleUi.AskInt("Tamaño N (1-1,000,000) [10000]: ", 10_000, 1, 1_000_000);

        foreach (var t in new[] { "int", "double", "char", "string" })
            RunByType(t, new[] { n }, dir, 3);
    }

    // =====================================================================
    // Motor de impresión del benchmark
    // =====================================================================
    private static void RunByType(string type, int[] sizes, SortDirection dir, int runs)
    {
        switch (type)
        {
            case "int": RunBenchmark<int>("int", sizes, dir, runs); break;
            case "double": RunBenchmark<double>("double", sizes, dir, runs); break;
            case "char": RunBenchmark<char>("char", sizes, dir, runs); break;
            default: RunBenchmark<string>("string", sizes, dir, runs); break;
        }
    }

    private static void RunBenchmark<T>(string name, int[] sizes, SortDirection dir, int runs)
    {
        ConsoleUi.WriteLine();
        ConsoleUi.WriteLine($"=== BENCHMARK IntroSort | tipo: {name} | orden: {(dir == SortDirection.Ascending ? "Ascendente" : "Descendente")} | repeticiones: {runs} ===", ConsoleColor.Cyan);
        ConsoleUi.WriteLine("(tiempo = mediana de las repeticiones; Array.Sort se usa solo como referencia)", ConsoleColor.DarkGray);
        ConsoleUi.WriteLine();

        string header = $"{"Escenario",-15}{"N",10}{"ms",11}{"Ticks",13}{"Comparac.",15}{"Intercamb.",15}{"cmp/(n·lg n)",14}{"Heap",6}{"Ref ms",10}{"OK",4}";
        ConsoleUi.WriteLine(header, ConsoleColor.White);
        ConsoleUi.WriteLine(new string('─', header.Length), ConsoleColor.DarkGray);

        int lastN = -1;
        var scenarios = Enum.GetValues<DataScenario>();

        var progress = new SyncProgress<BenchmarkRow>(r =>
        {
            if (lastN != -1 && lastN != r.N) ConsoleUi.WriteLine();
            lastN = r.N;

            ConsoleUi.Write($"{r.Scenario.ToSpanish(),-15}{r.N,10:N0}{r.Ms,11:F3}{r.Ticks,13:N0}{r.Comparisons,15:N0}{r.Swaps,15:N0}{r.ComparisonsPerNLogN,14:F2}", ConsoleColor.Gray);
            ConsoleUi.Write($"{r.HeapFallbacks,6}", r.HeapFallbacks > 0 ? ConsoleColor.Yellow : ConsoleColor.Gray);
            ConsoleUi.Write($"{r.ReferenceMs,10:F3}", ConsoleColor.DarkGray);
            ConsoleUi.WriteLine($"{(r.Correct ? "✔" : "✘"),4}", r.Correct ? ConsoleColor.Green : ConsoleColor.Red);
        });

        BenchmarkRunner.Run<T>(sizes, scenarios, dir, runs, 42, progress);

        ConsoleUi.WriteLine();
        ConsoleUi.WriteLine("Lectura: si cmp/(n·lg n) se mantiene casi constante al crecer N, el comportamiento es O(n log n).", ConsoleColor.DarkYellow);
        ConsoleUi.WriteLine("         «Heap» indica cuántas veces se activó el respaldo de HeapSort.", ConsoleColor.DarkYellow);
    }

    // =====================================================================
    // 5) Traza paso a paso
    // =====================================================================
    public static void Trace()
    {
        ConsoleUi.Title("Traza paso a paso de IntroSort (int)");

        int n = ConsoleUi.AskInt("Cantidad de elementos (17-40) [20]: ", 20, 17, 40);
        var dir = ConsoleUi.AskDirection();
        bool manual = ConsoleUi.AskYesNo("¿Avanzar manualmente (una tecla por paso)?", false);

        var rng = new Random();
        int[] data = Enumerable.Range(0, n).Select(_ => rng.Next(1, 100)).ToArray();

        // Se graba la ejecución del IntroSort propio y luego se reproduce
        var copy = (int[])data.Clone();
        var rec = new SortStepRecorder();
        var metrics = IntroSort.Sort(copy, dir, null, rec);

        var view = (int[])data.Clone();
        ConsoleUi.WriteLine();
        ConsoleUi.WriteLine("Arreglo inicial:", ConsoleColor.White);
        PrintArray(view, -1, -1, ConsoleColor.White);
        ConsoleUi.WriteLine();

        int moves = 0;
        foreach (var s in rec.Steps)
        {
            switch (s.Kind)
            {
                case StepKind.Phase:
                    ConsoleUi.WriteLine();
                    ConsoleUi.WriteLine("■ " + ((SortPhase)s.Value).Describe(s.A, s.B), s.Value == (int)SortPhase.Done ? ConsoleColor.Green : ConsoleColor.Cyan);
                    break;

                case StepKind.Pivot:
                    ConsoleUi.WriteLine($"  Pivote elegido: a[{s.A}] = {view[s.A]}", ConsoleColor.Magenta);
                    PrintArray(view, s.A, -1, ConsoleColor.Magenta);
                    break;

                case StepKind.Swap:
                    (view[s.A], view[s.B]) = (view[s.B], view[s.A]);
                    moves++;
                    ConsoleUi.WriteLine($"  #{moves,-3} Intercambio  a[{s.A}] ↔ a[{s.B}]", ConsoleColor.Yellow);
                    PrintArray(view, s.A, s.B, ConsoleColor.Red);
                    break;

                case StepKind.Write:
                    view[s.A] = s.Value;
                    moves++;
                    ConsoleUi.WriteLine($"  #{moves,-3} Mover valor {s.Value} → a[{s.A}]", ConsoleColor.Yellow);
                    PrintArray(view, s.A, -1, ConsoleColor.Red);
                    break;

                default:
                    continue;   // Compare / Placed no se imprimen para no saturar la pantalla
            }

            if (manual) { try { Console.ReadKey(true); } catch (InvalidOperationException) { } }
            else Thread.Sleep(120);
        }

        ConsoleUi.WriteLine();
        ConsoleUi.WriteLine("Resultado final:", ConsoleColor.White);
        PrintArray(copy, -1, -1, ConsoleColor.Green);
        ConsoleUi.WriteLine();
        ConsoleUi.WriteLine($"Comparaciones = {metrics.Comparisons:N0}   Intercambios/movimientos = {metrics.Swaps:N0}   HeapSort activado = {metrics.HeapSortFallbacks} vez/veces", ConsoleColor.Yellow);
    }

    private static void PrintArray(int[] a, int hi1, int hi2, ConsoleColor highlight)
    {
        Console.Write("      ");
        for (int i = 0; i < a.Length; i++)
        {
            if (i == hi1 || i == hi2) ConsoleUi.Write($"{a[i],4}", highlight);
            else Console.Write($"{a[i],4}");
        }
        Console.WriteLine();
    }
}
