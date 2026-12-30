using QueryShield.Analyzer;
using QueryShield.Core;
using Xunit;
namespace QueryShield.UnitTests;

public sealed class AnalyzerTests
{
    private readonly SqlAnalyzer analyzer = new();

    [Theory]
    [InlineData("QS001", "UPDATE dbo.T SET X = 1;", "UPDATE dbo.T SET X = 1 WHERE Id = 2;")]
    [InlineData("QS002", "DELETE FROM dbo.T;", "DELETE FROM dbo.T WHERE Id = 1;")]
    [InlineData("QS003", "TRUNCATE TABLE dbo.T;", "DELETE FROM dbo.T WHERE Id = 1;")]
    [InlineData("QS004", "DROP TABLE dbo.T;", "DROP VIEW dbo.V;")]
    [InlineData("QS005", "SELECT * FROM dbo.T;", "SELECT COUNT(*) FROM dbo.T;")]
    [InlineData("QS006", "SELECT TOP (1) Id FROM dbo.T;", "SELECT TOP (1) Id FROM dbo.T ORDER BY Id;")]
    [InlineData("QS007", "SELECT Id FROM dbo.T WITH (NOLOCK);", "SELECT Id FROM dbo.T WITH (READCOMMITTED);")]
    [InlineData("QS008", "INSERT INTO dbo.T VALUES (1);", "INSERT INTO dbo.T(Id) VALUES (1);")]
    [InlineData("QS009", "SELECT a.Id FROM dbo.A a CROSS JOIN dbo.B b;", "SELECT a.Id FROM dbo.A a JOIN dbo.B b ON a.Id=b.Id;")]
    [InlineData("QS010", "EXEC(N'SELECT 1');", "EXEC dbo.SafeProcedure;")]
    public void EachRuleHasPositiveAndNegativeFixtures(string rule, string hit, string miss)
    {
        var positive = analyzer.Analyze(hit);
        var negative = analyzer.Analyze(miss);
        Assert.Empty(positive.ParseErrors);
        Assert.Empty(negative.ParseErrors);
        Assert.Contains(positive.Findings, f => f.RuleId == rule);
        Assert.DoesNotContain(negative.Findings, f => f.RuleId == rule);
    }

    [Fact] public void CommentsAndStringLiteralsAreNotTreatedAsStatements()
        => Assert.Empty(analyzer.Analyze("/* DELETE FROM dbo.T; */ SELECT 'DROP TABLE dbo.T;';").Findings);
    [Fact] public void ParseFailureDoesNotReturnAFalseSafetyScore()
    {
        var result = analyzer.Analyze("SELECT FROM;");
        Assert.NotEmpty(result.ParseErrors);
        Assert.Null(result.Score);
        Assert.Empty(result.Findings);
    }
    [Fact] public void BatchesAndLocationsArePreserved()
    {
        var result = analyzer.Analyze("SELECT 1;\nGO\nDELETE FROM dbo.T;");
        var finding = Assert.Single(result.Findings);
        Assert.Equal("QS002", finding.RuleId);
        Assert.Equal(3, finding.Span.Line);
        Assert.Equal(1, finding.Span.Column);
    }
    [Fact] public void DeterministicOutputAndWeightedScore()
    {
        const string sql = "SELECT * FROM dbo.T; DELETE FROM dbo.T;";
        var first = analyzer.Analyze(sql);
        var second = analyzer.Analyze(sql);
        Assert.Equal(76, first.Score);
        Assert.Equal(first.Findings.ToArray(), second.Findings.ToArray());
    }
    [Fact] public void ExcessiveFindingsNeverProduceAScore()
    {
        var result = analyzer.Analyze(string.Concat(Enumerable.Repeat("SELECT * FROM dbo.T;\n", 501)));
        Assert.True(result.FindingsTruncated);
        Assert.Null(result.Score);
        Assert.Equal(SqlAnalyzer.MaxFindings, result.Findings.Count);
    }
    [Fact] public void InvalidInputIsRejected()
    {
        Assert.Throws<ArgumentException>(() => analyzer.Analyze(" "));
        Assert.Throws<ArgumentException>(() => analyzer.Analyze(new string('x', SqlAnalyzer.MaxSqlLength + 1)));
    }
    [Fact] public void FilterIsNotAProofOfSafety()
    {
        // Static rule checks presence, not logical selectivity. Known limitation.
        Assert.DoesNotContain(analyzer.Analyze("DELETE FROM dbo.T WHERE 1=1;").Findings,f => f.RuleId == "QS002");
    }
}
