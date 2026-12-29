
using Microsoft.Extensions.Logging;
using SensorMonitoring.Application.Ingestion;
using SensorMonitoring.Application.Storage;
using SensorMonitoring.Domain.Rules;

namespace SensorMonitoring.Application.Processing;

public sealed record ProcessingReport(
    int TotalLines, int Parsed, int Stored, int NewlyStored, int Duplicates, int ConflictingDuplicates, int Invalid,
    int Rules, int Evaluations, int Acceptable, int Unacceptable,
    int Violations, int Alerts, int NewAlerts);

public sealed class ProcessingService(
    IngestionPipeline pipeline,
    RuleEvaluator evaluator,
    AlertDetector detector,
    IProcessingStore store,
    ILogger<ProcessingService> logger)
{
    public async Task<ProcessingReport> RunAsync(
        IReadingSource source,
        IReadOnlyList<Rule> rules,
        CancellationToken ct = default)
    {
        var input = await pipeline.RunAsync(source, ct);

        var selection = await store.SelectNewReadingsAsync(
            input.Readings, ct);

        var readings = selection.NewReadings;

        var results = readings
            .Select(r => evaluator.Evaluate(r, rules))
            .ToList();

        var alerts = detector.Detect(readings, rules, (ruleId, e, suppressed) =>
            logger.LogInformation(
                "Rule {Rule}: episode {Start:O} to {End:O}, suppressed={Suppressed}",
                ruleId, e.Start, e.End, suppressed));

        foreach (var alert in alerts)
        {
            logger.LogWarning(
                "Alert {Rule} on {Device} at {Start:O}",
                alert.RuleId, alert.DeviceId, alert.StartTs);
        }

        var saved = await store.SaveAsync(results, alerts, ct);

        var acceptable = results.Count(r => r.IsAcceptable);

        return new(
            input.TotalLines,
            input.Parsed,
            results.Count,
            saved.Readings,
            input.Duplicates + selection.Duplicates + saved.Duplicates,
            input.ConflictingDuplicates + selection.ConflictingDuplicates
                + saved.ConflictingDuplicates,
            input.Invalid,
            rules.Count,
            results.Sum(r => r.Evaluations),
            acceptable,
            results.Count - acceptable,
            results.Sum(r => r.Violations.Count),
            alerts.Count,
            saved.Alerts);
    }
}
