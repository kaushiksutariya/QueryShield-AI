# Architecture

    CLI ─────────────┐
    React editor → API ──→ ISqlAnalyzer → ScriptDom parser → RiskVisitor
                            └──── versioned result + syntax diagnostics

- Core: typed contracts and interface.
- Analyzer: parser and visitor per call; ordered findings with source spans.
- CLI: bounded local input, JSON and optional policy gate.
- API: analysis/health endpoints, request bounds and rate controls. No database, model API, persistence or raw SQL logging.
- Web: API client, source selection, severity filters and export.
- Tests: positive/negative fixtures, deterministic output, parse failures, findings cap, batch locations and input bounds.

This release candidate is intended for trusted local use, not a public multi-tenant service. Future isolation and parser resource hardening must be reviewed before hosting. Optional read-only verification sandbox is deferred.
