namespace ChoskyDiag.Reports;

public static class HtmlStyles
{
    public const string ReportCss = """
:root{color-scheme:dark;--bg:#0c1410;--panel:#121d17;--panel-2:#17251d;--line:#26382d;--text:#e4ede7;--dim:#a3b5a9;--accent:#4ade80;--crit:#f87171;--warn:#fbbf24;--info:#7dd3fc}
*{box-sizing:border-box}
html{scroll-behavior:smooth;scroll-padding-top:20px}
body{margin:0;background:var(--bg);color:var(--text);font:15px/1.55 "Segoe UI",system-ui,-apple-system,Roboto,Arial,sans-serif;font-variant-numeric:tabular-nums}
a{color:var(--accent)}
:focus-visible{outline:2px solid var(--accent);outline-offset:2px}
.shell{display:grid;grid-template-columns:190px minmax(0,1fr);max-width:1360px;margin:0 auto}
.side-nav{position:sticky;top:0;align-self:start;height:100vh;padding:28px 12px;border-right:1px solid var(--line)}
.side-nav strong{display:block;padding:0 12px 14px;font-size:18px}
.side-nav a{display:block;color:var(--dim);text-decoration:none;border-radius:6px;padding:7px 12px}
.side-nav a:hover,.topnav a:hover{background:var(--panel-2);color:var(--text)}
main{padding:28px 32px 64px;min-width:0}
h1{margin:0 0 4px;font-size:30px;line-height:1.2}
h2{margin:40px 0 14px;font-size:21px;line-height:1.3}
h3{margin:22px 0 8px;font-size:16px}
p{margin:6px 0}
.muted,.small,.section-note{color:var(--dim)}
.small{font-size:13px}
.lead{font-size:17px;max-width:70ch}
.topnav{display:none}
.hero{display:grid;grid-template-columns:150px minmax(0,1fr);gap:28px;align-items:center;margin:0 0 24px}
.gauge{width:150px;height:150px;border-radius:50%;display:grid;place-items:center;background:conic-gradient(var(--accent) calc(var(--score)*1%),var(--line) 0)}
.gauge::before{content:attr(data-score);width:118px;height:118px;border-radius:50%;background:var(--bg);display:grid;place-items:center;font-size:25px;font-weight:700}
.grid,.metrics-row,.twocol,.evidence-grid{display:grid;gap:12px;margin:14px 0}
.grid{grid-template-columns:repeat(auto-fit,minmax(200px,1fr))}
.metrics-row{grid-template-columns:repeat(auto-fit,minmax(280px,1fr))}
.twocol,.evidence-grid{grid-template-columns:repeat(auto-fit,minmax(270px,1fr))}
.card,.metric,.suspect-card,.plan-step{background:var(--panel);border:1px solid var(--line);border-radius:8px;padding:14px 16px}
.suspect-card,.plan-step{margin:12px 0}
.card strong,.metric strong{display:block;font-size:13px;font-weight:600;color:var(--dim)}
.card span{font-size:19px;font-weight:600;overflow-wrap:anywhere}
.metric span{display:block;font-size:20px;font-weight:600;margin:2px 0 10px;overflow-wrap:anywhere}
.metric p{color:var(--dim);font-size:14px}
.metric small{display:block;color:var(--dim)}
.issue{padding:10px 14px;border-left:4px solid var(--line);margin:8px 0;background:var(--panel);border-radius:0 6px 6px 0}
.issue strong{margin-right:6px}
.Critical,.sev-critical{border-color:var(--crit)}
.Warning,.sev-warning{border-color:var(--warn)}
.Info,.sev-info{border-color:var(--info)}
.Ok,.sev-ok{border-color:var(--accent)}
table{display:block;overflow-x:auto;width:100%;border-collapse:collapse;margin:10px 0}
th,td{text-align:left;padding:8px 14px 8px 0;border-bottom:1px solid var(--line);font-size:14px;vertical-align:top}
th{color:var(--dim);font-weight:600;white-space:nowrap}
code{background:var(--panel-2);padding:2px 5px;border-radius:4px;overflow-wrap:anywhere}
.bar{height:8px;background:var(--line);border-radius:4px;overflow:hidden}
.bar>i{display:block;height:100%;border-radius:4px;background:var(--accent)}
.bar.warn>i{background:var(--warn)}
.bar.crit>i{background:var(--crit)}
.chart-row{display:grid;grid-template-columns:140px minmax(0,1fr) 64px;gap:14px;align-items:center;margin:10px 0}
.chart-row b{text-align:right;font-weight:600}
.donut{width:48px;height:48px;border-radius:50%;background:conic-gradient(var(--accent) calc(var(--pct)*1%),var(--line) 0)}
.storage-pie{width:92px;height:92px;border-radius:50%;display:grid;place-items:center}
.storage-pie span{width:60px;height:60px;border-radius:50%;display:grid;place-items:center;background:var(--panel);font-size:16px;font-weight:700}
.timeline{border-left:2px solid var(--line);margin:10px 0 0 8px;padding-left:18px}
.timeline div{margin:12px 0}
.pill,.badge{display:inline-block;border:1px solid var(--line);border-radius:5px;padding:2px 8px;margin:0 4px 4px 0;font-size:13px;color:var(--dim)}
.badge.sev-critical{color:var(--crit);border-color:var(--crit)}
.badge.sev-warning{color:var(--warn);border-color:var(--warn)}
.badge.sev-info{color:var(--info);border-color:var(--info)}
.badge.sev-ok{color:var(--accent);border-color:var(--accent)}
.rank{font-size:18px}
.cta{border-color:var(--warn)}
.plan-step{display:grid;grid-template-columns:32px minmax(0,1fr);gap:16px}
.plan-step h3{margin-top:4px;font-size:18px}
.step-index{width:32px;height:32px;border-radius:50%;display:grid;place-items:center;background:var(--accent);color:#06130c;font-weight:700}
.compact{margin:8px 0;padding-left:20px}
.compact li{margin:4px 0}
details{margin:12px 0;border:1px solid var(--line);border-radius:8px;padding:10px 14px}
summary{cursor:pointer;font-weight:600}
.copy-btn{font:inherit;font-size:12px;border:1px solid var(--line);background:transparent;color:var(--dim);border-radius:5px;padding:1px 7px;margin-left:6px;cursor:pointer}
.copy-btn:hover{color:var(--text);border-color:var(--dim)}
.back-top{position:fixed;right:18px;bottom:18px;background:var(--panel-2);border:1px solid var(--line);color:var(--text);text-decoration:none;border-radius:6px;padding:8px 12px}
@media(max-width:900px){.shell{display:block}.side-nav{display:none}main{padding:0 16px 56px}.topnav{position:sticky;top:0;z-index:10;display:flex;gap:4px;overflow-x:auto;background:var(--bg);border-bottom:1px solid var(--line);margin:0 -16px 20px;padding:8px 12px}.topnav a{color:var(--dim);text-decoration:none;white-space:nowrap;padding:6px 10px;border-radius:6px}html{scroll-padding-top:60px}}
@media(max-width:640px){.hero{grid-template-columns:1fr;gap:16px}.chart-row{grid-template-columns:110px minmax(0,1fr) 58px}.plan-step{grid-template-columns:1fr}}
@media(prefers-reduced-motion:reduce){html{scroll-behavior:auto}}
@media print{:root{color-scheme:light;--bg:#fff;--panel:#fff;--panel-2:#f3f4f6;--line:#cbd5d0;--text:#111;--dim:#444;--accent:#15803d;--crit:#b91c1c;--warn:#92400e;--info:#075985}.side-nav,.topnav,.back-top,.copy-btn{display:none}.shell{display:block}.card,.metric,.plan-step,.suspect-card{break-inside:avoid}}
""";
}
