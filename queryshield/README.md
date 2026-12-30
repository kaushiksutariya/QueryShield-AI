# QueryShield AI

**Review SQL Server scripts before execution.**

QueryShield AI is a local-first, deterministic T-SQL static analyzer for developers and database teams reviewing queries, stored procedures and migrations. It uses Microsoft's SQL Server ScriptDom parser instead of keyword matching. It never connects to a database or executes submitted SQL. No AI API key or paid service is required.

> **Status:** v0.1.0 release candidate. Source for the engine, CLI, API, UI and tests is implemented. The .NET and React builds must pass CI before a release is published. No production-readiness or adoption claim is made.

## Why it exists

An unintended broad update, delete, unstable result shape or permissive read hint can cause expensive review and recovery work. QueryShield identifies selected patterns early, provides source locations and review suggestions, and supports repeatable local review. It complements human review and database testing.

## Features

- Ten versioned T-SQL rules with evidence category, severity and source spans.
- ASP.NET Core API, React/TypeScript editor, severity filtering and JSON export.
- CLI accepts a local file or standard input; optional high-risk CI gate.
- SQL Server 2022 dialect, including script batches.
- Syntax diagnostics separate from rule findings.
- Synthetic examples, xUnit fixtures, frontend helper tests and a CI configuration.

[Rule catalog](docs/rules.md) · [Architecture](docs/architecture.md) · [Contributing](CONTRIBUTING.md) · [Security](SECURITY.md)

## Quick start

Install the .NET 10 SDK, Node.js 22+ and npm. From the repository root:

    dotnet restore QueryShield.sln
    dotnet build QueryShield.sln --no-restore
    dotnet test QueryShield.sln --no-build

Analyze a synthetic script without a server:

    dotnet run --project src/QueryShield.Cli -- examples/risky.sql --fail-on-high

CLI exit codes: **0** completed; **1** completed with high/critical findings when gating is enabled; **2** invalid input, parse failure, truncated findings or I/O error. JSON goes to stdout.

Start the local API:

    dotnet run --project src/QueryShield.Api -- --urls http://localhost:5188

In another terminal:

    cd src/QueryShield.Web
    npm install
    npm test
    npm run dev

Open http://127.0.0.1:5173. Vite proxies API requests to the local API. The frontend does not fabricate findings if the API is unavailable.

The web package pins direct dependencies; generate, review and commit package-lock.json after the first successful networked install, then use npm ci.

## API

POST /api/v1/analyze with JSON:

    {"sql":"UPDATE dbo.SampleOrders SET IsArchived = 1;"}

Result includes schemaVersion, nullable score, findingsTruncated, parseErrors and findings. Each finding has a stable rule ID, severity, confidence category, source span, message and recommendation. Line/column are 1-based; offset is 0-based in UTF-16 units.

GET /api/v1/health returns a basic health response.

## Limits and safety

- Static analysis only; no actual affected rows, permissions, execution plans or schema validation.
- SQL input limit: 64,000 UTF-16 units; findings cap: 500. Incomplete/invalid analysis is not scored.
- A score is a rule-weighted heuristic, not a safety guarantee; a WHERE clause can still match every row.
- Some dynamic SQL is identified, not recursively resolved or proven injectable.
- Do not expose the local API to untrusted public traffic; request limits and rate limiting are only basic safeguards.

## Contribute

Report a false positive, false negative or bug with a minimal synthetic SQL example, rule ID and expected result. Never share employer queries, credentials or customer data. Contributions adding regression tests and documenting limitations are welcome.

## License

MIT license for the QueryShield source in this directory only. Existing portfolio files outside this directory are not relicensed.
