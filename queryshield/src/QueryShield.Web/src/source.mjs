export function clampSpan(text, span) {
  const start = Math.min(text.length, Math.max(0, span.offset));
  return [start, Math.min(text.length, start + Math.max(0, span.length))];
}
export function reportSummary(result) {
  if (result.parseErrors.length) return "Syntax errors — analysis incomplete";
  if (result.findingsTruncated) return "Finding limit reached — analysis incomplete";
  return result.findings.length === 0 ? "No configured risks detected" : "Review required";
}
