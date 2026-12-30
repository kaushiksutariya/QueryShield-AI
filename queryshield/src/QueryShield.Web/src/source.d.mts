export function clampSpan(text: string, span: {offset: number; length: number}): [number, number];
export function reportSummary(result: {parseErrors: unknown[];findingsTruncated:boolean;findings:unknown[]}): string;
