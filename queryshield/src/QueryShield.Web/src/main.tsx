import { StrictMode, useRef, useState } from "react";
import { createRoot } from "react-dom/client";
import { clampSpan, reportSummary } from "./source.mjs";
import "./style.css";

type Severity = "Info" | "Low" | "Medium" | "High" | "Critical";
type Span = {line:number;column:number;offset:number;length:number};
type Finding = {ruleId:string;severity:Severity;confidence:string;message:string;span:Span;recommendation:string};
type Report = {schemaVersion:string;score:number|null;findingsTruncated:boolean;parseErrors:{number:number;line:number;column:number;offset:number}[];findings:Finding[]};
const sample = "-- Synthetic sample: review, do not run.\nSELECT TOP (10) * FROM dbo.SampleOrders WITH (NOLOCK);\n\nUPDATE dbo.SampleOrders SET IsArchived = 1;\n\nDELETE FROM dbo.SampleOrders;";
const MAX = 8000;

function App() {
  const [sql,setSql]=useState(sample);
  const [report,setReport]=useState<Report|null>(null);
  const [error,setError]=useState("");
  const [loading,setLoading]=useState(false);
  const [filter,setFilter]=useState<Severity|"All">("All");
  const editor=useRef<HTMLTextAreaElement>(null);
  const input=useRef<HTMLInputElement>(null);
  const generation=useRef(0);
  function changeSql(value:string) {
    generation.current++;
    setSql(value);setReport(null);setError("");setLoading(false);
  }
  async function analyze() {
    const current=++generation.current;
    setLoading(true);setError("");setReport(null);
    try {
      const response=await fetch("/api/v1/analyze",{method:"POST",headers:{"Content-Type":"application/json"},body:JSON.stringify({sql})});
      if (!response.ok) throw new Error(response.status===429?"Too many requests. Wait one minute and retry.":"Analysis failed. Check the API is running and input is valid.");
      const result:Report=await response.json();
      if(current===generation.current) {setReport(result);setFilter("All");}
    } catch(e) {
      if(current===generation.current) setError(e instanceof Error ? e.message : "Unable to analyze SQL.");
    } finally { if(current===generation.current) setLoading(false); }
  }
  async function upload(file?:File) {
    if(!file)return;
    if(file.size>MAX*4){setError("File exceeds the input limit.");return;}
    try {
      const value=await file.text();
      if(value.length>MAX){setError("File exceeds 8,000 characters.");return;}
      changeSql(value);
    } catch { setError("Unable to read this file."); }
    if(input.current) input.current.value="";
  }
  function locate(span:{offset:number;length:number}) {
    const [start,end]=clampSpan(sql,span);
    editor.current?.focus();
    editor.current?.setSelectionRange(start,end);
  }
  function download() {
    if(!report)return;
    const url=URL.createObjectURL(new Blob([JSON.stringify(report,null,2)],{type:"application/json"}));
    const a=document.createElement("a");a.href=url;a.download="queryshield-report.json";a.click();setTimeout(()=>URL.revokeObjectURL(url),1000);
  }
  const findings=report?.findings.filter(f=>filter==="All"||f.severity===filter)??[];
  return <main>
    <header><div className="brand"><span className="logo">Q</span><div><h1>QueryShield AI</h1><p>SQL Server static analysis</p></div></div><a href="https://github.com/kaushiksutariya/QueryShield-AI">GitHub ↗</a></header>
    <section className="intro"><h2>Review SQL before it runs.</h2><p>Check for risky SQL patterns with source-linked findings. Submitted SQL is parsed, never executed. Use synthetic examples; never submit confidential SQL or secrets.</p></section>
    <div className="workspace">
      <section className="panel source-panel">
        <div className="panel-head"><h3>SQL script</h3><div className="actions"><button onClick={()=>changeSql(sample)}>Sample</button><button onClick={()=>input.current?.click()}>Open file</button><input ref={input} hidden type="file" accept=".sql,.txt" onChange={e=>void upload(e.target.files?.[0])}/></div></div>
        <textarea ref={editor} aria-label="SQL script" spellCheck={false} value={sql} onChange={e=>changeSql(e.target.value)} maxLength={MAX}/>
        <div className="panel-foot"><span>{sql.length.toLocaleString()} / {MAX.toLocaleString()} characters</span><button className="primary" disabled={!sql.trim()||loading||sql.length>MAX} onClick={()=>void analyze()}>{loading?"Analyzing…":"Analyze SQL"}</button></div>
        {error&&<p role="alert" className="error">{error}</p>}
      </section>
      <section className="panel results">
        <div className="panel-head"><h3>Analysis results</h3><button disabled={!report} onClick={download}>Export JSON</button></div>
        {report ? <>
          <div className="summary"><span>{reportSummary(report)}</span><strong>{report.score===null?"—":report.score+"/100"}</strong><small>Heuristic score · not a safety guarantee</small></div>
          {report.parseErrors.length>0&&<ul className="error">{report.parseErrors.map((e,i)=><li key={i}><button onClick={()=>locate({offset:e.offset,length:1})}>Syntax error {e.number} · line {e.line}, column {e.column}</button></li>)}</ul>}
          {report.findings.length>0&&<><label className="filter">Severity <select value={filter} onChange={e=>setFilter(e.target.value as Severity|"All")}>{["All","Critical","High","Medium","Low","Info"].map(s=><option key={s}>{s}</option>)}</select></label>
          <div className="findings">{findings.map((f,i)=><article key={f.ruleId+f.span.offset+i}><div className="finding-head"><span className={"severity "+f.severity.toLowerCase()}>{f.severity}</span><button onClick={()=>locate(f.span)}>{f.ruleId} · line {f.span.line}</button></div><h4>{f.message}</h4><p>{f.recommendation}</p><small>{f.confidence}</small></article>)}{findings.length===0&&<p>No findings match this filter.</p>}</div></>}
        </>:<div className="empty"><h4>Ready to analyze</h4><p>Paste a T-SQL script or load the synthetic sample, then select Analyze SQL.</p></div>}
      </section>
    </div>
    <footer>Static review · SQL Server 2022 parser · No database connection · No automatic fixes</footer>
  </main>;
}
createRoot(document.getElementById("root")!).render(<StrictMode><App/></StrictMode>);
