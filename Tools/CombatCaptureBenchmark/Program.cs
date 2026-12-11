using LRH.Core;

if (args.Length != 1)
{
    Console.Error.WriteLine("Uso: CombatCaptureBenchmark <archivo.csv>");
    return 2;
}

using var csv = new StreamWriter(args[0]);
csv.WriteLine("eventos,repeticion,bytes_dos_copias,bytes_una_copia");
foreach (int size in new[] { 128, 4096, 65536, 524288 })
{
    var events = new List<CombatEvent>(size);
    for (int i = 0; i < size; i++)
        events.Add(new CombatEvent(i % 29, i % 11 == 0, "huascar"));

    // Reproduce las operaciones de copia anterior y actual sin ejecutar Task.Run.
    Func<CombatEvent[]> before = () => (CombatEvent[])events.ToArray().Clone();
    Func<CombatEvent[]> after = () => Enumerable.ToArray(events);
    if (!before().AsSpan().SequenceEqual(after()))
        throw new InvalidDataException($"Capturas distintas para {size} eventos.");

    for (int repeat = 0; repeat < 16; repeat++)
    {
        Measure(before);
        Measure(after);
    }

    for (int repeat = 1; repeat <= 32; repeat++)
    {
        long twoCopies, oneCopy;
        if (repeat % 2 == 1)
        {
            twoCopies = Measure(before);
            oneCopy = Measure(after);
        }
        else
        {
            oneCopy = Measure(after);
            twoCopies = Measure(before);
        }
        csv.WriteLine($"{size},{repeat},{twoCopies},{oneCopy}");
    }
}
return 0;

static long Measure(Func<CombatEvent[]> capture)
{
    long before = GC.GetAllocatedBytesForCurrentThread();
    CombatEvent[] result = capture();
    long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - before;
    GC.KeepAlive(result);
    return allocatedBytes;
}
