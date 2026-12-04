using System.Text;
using IntroSortProject.ConsoleApp;

Console.OutputEncoding = Encoding.UTF8;
Console.Title = "IntroSort — Análisis y Benchmarking";

while (true)
{
    // La pantalla se limpia cada vez que se vuelve al menú...
    ConsoleUi.Clear();
    ConsoleUi.Banner();
    ConsoleUi.Menu();

    string? choice = Console.ReadLine()?.Trim();

    // ...y otra vez justo al elegir una opción
    ConsoleUi.Clear();

    switch (choice)
    {
        case "1": Screens.Demo(); break;
        case "2": Screens.Custom(); break;
        case "3": Screens.FullBenchmark(); break;
        case "4": Screens.CompareTypes(); break;
        case "5": Screens.Trace(); break;
        case "0":
            ConsoleUi.WriteLine("¡Hasta luego!", ConsoleColor.Green);
            return;
        default:
            ConsoleUi.WriteLine("Opción no válida.", ConsoleColor.Red);
            break;
    }

    ConsoleUi.Pause();
}
