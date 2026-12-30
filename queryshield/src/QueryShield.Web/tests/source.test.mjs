import {test} from "node:test";
import assert from "node:assert/strict";
import {clampSpan,reportSummary} from "../src/source.mjs";
test("source span clamps to input",()=>{assert.deepEqual(clampSpan("hello",{offset:2,length:9}),[2,5]);assert.deepEqual(clampSpan("hey",{offset:-4,length:2}),[0,2]);});
test("parse failure never claims clean result",()=>assert.match(reportSummary({parseErrors:[{}],findings:[],findingsTruncated:false}),/incomplete/));
test("truncated output never claims clean result",()=>assert.match(reportSummary({parseErrors:[],findings:[],findingsTruncated:true}),/incomplete/));
test("zero findings is limited to configured rules",()=>assert.equal(reportSummary({parseErrors:[],findings:[],findingsTruncated:false}),"No configured risks detected"));
test("findings require review",()=>assert.equal(reportSummary({parseErrors:[],findings:[{}],findingsTruncated:false}),"Review required"));
