using System.Diagnostics;
using Serilog.Core;
using Serilog.Events;

namespace VaniFine;

internal class ElapsedTimeEnricher : ILogEventEnricher
{
    private static readonly Stopwatch _stopwatch = Stopwatch.StartNew();

    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        TimeSpan elapsed = _stopwatch.Elapsed;

        string formattedTime = $"{(int)elapsed.TotalMinutes:D2}:{elapsed.Seconds:D2}.{elapsed.Milliseconds:D3}";

        var property = propertyFactory.CreateProperty("ElapsedTime", formattedTime);
        logEvent.AddPropertyIfAbsent(property);
    }
}