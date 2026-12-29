using SensorMonitoring.Application.Aggregation;
using SensorMonitoring.Application.Ingestion;
using SensorMonitoring.Application.Processing;
using SensorMonitoring.Application.Readings;
using SensorMonitoring.Application.Rules;
using SensorMonitoring.Application.Storage;
using SensorMonitoring.Domain.Readings;
using SensorMonitoring.Domain.Rules;
using SensorMonitoring.Infrastructure.Sources;
using SensorMonitoring.Infrastructure.Storage;

if (args.Length != 2)
{
    Console.Error.WriteLine("Usage: <readings.jsonl> <rules.json>");
    return;
}

var readingsPath = Path.GetFullPath(args[0]);
var rulesPath = Path.GetFullPath(args[1]);

var builder = WebApplication.CreateBuilder();

builder.Services.AddOpenApi();

var dbPath = Path.Combine(
    Path.GetDirectoryName(readingsPath)!,
    "sensor.db");

var store = new SqliteProcessingStore($"Data Source={dbPath}");
var sustained = new SustainedAboveOperator(TimeSpan.FromSeconds(30));

builder.Services
    .AddSingleton(new PhysicalRangePolicy(new Dictionary<string, MetricRange>
    {
        ["temperature"] = new(-50, 200),
        ["pressure"] = new(0, 100),
        ["vibration"] = new(-100, 100)
    }))
    .AddSingleton<ReadingValidator>()
    .AddSingleton<IngestionPipeline>()
    .AddSingleton(new RuleEvaluator(StandardOperators.All))
    .AddSingleton(new AlertDetector([sustained], TimeSpan.FromMinutes(5)))
    .AddSingleton<IProcessingStore>(store)
    .AddSingleton<IAcceptableReadingQuery>(store)
    .AddSingleton<ProcessingService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

var signatures = StandardOperators.All.ToDictionary(
    o => o.Name,
    o => o.RequiredParameters,
    StringComparer.OrdinalIgnoreCase);

signatures[sustained.Name] = sustained.RequiredParameters;

var rules = JsonRuleLoader.Load(rulesPath);
new RuleSetValidator(signatures).Validate(rules);

var report = await app.Services.GetRequiredService<ProcessingService>()
    .RunAsync(new JsonlReadingSource(readingsPath), rules);

Console.WriteLine($"""
    Total lines read:      {report.TotalLines}
    Parsed readings:       {report.Parsed}
    Stored readings:       {report.Stored} (new: {report.NewlyStored})
    Duplicates removed:    {report.Duplicates}
    Duplicates conflict:   {report.ConflictingDuplicates}
    Invalid rejected:      {report.Invalid}
    Rules loaded:          {report.Rules}
    Rule evaluations:      {report.Evaluations}
    Acceptable:            {report.Acceptable}
    Unacceptable:          {report.Unacceptable}
    Rule violations:       {report.Violations}
    Alerts generated:      {report.Alerts} (new: {report.NewAlerts})
    """);

app.MapGet("/api/aggregates", async (
    string deviceId,
    string metric,
    DateTimeOffset from,
    DateTimeOffset to,
    int bucketSeconds,
    IAcceptableReadingQuery query,
    CancellationToken ct) =>
{
    if (from >= to || bucketSeconds <= 0)
        return Results.BadRequest(
            "from must be before to, and bucketSeconds positive");

    var points = await query.GetAsync(
        deviceId.Trim(),
        metric.Trim().ToLowerInvariant(),
        from,
        to,
        ct);

    return Results.Ok(Aggregator.Aggregate(
        points,
        from,
        to,
        TimeSpan.FromSeconds(bucketSeconds)));
})
.WithName("GetAggregates");

await app.RunAsync();
