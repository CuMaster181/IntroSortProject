namespace IntroSortProject.Core;

/// <summary>
/// Generador de datos de prueba. 
/// Nota: aquí SÍ se permite Array.Sort() porque solo sirve para PREPARAR los datos
/// del benchmark (ordenados / invertidos); el ordenamiento principal es IntroSort propio.
/// </summary>
public static class DataGenerator
{
    public static T[] Generate<T>(int n, DataScenario scenario, int seed = 42)
    {
        var rng = new Random(seed);
        var factory = Factory<T>();
        var cmp = IntroSort.DefaultComparison<T>();
        var a = new T[n];

        switch (scenario)
        {
            case DataScenario.Random:
                for (int i = 0; i < n; i++) a[i] = factory(rng);
                break;

            case DataScenario.Sorted:
                for (int i = 0; i < n; i++) a[i] = factory(rng);
                Array.Sort(a, cmp);
                break;

            case DataScenario.Reversed:
                for (int i = 0; i < n; i++) a[i] = factory(rng);
                Array.Sort(a, cmp);
                Array.Reverse(a);
                break;

            case DataScenario.NearlySorted:
                for (int i = 0; i < n; i++) a[i] = factory(rng);
                Array.Sort(a, cmp);
                int swaps = Math.Max(1, n / 100);               // ~1 % de elementos desordenados
                for (int k = 0; k < swaps && n > 1; k++)
                {
                    int x = rng.Next(n), y = rng.Next(n);
                    (a[x], a[y]) = (a[y], a[x]);
                }
                break;

            case DataScenario.FewUnique:
                var pool = new T[8];
                for (int i = 0; i < pool.Length; i++) pool[i] = factory(rng);
                for (int i = 0; i < n; i++) a[i] = pool[rng.Next(pool.Length)];
                break;
        }

        return a;
    }

    public static Func<Random, T> Factory<T>()
    {
        if (typeof(T) == typeof(int))
            return (Func<Random, T>)(object)(Func<Random, int>)(r => r.Next(-1_000_000, 1_000_000));

        if (typeof(T) == typeof(double))
            return (Func<Random, T>)(object)(Func<Random, double>)(r => Math.Round(r.NextDouble() * 20_000 - 10_000, 3));

        if (typeof(T) == typeof(decimal))
            return (Func<Random, T>)(object)(Func<Random, decimal>)(r => Math.Round((decimal)(r.NextDouble() * 20_000 - 10_000), 2));

        if (typeof(T) == typeof(char))
            return (Func<Random, T>)(object)(Func<Random, char>)(r => (char)r.Next('A', 'z' + 1));

        if (typeof(T) == typeof(string))
            return (Func<Random, T>)(object)(Func<Random, string>)(r =>
            {
                int len = r.Next(3, 11);
                var chars = new char[len];
                for (int i = 0; i < len; i++) chars[i] = (char)r.Next('a', 'z' + 1);
                return new string(chars);
            });

        throw new NotSupportedException($"Tipo no soportado por el generador: {typeof(T).Name}");
    }
}
