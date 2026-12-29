# SensorMonitoring

A sensor monitoring backend built with **C# and .NET 10**.

The application ingests sensor readings, validates data, evaluates configurable monitoring rules, detects alerts, and stores processing results in SQLite.

## Features

- JSONL-based sensor data ingestion.
- Reading validation and physical range checks.
- Duplicate and conflicting duplicate detection.
- Idempotent data persistence using SQLite.
- Configurable rule engine with comparison operators.
- Stateful `SustainedAbove` rule and alert detection.
- Transactional storage of readings, violations, and alerts.
- Time-based aggregation of acceptable readings.
- ASP.NET Core HTTP API.
- Automated tests with xUnit.

## Architecture

The solution follows a layered architecture inspired by Clean Architecture.

| Project | Responsibility |
|---|---|
| **Domain** | Business models and rules. |
| **Application** | Use cases and processing orchestration. |
| **Infrastructure** | JSON file sources and SQLite persistence. |
| **API** | Dependency injection and HTTP endpoints. |
| **UnitTests** | Automated tests. |

## Technology Stack

- C# / .NET 10
- ASP.NET Core Minimal APIs
- SQLite
- JSON / JSONL
- OpenAPI
- xUnit

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- Git

### Clone

```bash
git clone https://github.com/yektadar/SensorMonitoring.git
cd SensorMonitoring
```

### Build

```bash
dotnet build SensorMonitoring.slnx
```

### Test

```bash
dotnet test SensorMonitoring.slnx
```

### Run

```bash
dotnet run --project src/SensorMonitoring.Api -- data/readings.jsonl data/rules.json
```

The application processes the input file, prints a processing report, and then starts the HTTP API.

The SQLite database (`sensor.db`) is created in the readings file directory.

## API

### GET `/api/aggregates`

Returns time-based aggregates of acceptable sensor readings.

**Query Parameters:**

- `deviceId`: Sensor device identifier.
- `metric`: Metric name.
- `from`: Start of the time range.
- `to`: End of the time range.
- `bucketSeconds`: Aggregation bucket duration in seconds.

Example:

```http
GET /api/aggregates?deviceId=FAN-03&metric=temperature&from=2025-06-01T00:00:00Z&to=2025-06-02T00:00:00Z&bucketSeconds=60
```

In Development, the OpenAPI document is available at `/openapi/v1.json`.

## Implementation Notes

- Ingestion currently runs once during application startup.
- Stateful rule and cooldown state are not persisted across application restarts.
- Metric ranges and alert settings are configured in the API composition root.

## License

No license has been selected yet.