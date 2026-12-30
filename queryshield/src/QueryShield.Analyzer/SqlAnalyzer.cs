using Microsoft.SqlServer.TransactSql.ScriptDom;
using QueryShield.Core;

namespace QueryShield.Analyzer;

public sealed class SqlAnalyzer : ISqlAnalyzer
{
    public const int MaxSqlLength = 64_000;
    public const int MaxFindings = 500;

    public AnalysisResult Analyze(string sql)
    {
        ArgumentNullException.ThrowIfNull(sql);
        if (string.IsNullOrWhiteSpace(sql) || sql.Length > MaxSqlLength)
            throw new ArgumentException($"SQL must contain 1–{MaxSqlLength} non-blank characters.", nameof(sql));

        // Each invocation gets a parser and visitor: no shared mutable parse state.
        var parser = new TSql160Parser(initialQuotedIdentifiers: true);
        using var reader = new StringReader(sql);
        var ast = parser.Parse(reader, out var errors);
        if (errors.Count != 0)
            return new("1", null, false, errors.Select(e =>
                new SyntaxDiagnostic(e.Number, e.Line, e.Column, e.Offset)).ToArray(), []);

        var visitor = new RiskVisitor();
        ast.Accept(visitor);
        var findings = visitor.Findings.OrderBy(f => f.Span.Offset)
            .ThenBy(f => f.RuleId, StringComparer.Ordinal).ToArray();
        var score = Math.Max(0, 100 - findings.Sum(f => Weight(f.Severity)));
        return new("1", visitor.Truncated ? null : score, visitor.Truncated, [], findings);
    }

    private static int Weight(Severity severity) => severity switch
    {
        Severity.Critical => 35, Severity.High => 20, Severity.Medium => 10,
        Severity.Low => 4, _ => 0
    };

    private sealed class RiskVisitor : TSqlFragmentVisitor
    {
        public List<Finding> Findings { get; } = [];
        public bool Truncated { get; private set; }

        private void Add(TSqlFragment node, string id, Severity severity, string confidence,
            string message, string recommendation)
        {
            if (Findings.Count >= MaxFindings) { Truncated = true; return; }
            Findings.Add(new(id, severity, confidence, message,
                new(node.StartLine, node.StartColumn, node.StartOffset, node.FragmentLength),
                recommendation));
        }

        public override void ExplicitVisit(UpdateStatement node)
        {
            if (node.UpdateSpecification.WhereClause is null)
                Add(node, "QS001", Severity.High, "Pattern",
                    "UPDATE has no explicit WHERE clause; rows may be updated broadly.",
                    "Confirm intended keys and affected-row count; joins and TOP may limit scope.");
            base.ExplicitVisit(node);
        }
        public override void ExplicitVisit(DeleteStatement node)
        {
            if (node.DeleteSpecification.WhereClause is null)
                Add(node, "QS002", Severity.High, "Pattern",
                    "DELETE has no explicit WHERE clause.",
                    "Review target keys and run a matching read-only preview; confirm recovery.");
            base.ExplicitVisit(node);
        }
        public override void ExplicitVisit(TruncateTableStatement node)
        {
            Add(node, "QS003", Severity.Critical, "Pattern", "TRUNCATE TABLE removes all rows or specified partitions.",
                "Confirm environment, partition scope, dependencies and a verified recovery plan.");
            base.ExplicitVisit(node);
        }
        public override void ExplicitVisit(DropTableStatement node)
        {
            Add(node, "QS004", Severity.Critical, "Pattern", "DROP TABLE removes a table object.",
                "Review dependent objects, environment, backup and rollback plan before migration.");
            base.ExplicitVisit(node);
        }
        public override void ExplicitVisit(SelectStarExpression node)
        {
            Add(node, "QS005", Severity.Low, "Context-dependent",
                "Wildcard projection couples output to the current schema.",
                "Use an explicit column list where consumers require stable shape or minimal data.");
            base.ExplicitVisit(node);
        }
        public override void ExplicitVisit(QuerySpecification node)
        {
            if (node.TopRowFilter is not null && node.OrderByClause is null)
                Add(node.TopRowFilter, "QS006", Severity.Medium, "Context-dependent",
                    "TOP has no ORDER BY on its query specification; chosen rows may vary.",
                    "Add an order that matches the intended selection, including tie-breakers if required.");
            base.ExplicitVisit(node);
        }
        public override void ExplicitVisit(TableHint node)
        {
            if (node.HintKind == TableHintKind.NoLock)
                Add(node, "QS007", Severity.Medium, "Context-dependent",
                    "NOLOCK permits inconsistent reads, including uncommitted data.",
                    "Evaluate correct isolation with the DBA; do not remove hints blindly.");
            base.ExplicitVisit(node);
        }
        public override void ExplicitVisit(InsertSpecification node)
        {
            if (node.Columns.Count == 0 && (node.InsertSource is ValuesInsertSource or SelectInsertSource))
                Add(node, "QS008", Severity.Medium, "Context-dependent",
                    "INSERT omits an explicit destination column list.",
                    "Specify intended writable columns to reduce dependence on table column order.");
            base.ExplicitVisit(node);
        }
        public override void ExplicitVisit(UnqualifiedJoin node)
        {
            if (node.UnqualifiedJoinType == UnqualifiedJoinType.CrossJoin)
                Add(node, "QS009", Severity.Medium, "Context-dependent",
                    "Explicit CROSS JOIN can multiply input row counts.",
                    "Confirm the expected Cartesian product and input cardinalities.");
            base.ExplicitVisit(node);
        }
        public override void ExplicitVisit(ExecutableStringList node)
        {
            Add(node, "QS010", Severity.Medium, "Context-dependent",
                "Dynamic SQL text passed to EXEC is not inspected as a resolved query.",
                "Review input provenance; parameterize values and validate identifiers when needed.");
            base.ExplicitVisit(node);
        }
    }
}
