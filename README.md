# IntroSort — Análisis y Benchmarking (C# .NET 10)

Solución con 3 proyectos:

| Proyecto | Descripción |
|---|---|
| `IntroSort.Core` | Biblioteca compartida: **IntroSort propio y genérico**, generador de datos, motor de benchmark |
| `IntroSort.ConsoleApp` | App de consola: demo con int/double/char/string + benchmark |
| `IntroSort.WinForms` | App Windows Forms: ordenamiento interactivo + benchmark con tabla |

## Ejecutar
```
dotnet run --project IntroSort.ConsoleApp -c Release
dotnet run --project IntroSort.WinForms   -c Release
```
> Ejecuta el benchmark en **Release** (sin depurador) para tiempos reales.

## Cómo funciona IntroSort
1. **QuickSort** con pivote por mediana de tres (inicio, medio, fin).
2. Si la profundidad de recursión supera `2·⌊log₂ n⌋` → cambia a **HeapSort** (evita el peor caso O(n²)).
3. Particiones de ≤ 16 elementos → **InsertionSort**.

## Propiedades
- In-place (usa O(log n) de pila por la recursión; sin arreglos auxiliares)
- **No estable**
- Híbrido: recursivo (QuickSort) + iterativo (HeapSort, InsertionSort, y la rama izquierda del bucle)

## Complejidad
| Caso | Tiempo |
|---|---|
| Mejor Ω | Ω(n log n) |
| Promedio Θ | Θ(n log n) |
| Peor O | O(n log n) (garantizado por HeapSort) |
| Espacio | O(log n) |

## Genericidad
`IntroSort.Sort<T>(T[] array, SortDirection direction, Comparison<T>? comparison = null)`
- Usa `Comparison<T>` (por defecto `Comparer<T>.Default`; para `string`, `string.CompareOrdinal`).
- `SortDirection.Descending` invierte los argumentos de la comparación, sin duplicar código.

## Métricas
- **Comparaciones**: cada llamada a `Compare()` cuenta 1.
- **Intercambios/movimientos**: cada `Swap` cuenta 1 + cada desplazamiento de InsertionSort cuenta 1.
- **Tiempo**: `System.Diagnostics.Stopwatch` (ms y ticks).

## Restricciones cumplidas
El ordenamiento principal **no** usa `Array.Sort()`, `List<T>.Sort()`, `OrderBy()` ni librerías externas.
`Array.Sort` aparece únicamente en `DataGenerator` (preparar datos ordenados/invertidos) y en
`BenchmarkRunner` (referencia de tiempo), usos permitidos por la especificación.

## Novedades
- **WinForms → pestaña «Visualización paso a paso»**: el IntroSort propio graba cada paso (comparación, intercambio,
  pivote, fase QuickSort/HeapSort/InsertionSort) mediante `ISortObserver<T>` y la interfaz los reproduce poco a poco
  (botones Iniciar/Pausar, Paso, Reiniciar y control de velocidad).
- **Consola**: menú con colores, la pantalla se limpia al elegir cada opción, entrada de datos propios, benchmark con
  tamaños personalizables y filas en vivo, y traza paso a paso (opción 5).
