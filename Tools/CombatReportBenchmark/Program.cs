using System.Diagnostics;
using System.Runtime.InteropServices;
using LRH.Core;

if (args.Length != 1)
{
    Console.Error.WriteLine("Uso: CombatReportBenchmark <ruta-csv>");
    return 2;
}

const int warmups = 16;
const int repetitions = 80;
int[] sizes = [128, 4096, 65536, 524288];
var samples = new List<Sample>(sizes.Length * repetitions * 2);
Console.WriteLine($"{RuntimeInformation.FrameworkDescription} | {RuntimeInformation.OSDescription} | " +
    $"{RuntimeInformation.ProcessArchitecture} | CPU lógicas disponibles: {Environment.ProcessorCount}");

foreach (int size in sizes)
{
    var events = GenerateEvents(size);
    var expected = CombatReporter.Analyze(events, CancellationToken.None);
    for (int pair = 1 - warmups; pair <= repetitions; pair++)
    {
        // Alternate which mode runs first for each pair on the same input list.
        bool asyncFirst = pair % 2 == 0;
        var first = Measure(events, pair, asyncFirst);
        var second = Measure(events, pair, !asyncFirst);
        if (!first.Report.Equals(expected) || !second.Report.Equals(expected))
            throw new InvalidOperationException($"Los informes difieren con {size} eventos, par {pair}.");

        if (pair > 0)
        {
            samples.Add(first);
            samples.Add(second);
        }
    }
}

using (var csv = new StreamWriter(args[0]))
{
    csv.WriteLine("eventos,par,modo,solicitud_us,total_us,danio,destruidos,fuente");
    foreach (var row in samples)
        csv.WriteLine(FormattableString.Invariant(
            $"{row.Events},{row.Pair},{row.Mode},{row.RequestUs:F3},{row.TotalUs:F3},{row.Report.TotalDamage},{row.Report.Destroyed},{row.Report.TopSource}"));
}

Console.WriteLine("eventos modo solicitud_p50_us solicitud_p95_us total_p50_us total_p95_us");
foreach (var group in samples.GroupBy(row => (row.Events, row.Mode)))
{
    double[] requests = group.Select(row => row.RequestUs).Order().ToArray();
    double[] totals = group.Select(row => row.TotalUs).Order().ToArray();
    Console.WriteLine(FormattableString.Invariant(
        $"{group.Key.Events} {group.Key.Mode} {Median(requests):F3} {Percentile95(requests):F3} {Median(totals):F3} {Percentile95(totals):F3}"));
}
Console.WriteLine($"Informes iguales en {samples.Count / 2} pares medidos. CSV: {args[0]}");
return 0;

static List<CombatEvent> GenerateEvents(int count)
{
    string[] sources = ["huascar", "patrol", "gunboat", "battery1", "battery2"];
    var events = new List<CombatEvent>(count);
    for (int i = 0; i < count; i++)
        events.Add(new CombatEvent(1 + i % 30, i % 61 == 0, sources[i % sources.Length]));
    return events;
}

static Sample Measure(List<CombatEvent> events, int pair, bool asynchronous)
{
    long start = Stopwatch.GetTimestamp();
    if (!asynchronous)
    {
        var directReport = CombatReporter.Analyze(events, CancellationToken.None);
        double elapsed = Stopwatch.GetElapsedTime(start).TotalMicroseconds;
        return new Sample(events.Count, pair, "sincrono", elapsed, elapsed, directReport);
    }

    var task = CombatReporter.AnalyzeAsync(events, CancellationToken.None);
    long requested = Stopwatch.GetTimestamp();
    var backgroundReport = task.GetAwaiter().GetResult();
    return new Sample(events.Count, pair, "asincrono",
        Stopwatch.GetElapsedTime(start, requested).TotalMicroseconds,
        Stopwatch.GetElapsedTime(start).TotalMicroseconds, backgroundReport);
}

static double Median(double[] sorted) => (sorted[(sorted.Length - 1) / 2] + sorted[sorted.Length / 2]) / 2;
static double Percentile95(double[] sorted) => sorted[(int)Math.Ceiling(sorted.Length * .95) - 1];

internal readonly record struct Sample(int Events, int Pair, string Mode, double RequestUs, double TotalUs,
    CombatReport Report);
