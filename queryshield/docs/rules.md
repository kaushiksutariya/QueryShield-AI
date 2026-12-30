# Rule catalog (schema version 1)

These are review signals, not automatic fixes or proof of defects. Pattern means the AST establishes the described syntax, not the runtime outcome; context-dependent needs additional evidence.

| Rule | Severity | Pattern | Qualification |
|---|---|---|---|
| QS001 | High | UPDATE without WHERE | Joined targets and TOP can restrict scope. |
| QS002 | High | DELETE without WHERE | Joined targets and TOP can restrict scope. |
| QS003 | Critical | TRUNCATE TABLE | Can be intentional; partition and transaction context matter. |
| QS004 | Critical | DROP TABLE | May be an intended migration or temporary object cleanup. |
| QS005 | Low | SELECT projection wildcard | Useful for exploration; COUNT(*) is not this projection. |
| QS006 | Medium | TOP without its own ORDER BY | Outer ordering, query shape and ties need human review. |
| QS007 | Medium | NOLOCK table hint | Isolation requirements depend on workload. |
| QS008 | Medium | INSERT with values/select but without explicit columns | Default-value statements and fixed schemas may be intentional. |
| QS009 | Medium | Explicit CROSS JOIN | Cartesian products can be required; comma joins not covered. |
| QS010 | Medium | Dynamic SQL EXEC string list | Not proof of injection; does not resolve general dynamic SQL or all sp_executesql flows. |

## Score

Start at 100 and subtract 35 per Critical, 20 per High, 10 per Medium, 4 per Low, 0 per Info; floor is zero. Repeated findings count separately. Score is null on parse failure or exceeded finding cap. Only compare scores within the same rule version.

## Coverage limits

No schema awareness, full data-flow analysis, optimizer cost estimates, selectivity proof, transaction correctness proof, or support beyond SQL Server 2022 parser syntax. DELETE FROM dbo.T WHERE 1=1 is not flagged by QS002 because that rule checks only for the presence of WHERE. Review predicates and affected keys before executing any write.
