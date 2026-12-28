# SensorMonitoring

A sensor monitoring backend application built with C# and .NET.

## Overview

SensorMonitoring is a backend project focused on ingesting sensor data, validating readings, evaluating configurable monitoring rules, and detecting alerts.

The project is being developed with an emphasis on clean architecture, maintainability, separation of concerns, and reliable data processing.

## Planned Capabilities

The project aims to support the following capabilities:

- Sensor data ingestion and validation
- Physical range validation
- Configurable rule evaluation
- Stateful rule evaluation for sustained conditions
- Alert detection and cooldown handling
- Persistent data storage
- Time-based data aggregation
- Idempotent processing and duplicate detection

These capabilities represent the project's development goals and will be documented as implemented and verified.

## Technology Stack

- C#
- .NET 10
- ASP.NET Core
- SQLite
- xUnit

## Project Structure

The solution will follow a layered architecture with separate projects for:

- **API:** Application entry point and HTTP endpoints
- **Application:** Use cases and application orchestration
- **Domain:** Core business models and domain rules
- **Infrastructure:** External dependencies and persistence implementations
- **UnitTests:** Automated unit tests

## Getting Started

Setup, configuration, and execution instructions will be added as the project develops.

## License

No license has been selected yet.