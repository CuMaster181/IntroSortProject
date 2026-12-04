using IntroSortProject.Core;

namespace IntroSortProject.ConsoleApp;

/// <summary>Utilidades de interfaz de consola (colores, limpieza, entradas validadas).</summary>
internal static class ConsoleUi
{
    public static void Clear()
    {
        try { Console.Clear(); }
        catch (IOException) { /* salida redirigida */ }
    }

    public static void Write(string text, ConsoleColor color)
    {
        var prev = Console.ForegroundColor;
        Console.ForegroundColor = color;
        Console.Write(text);
        Console.ForegroundColor = prev;
    }

    public static void WriteLine(string text = "", ConsoleColor? color = null)
    {
        if (color is null) { Console.WriteLine(text); return; }
        Write(text, color.Value);
        Console.WriteLine();
    }

    public static void Banner()
    {
        WriteLine("╔════════════════════════════════════════════════════════════╗", ConsoleColor.Cyan);
        WriteLine("║          INTROSORT — Análisis y Benchmarking (.NET 10)     ║", ConsoleColor.Cyan);
        WriteLine("║     QuickSort + HeapSort + InsertionSort (implementación   ║", ConsoleColor.DarkCyan);
        WriteLine("║     propia, genérica, sin Array.Sort / OrderBy)            ║", ConsoleColor.DarkCyan);
        WriteLine("╚════════════════════════════════════════════════════════════╝", ConsoleColor.Cyan);
        WriteLine();
    }

    public static void Menu()
    {
        MenuItem("1", "Demostración rápida (int, double, char, string · asc/desc)");
        MenuItem("2", "Ordenar mis propios datos");
        MenuItem("3", "Benchmark completo (elige tipo, orden y tamaños)");
        MenuItem("4", "Comparar los 4 tipos con un tamaño fijo");
        MenuItem("5", "Traza paso a paso del algoritmo");
        MenuItem("0", "Salir");
        WriteLine();
        Write("Elige una opción: ", ConsoleColor.Yellow);
    }

    private static void MenuItem(string key, string text)
    {
        Write($"  [{key}] ", ConsoleColor.Yellow);
        WriteLine(text);
    }

    public static void Title(string text)
    {
        WriteLine();
        WriteLine($"▌ {text}", ConsoleColor.Cyan);
        WriteLine(new string('─', Math.Max(20, text.Length + 4)), ConsoleColor.DarkCyan);
        WriteLine();
    }

    public static void Pause()
    {
        WriteLine();
        Write("Presiona cualquier tecla para volver al menú...", ConsoleColor.DarkGray);
        try { Console.ReadKey(true); }
        catch (InvalidOperationException) { Console.ReadLine(); }
    }

    // ---------- Entradas validadas ----------

    public static int AskInt(string prompt, int defaultValue, int min, int max)
    {
        while (true)
        {
            Write(prompt, ConsoleColor.Yellow);
            string? s = Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(s)) return defaultValue;
            if (int.TryParse(s, out int v) && v >= min && v <= max) return v;
            WriteLine($"  Valor no válido. Escribe un entero entre {min:N0} y {max:N0}.", ConsoleColor.Red);
        }
    }

    public static string AskType()
    {
        Write("Tipo de dato  [1] int  [2] double  [3] char  [4] string  (Enter = int): ", ConsoleColor.Yellow);
        return Console.ReadLine()?.Trim().ToLowerInvariant() switch
        {
            "2" or "double" => "double",
            "3" or "char" => "char",
            "4" or "string" => "string",
            _ => "int"
        };
    }

    public static SortDirection AskDirection()
    {
        Write("Orden  [A] ascendente  [D] descendente  (Enter = A): ", ConsoleColor.Yellow);
        return Console.ReadLine()?.Trim().ToUpperInvariant() == "D" ? SortDirection.Descending : SortDirection.Ascending;
    }

    public static bool AskYesNo(string prompt, bool defaultValue)
    {
        Write($"{prompt} ({(defaultValue ? "S/n" : "s/N")}): ", ConsoleColor.Yellow);
        string? s = Console.ReadLine()?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(s)) return defaultValue;
        return s is "s" or "si" or "sí" or "y" or "yes";
    }
}

/// <summary>IProgress síncrono (Progress&lt;T&gt; publica en otro hilo y desordena la salida en consola).</summary>
internal sealed class SyncProgress<T> : IProgress<T>
{
    private readonly Action<T> _handler;
    public SyncProgress(Action<T> handler) => _handler = handler;
    public void Report(T value) => _handler(value);
}
