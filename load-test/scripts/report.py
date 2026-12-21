#!/usr/bin/env python3
"""Build a self-contained HTML report from load-test result directories.

Reads results/<run>/summary.json, meta.txt, db-stats.csv and container-stats.csv
and writes results/report.html with no external dependencies.
"""

from __future__ import annotations

import argparse
import csv
import html
import json
import re
import sys
from datetime import datetime
from pathlib import Path
from statistics import mean

ROOT = Path(__file__).resolve().parent.parent
DEFAULT_RESULTS = ROOT / "results"

ENDPOINTS = [
    ("list_tracked_resources_duration", "list resources"),
    ("get_tracked_resource_duration", "get resource"),
    ("list_observations_duration", "list observations"),
    ("get_templates_duration", "templates"),
    ("create_tracked_resource_duration", "create resource"),
]
SERVICE_ORDER = ["postgres0", "postgres1", "postgres2", "core-api", "collector", "target", "k6"]
PALETTE = ["#4cc9f0", "#f72585", "#f9c74f", "#43aa8b", "#9b5de5", "#ff8c42", "#90be6d"]


def read_meta(path: Path) -> dict[str, str]:
    meta: dict[str, str] = {}
    if not path.exists():
        return meta
    for line in path.read_text(encoding="utf-8").splitlines():
        if "=" in line:
            key, value = line.split("=", 1)
            meta[key.strip()] = value.strip()
    return meta


def as_int(value: str | None, default: int = 0) -> int:
    try:
        return int(float(value))  # type: ignore[arg-type]
    except (TypeError, ValueError):
        return default


def as_float(value: str | None, default: float = 0.0) -> float:
    try:
        return float(value)  # type: ignore[arg-type]
    except (TypeError, ValueError):
        return default


def parse_ts(value: str) -> datetime:
    return datetime.fromisoformat(value.replace("Z", "+00:00"))


def parse_db_stats(path: Path) -> dict:
    if not path.exists():
        return {"nodes": {}, "max_replay_lag_ms": 0, "samples": 0}

    rows: list[dict[str, str]] = []
    with path.open(newline="", encoding="utf-8") as handle:
        for row in csv.DictReader(handle):
            if row.get("node") and row.get("timestamp"):
                rows.append(row)

    by_node: dict[str, list[dict[str, str]]] = {}
    for row in rows:
        by_node.setdefault(row["node"], []).append(row)

    nodes: dict[str, dict] = {}
    max_replay_lag = 0
    for node, items in by_node.items():
        items.sort(key=lambda row: row["timestamp"])
        if not items:
            continue
        max_replay_lag = max(
            max_replay_lag,
            max(as_int(item.get("replay_lag_ms")) for item in items),
        )
        first, last = items[0], items[-1]
        t0, t1 = parse_ts(first["timestamp"]), parse_ts(last["timestamp"])
        elapsed = max((t1 - t0).total_seconds(), 1e-9)
        commits = max(0, as_int(last.get("xact_commit")) - as_int(first.get("xact_commit")))
        inserts = max(0, as_int(last.get("tup_inserted")) - as_int(first.get("tup_inserted")))
        updates = max(0, as_int(last.get("tup_updated")) - as_int(first.get("tup_updated")))

        points = []
        for previous, current in zip(items, items[1:]):
            pt, ct = parse_ts(previous["timestamp"]), parse_ts(current["timestamp"])
            dt = max((ct - pt).total_seconds(), 1e-9)
            delta = max(0, as_int(current.get("xact_commit")) - as_int(previous.get("xact_commit")))
            points.append(
                {
                    "x": round((ct - t0).total_seconds(), 2),
                    "y": round(delta / dt, 2),
                }
            )

        lag_points = []
        for item in items:
            lag_points.append(
                {
                    "x": round((parse_ts(item["timestamp"]) - t0).total_seconds(), 2),
                    "y": as_int(item.get("replay_lag_ms")),
                }
            )

        nodes[node] = {
            "commits": commits,
            "inserts": inserts,
            "updates": updates,
            "elapsed_seconds": round(elapsed, 2),
            "commits_per_sec": round(commits / elapsed, 2),
            "inserts_per_sec": round(inserts / elapsed, 2),
            "updates_per_sec": round(updates / elapsed, 2),
            "commit_points": points,
            "lag_points": lag_points,
        }

    return {"nodes": nodes, "max_replay_lag_ms": max_replay_lag, "samples": len(rows)}


def service_name(container: str) -> str:
    name = container
    prefix = "web-observer-load-test-"
    if name.startswith(prefix):
        name = name[len(prefix) :]
    if name.startswith("k6"):
        return "k6"
    return re.sub(r"-\d+$", "", name)


def parse_container_stats(path: Path) -> dict:
    if not path.exists():
        return {"services": {}, "samples": 0}

    rows: list[dict[str, str]] = []
    with path.open(newline="", encoding="utf-8") as handle:
        for row in csv.DictReader(handle):
            if row.get("container") and row.get("timestamp"):
                rows.append(row)

    services: dict[str, list[float]] = {}
    counters: dict[str, list[dict]] = {}
    for row in rows:
        service = service_name(row["container"])
        cpu = as_float((row.get("cpu_percent") or "").replace("%", ""))
        services.setdefault(service, []).append(cpu)
        throttle = row.get("throttled_usec")
        if throttle not in (None, ""):
            counters.setdefault(service, []).append(
                {
                    "timestamp": parse_ts(row["timestamp"]),
                    "nr_periods": as_int(row.get("nr_periods")),
                    "nr_throttled": as_int(row.get("nr_throttled")),
                    "throttled_usec": as_int(throttle),
                }
            )

    start = min((parse_ts(row["timestamp"]) for row in rows), default=None)
    points: dict[str, list[dict]] = {}
    for row in rows:
        service = service_name(row["container"])
        points.setdefault(service, []).append(
            {
                "x": round((parse_ts(row["timestamp"]) - start).total_seconds(), 2),
                "y": round(as_float((row.get("cpu_percent") or "").replace("%", "")), 2),
            }
        )

    throttle_info = parse_throttle_counters(counters)

    summary = {
        service: {
            "avg_cpu": round(mean(values), 2) if values else 0,
            "max_cpu": round(max(values), 2) if values else 0,
            "points": points.get(service, []),
            **throttle_info.get(service, {}),
        }
        for service, values in services.items()
    }
    return {"services": summary, "samples": len(rows)}


def parse_throttle_counters(counters: dict[str, list[dict]]) -> dict[str, dict]:
    """Turn cumulative CFS throttling counters into per-run aggregates."""
    result: dict[str, dict] = {}
    for service, items in counters.items():
        items.sort(key=lambda item: item["timestamp"])
        if len(items) < 2:
            continue
        t0, t1 = items[0]["timestamp"], items[-1]["timestamp"]
        elapsed = max((t1 - t0).total_seconds(), 1e-9)
        throttled_usec = 0
        nr_periods = 0
        nr_throttled = 0
        throttle_points = []
        for previous, current in zip(items, items[1:]):
            d_periods = max(0, current["nr_periods"] - previous["nr_periods"])
            d_nr = max(0, current["nr_throttled"] - previous["nr_throttled"])
            d_usec = max(0, current["throttled_usec"] - previous["throttled_usec"])
            throttled_usec += d_usec
            nr_periods += d_periods
            nr_throttled += d_nr
            # Fraction of CFS periods during which the cgroup was throttled.
            period_pct = (d_nr / d_periods * 100) if d_periods else 0.0
            throttle_points.append(
                {
                    "x": round((current["timestamp"] - t0).total_seconds(), 2),
                    "y": round(period_pct, 2),
                }
            )
        result[service] = {
            "throttled_pct": round((nr_throttled / nr_periods * 100) if nr_periods else 0.0, 2),
            "throttled_time_pct": round(throttled_usec / (elapsed * 1_000_000) * 100, 2),
            "throttled_usec": throttled_usec,
            "nr_periods": nr_periods,
            "nr_throttled": nr_throttled,
            "throttle_points": throttle_points,
        }
    return result


def load_run(run_dir: Path) -> dict | None:
    summary_path = run_dir / "summary.json"
    meta_path = run_dir / "meta.txt"
    # meta.txt is written by benchmark runs; smoke/partial dirs are not comparable.
    if not summary_path.exists() or not meta_path.exists():
        return None

    try:
        summary = json.loads(summary_path.read_text(encoding="utf-8"))
    except (OSError, json.JSONDecodeError):
        return None

    meta = read_meta(run_dir / "meta.txt")
    summary_meta = summary.get("meta") or {}
    metrics = summary.get("metrics") or {}

    def values(name: str) -> dict:
        # k6 summary.js already unwraps metric.values, so entries are flat.
        return metrics.get(name) or {}

    duration = values("http_req_duration")
    requests = values("http_reqs")
    failed = values("http_req_failed")

    name = meta.get("name") or summary_meta.get("runName") or run_dir.name
    endpoints = {}
    for metric, label in ENDPOINTS:
        if metric in metrics:
            endpoints[label] = values(metric)

    return {
        "dir": run_dir.name,
        "name": name,
        "scenario": meta.get("scenario") or summary_meta.get("scenario") or "",
        "split": meta.get("split") or summary_meta.get("readMode") or "",
        "collector": meta.get("collector") or summary_meta.get("collectorMode") or "",
        "seed_count": as_int(meta.get("seed_count")),
        "duration": meta.get("duration", ""),
        "rate": as_int(meta.get("rate")),
        "workers": meta.get("workers", ""),
        "instances": meta.get("instances", ""),
        "sized": meta.get("sized", "off") or "off",
        "limits": meta.get("limits", "none") or "none",
        "k6_exit": as_int(meta.get("k6_exit")),
        "started_at": meta.get("started_at", ""),
        "finished_at": meta.get("finished_at", ""),
        "requests": as_int(requests.get("count")),
        "requests_per_sec": round(as_float(requests.get("rate")), 2),
        "failed_rate": round(as_float(failed.get("rate")), 4),
        "latency": {
            key: round(as_float(duration.get(key)), 2)
            for key in ("avg", "med", "p(90)", "p(95)", "p(99)", "max")
            if key in duration
        },
        "endpoints": endpoints,
        "db": parse_db_stats(run_dir / "db-stats.csv"),
        "containers": parse_container_stats(run_dir / "container-stats.csv"),
    }


def fmt(value, digits: int = 2) -> str:
    if value is None or value == "":
        return "—"
    try:
        return f"{float(value):.{digits}f}"
    except (TypeError, ValueError):
        return html.escape(str(value))


def pct(value: float) -> str:
    return f"{value * 100:.2f}%"


def build_pairs(runs: list[dict]) -> list[dict]:
    pairs: dict[str, dict[str, dict]] = {}
    for run in runs:
        match = re.match(r"^(.*)-split-(on|off)$", run["name"])
        if not match:
            continue
        sizing = "sized" if run.get("sized") == "on" else "unsized"
        # Never pair a sized run against an unsized one.
        key = f"{match.group(1)} [{sizing}]"
        pairs.setdefault(key, {})[match.group(2)] = run

    result = []
    for key, modes in sorted(pairs.items()):
        if "on" not in modes or "off" not in modes:
            continue
        on, off = modes["on"], modes["off"]
        p95_on = on["latency"].get("p(95)")
        p95_off = off["latency"].get("p(95)")
        change = None
        if p95_on and p95_off:
            change = round((p95_off - p95_on) / p95_on * 100, 1)

        def master_commits(run: dict):
            node = run["db"]["nodes"].get("postgres0")
            return node["commits_per_sec"] if node else None

        result.append(
            {
                "key": key,
                "on": on["name"],
                "off": off["name"],
                "p95_on": p95_on,
                "p95_off": p95_off,
                "p95_change_pct": change,
                "failed_on": on["failed_rate"],
                "failed_off": off["failed_rate"],
                "master_on": master_commits(on),
                "master_off": master_commits(off),
                "collector": on["collector"],
                "scenario": on["scenario"],
                "sized": on.get("sized", "off"),
                "limits": on.get("limits", "none"),
            }
        )
    return result


def build_table(runs: list[dict]) -> str:
    rows = []
    for run in runs:
        latency = run["latency"]
        db_nodes = run["db"]["nodes"]
        commits = " / ".join(
            fmt(db_nodes.get(node, {}).get("commits_per_sec"), 0)
            for node in ("postgres0", "postgres1", "postgres2")
        )
        inserts = " / ".join(
            fmt(db_nodes.get(node, {}).get("inserts_per_sec"), 0)
            for node in ("postgres0", "postgres1", "postgres2")
        )
        services = run["containers"]["services"]
        cpu = " · ".join(
            f"{name} {fmt(services.get(name, {}).get('avg_cpu'), 0)}%"
            for name in ("postgres0", "core-api", "collector")
            if name in services
        )
        throttled = " · ".join(
            f"{name} {fmt(services.get(name, {}).get('throttled_pct'), 1)}%"
            for name in ("postgres0", "core-api", "collector")
            if (services.get(name, {}).get("throttled_pct") or 0) >= 0.05
        )
        sized = run.get("sized", "off")
        profile = (
            f'<span class="pill {"on" if sized == "on" else "off"}">{"sized" if sized == "on" else "unsized"}</span>'
            f'<div class="sub" title="{html.escape(run.get("limits", "none"))}">{html.escape(run.get("limits", "none"))}</div>'
        )
        status = "ok" if run["k6_exit"] == 0 else f"k6 exit {run['k6_exit']}"
        rows.append(
            "<tr>"
            f"<td><strong>{html.escape(run['name'])}</strong><div class=\"sub\">{html.escape(run['dir'])}</div></td>"
            f"<td>{html.escape(run['scenario'])}</td>"
            f"<td><span class=\"pill {html.escape(run['split'])}\">{html.escape(run['split'])}</span></td>"
            f"<td>{html.escape(run['collector'])}</td>"
            f"<td class=\"wrap\">{profile}</td>"
            f"<td class=\"num\">{run['requests']:,}</td>"
            f"<td class=\"num\">{fmt(run['requests_per_sec'], 1)}</td>"
            f"<td class=\"num\">{pct(run['failed_rate'])}</td>"
            f"<td class=\"num\">{fmt(latency.get('med'), 1)}</td>"
            f"<td class=\"num\">{fmt(latency.get('p(95)'), 1)}</td>"
            f"<td class=\"num\">{fmt(latency.get('p(99)'), 1)}</td>"
            f"<td class=\"num\">{fmt(latency.get('max'), 1)}</td>"
            f"<td class=\"num\">{commits}</td>"
            f"<td class=\"num\">{inserts}</td>"
            f"<td class=\"wrap\">{html.escape(cpu)}</td>"
            f"<td class=\"wrap\">{html.escape(throttled) if throttled else '—'}</td>"
            f"<td>{html.escape(status)}</td>"
            "</tr>"
        )
    return "".join(rows)


def build_pair_cards(pairs: list[dict]) -> str:
    if not pairs:
        return '<p class="muted">No <code>*-split-on</code> / <code>*-split-off</code> pairs found.</p>'

    cards = []
    for pair in pairs:
        change = pair["p95_change_pct"]
        if change is None:
            verdict = "—"
            tone = "neutral"
        elif change > 5:
            verdict = f"+{change:.1f}% slower with reads on master"
            tone = "bad"
        elif change < -5:
            verdict = f"{change:.1f}% faster with reads on master"
            tone = "good"
        else:
            verdict = f"{change:+.1f}% p95 change (within noise)"
            tone = "neutral"

        limits_line = ""
        if pair.get("sized") == "on":
            limits_line = (
                f'<div class="sub limits">limits: {html.escape(pair.get("limits") or "none")}</div>'
            )
        cards.append(
            f"""
            <article class="pair-card {tone}">
              <div class="pair-title">{html.escape(pair['key'])} <span class="sub">collector={html.escape(pair['collector'])}, scenario={html.escape(pair['scenario'])}</span></div>
              {limits_line}
              <div class="pair-grid">
                <div><span class="label">split on p95</span><strong>{fmt(pair['p95_on'], 1)} ms</strong></div>
                <div><span class="label">split off p95</span><strong>{fmt(pair['p95_off'], 1)} ms</strong></div>
                <div><span class="label">master commits/s</span><strong>{fmt(pair['master_on'], 0)} → {fmt(pair['master_off'], 0)}</strong></div>
                <div><span class="label">failed rate</span><strong>{pct(pair['failed_on'])} → {pct(pair['failed_off'])}</strong></div>
              </div>
              <div class="verdict">{html.escape(verdict)}</div>
            </article>
            """
        )
    return "".join(cards)


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("results_dir", nargs="?", default=str(DEFAULT_RESULTS))
    parser.add_argument("-o", "--output", default="", help="output HTML path")
    args = parser.parse_args()

    results_dir = Path(args.results_dir).resolve()
    output = Path(args.output).resolve() if args.output else results_dir / "report.html"

    runs = []
    if results_dir.exists():
        for run_dir in sorted(results_dir.iterdir(), key=lambda p: p.name):
            if not run_dir.is_dir():
                continue
            run = load_run(run_dir)
            if run:
                runs.append(run)

    # Newest first in tables, but keep chart order deterministic.
    runs.sort(key=lambda run: (run["started_at"], run["name"]), reverse=True)
    pairs = build_pairs(runs)

    chart_runs = list(reversed(runs))
    payload = {
        "generatedAt": datetime.now().astimezone().isoformat(timespec="seconds"),
        "runs": chart_runs,
        "pairs": pairs,
    }
    payload_json = json.dumps(payload, ensure_ascii=False).replace("</", "<\\/")

    table_html = build_table(runs)
    if not table_html:
        table_html = '<tr><td colspan="17" class="muted">No results yet. Run <code>./scripts/run.sh matrix</code> first.</td></tr>'

    document = f"""<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>WebObserver load-test report</title>
<style>
  :root {{
    --bg: #0b1020;
    --panel: #121a31;
    --panel-2: #17213d;
    --border: #263355;
    --text: #e8edff;
    --muted: #94a3c7;
    --accent: #4cc9f0;
    --good: #43aa8b;
    --bad: #f72585;
    --warn: #f9c74f;
  }}
  * {{ box-sizing: border-box; }}
  body {{
    margin: 0;
    padding: 28px;
    background: radial-gradient(circle at 15% -10%, #1a2a55 0, var(--bg) 42%);
    color: var(--text);
    font: 14px/1.5 ui-sans-serif, system-ui, -apple-system, BlinkMacSystemFont, "Segoe UI", sans-serif;
  }}
  h1, h2, h3 {{ margin: 0 0 10px; font-weight: 650; letter-spacing: -0.01em; }}
  h1 {{ font-size: 26px; }}
  h2 {{ font-size: 18px; }}
  h3 {{ font-size: 14px; color: var(--muted); text-transform: uppercase; letter-spacing: .08em; }}
  a {{ color: var(--accent); }}
  code {{ background: #0d1428; padding: 1px 5px; border-radius: 5px; }}
  header {{ display: flex; align-items: end; justify-content: space-between; gap: 16px; margin-bottom: 22px; }}
  .muted, .sub {{ color: var(--muted); }}
  .sub {{ font-size: 11px; }}
  .limits {{ white-space: normal; word-break: break-word; margin: -4px 0 10px; }}
  main {{ max-width: 1500px; margin: 0 auto; display: grid; gap: 18px; }}
  .panel {{ background: linear-gradient(180deg, var(--panel), #0f172b); border: 1px solid var(--border); border-radius: 16px; padding: 18px; box-shadow: 0 18px 45px rgba(0,0,0,.22); overflow: hidden; }}
  .pairs {{ display: grid; grid-template-columns: repeat(auto-fit, minmax(320px, 1fr)); gap: 14px; }}
  .pair-card {{ background: var(--panel-2); border: 1px solid var(--border); border-radius: 14px; padding: 14px; }}
  .pair-card.good {{ border-color: rgba(67,170,139,.55); }}
  .pair-card.bad {{ border-color: rgba(247,37,133,.55); }}
  .pair-title {{ font-weight: 650; margin-bottom: 12px; }}
  .pair-grid {{ display: grid; grid-template-columns: 1fr 1fr; gap: 10px 14px; }}
  .pair-grid .label {{ display: block; color: var(--muted); font-size: 11px; text-transform: uppercase; letter-spacing: .06em; }}
  .pair-grid strong {{ font-size: 18px; }}
  .verdict {{ margin-top: 12px; padding-top: 10px; border-top: 1px solid var(--border); color: var(--warn); }}
  .pair-card.good .verdict {{ color: var(--good); }}
  .pair-card.bad .verdict {{ color: var(--bad); }}
  .table-wrap {{ overflow-x: auto; border: 1px solid var(--border); border-radius: 12px; }}
  table {{ width: 100%; border-collapse: collapse; min-width: 1360px; }}
  th, td {{ padding: 9px 10px; text-align: left; border-bottom: 1px solid rgba(38,51,85,.7); vertical-align: top; white-space: nowrap; }}
  th {{ position: sticky; top: 0; background: #101a33; color: var(--muted); font-size: 11px; text-transform: uppercase; letter-spacing: .06em; z-index: 1; }}
  tr:last-child td {{ border-bottom: 0; }}
  td.num {{ text-align: right; font-variant-numeric: tabular-nums; }}
  td.wrap {{ white-space: normal; min-width: 210px; }}
  .pill {{ display: inline-block; padding: 1px 7px; border-radius: 999px; font-size: 11px; border: 1px solid var(--border); }}
  .pill.on {{ color: var(--good); border-color: rgba(67,170,139,.5); }}
  .pill.off {{ color: var(--bad); border-color: rgba(247,37,133,.5); }}
  .charts {{ display: grid; grid-template-columns: repeat(auto-fit, minmax(420px, 1fr)); gap: 18px; }}
  .chart {{ width: 100%; min-height: 280px; }}
  .chart svg {{ display: block; width: 100%; height: auto; }}
  .legend {{ display: flex; flex-wrap: wrap; gap: 12px; color: var(--muted); font-size: 12px; margin: 4px 0 2px; }}
  .legend span::before {{ content: ""; display: inline-block; width: 9px; height: 9px; border-radius: 2px; background: var(--c); margin-right: 6px; vertical-align: 0; }}
  select {{ background: #0d1428; color: var(--text); border: 1px solid var(--border); border-radius: 8px; padding: 7px 10px; margin-bottom: 14px; min-width: 260px; }}
  .detail-grid {{ display: grid; grid-template-columns: repeat(auto-fit, minmax(420px, 1fr)); gap: 18px; }}
  .cards {{ display: grid; grid-template-columns: repeat(auto-fit, minmax(190px, 1fr)); gap: 12px; }}
  .stat {{ background: var(--panel-2); border: 1px solid var(--border); border-radius: 12px; padding: 14px; }}
  .stat .label {{ color: var(--muted); font-size: 11px; text-transform: uppercase; letter-spacing: .07em; }}
  .stat strong {{ display: block; font-size: 24px; margin-top: 4px; }}
  .empty {{ padding: 30px; text-align: center; color: var(--muted); }}
  @media (max-width: 700px) {{
    body {{ padding: 14px; }}
    header {{ display: block; }}
    .charts, .detail-grid {{ grid-template-columns: 1fr; }}
  }}
</style>
</head>
<body>
<main>
  <header>
    <div>
      <h1>WebObserver load-test report</h1>
      <div class="muted">Generated <span id="generated"></span> · <span id="run-count"></span></div>
    </div>
    <div class="muted">results directory: <code>{html.escape(str(results_dir))}</code></div>
  </header>

  <section class="panel">
    <h2>Split effect (A/B)</h2>
    <div class="pairs">{build_pair_cards(pairs)}</div>
  </section>

  <section class="panel">
    <h2>Run comparison</h2>
    <div class="table-wrap">
      <table>
        <thead>
          <tr>
            <th>Run</th><th>Scenario</th><th>Read</th><th>Collector</th><th>Profile</th>
            <th>Requests</th><th>Req/s</th><th>Failed</th>
            <th>p50 ms</th><th>p95 ms</th><th>p99 ms</th><th>max ms</th>
            <th>commits/s p0/p1/p2</th><th>inserts/s p0/p1/p2</th><th>CPU avg</th><th>CPU throttled</th><th>Status</th>
          </tr>
        </thead>
        <tbody>{table_html}</tbody>
      </table>
    </div>
  </section>

  <section class="charts">
    <div class="panel">
      <h2>Read latency by run</h2>
      <div class="legend" id="latency-legend"></div>
      <div class="chart" id="latency-chart"></div>
    </div>
    <div class="panel">
      <h2>DB commit throughput by node</h2>
      <div class="legend" id="db-legend"></div>
      <div class="chart" id="db-chart"></div>
    </div>
  </section>

  <section class="panel">
    <h2>Run detail</h2>
    <select id="run-select"></select>
    <div class="detail-grid">
      <div>
        <h3>DB commits / sec</h3>
        <div class="legend" id="detail-db-legend"></div>
        <div class="chart" id="detail-db-chart"></div>
      </div>
      <div>
        <h3>Replication lag (ms)</h3>
        <div class="legend" id="detail-lag-legend"></div>
        <div class="chart" id="detail-lag-chart"></div>
      </div>
    </div>
    <h3 style="margin-top: 18px">Container CPU (%)</h3>
    <div class="legend" id="detail-cpu-legend"></div>
    <div class="chart" id="detail-cpu-chart"></div>
    <h3 style="margin-top: 18px">CPU throttling (% of CFS periods)</h3>
    <div class="legend" id="detail-throttle-legend"></div>
    <div class="chart" id="detail-throttle-chart"></div>
  </section>

  <section class="panel">
    <h2>Endpoint latency (p95 / p99, ms)</h2>
    <div class="legend" id="endpoint-legend"></div>
    <div class="chart" id="endpoint-chart"></div>
  </section>
</main>

<script id="report-data" type="application/json">{payload_json}</script>
<script>
(() => {{
  const DATA = JSON.parse(document.getElementById('report-data').textContent);
  const RUNS = DATA.runs || [];
  const COLORS = {json.dumps(PALETTE)};
  const NS = 'http://www.w3.org/2000/svg';
  const $ = (id) => document.getElementById(id);

  $('generated').textContent = DATA.generatedAt || '';
  $('run-count').textContent = `${{RUNS.length}} run(s)`;

  function svgEl(tag, attrs = {{}}, text = '') {{
    const node = document.createElementNS(NS, tag);
    for (const [key, value] of Object.entries(attrs)) node.setAttribute(key, value);
    if (text) node.textContent = text;
    return node;
  }}

  function setupSvg(container, width = 900, height = 330) {{
    container.innerHTML = '';
    const svg = svgEl('svg', {{ viewBox: `0 0 ${{width}} ${{height}}`, role: 'img' }});
    container.appendChild(svg);
    return {{ svg, width, height }};
  }}

  function niceMax(value) {{
    if (!value || value <= 0) return 1;
    const pow = Math.pow(10, Math.floor(Math.log10(value)));
    const normalized = value / pow;
    const step = normalized <= 1 ? 1 : normalized <= 2 ? 2 : normalized <= 5 ? 5 : 10;
    return step * pow;
  }}

  function text(svg, x, y, value, attrs = {{}}) {{
    const node = svgEl('text', {{ x, y, fill: '#94a3c7', 'font-size': 11, ...attrs }}, value);
    svg.appendChild(node);
    return node;
  }}

  function legend(id, items) {{
    const container = $(id);
    if (!container) return;
    container.innerHTML = '';
    for (const item of items) {{
      const span = document.createElement('span');
      span.style.setProperty('--c', item.color);
      span.textContent = item.name;
      container.appendChild(span);
    }}
  }}

  function shortLabel(value) {{
    return String(value).replace(/^\\d{{8}}T\\d{{6}}Z-/, '');
  }}

  function barChart(containerId, labels, series, opts = {{}}) {{
    const container = $(containerId);
    if (!container) return;
    if (!labels.length || !series.length) {{
      container.innerHTML = '<div class="empty">No data</div>';
      return;
    }}
    const {{ svg, width, height }} = setupSvg(container);
    const pad = {{ left: 58, right: 18, top: 20, bottom: 70 }};
    const plotW = width - pad.left - pad.right;
    const plotH = height - pad.top - pad.bottom;
    const max = niceMax(Math.max(1, ...series.flatMap((s) => s.values.map((v) => Number(v) || 0))));
    const ticks = 5;
    for (let i = 0; i <= ticks; i++) {{
      const value = (max / ticks) * i;
      const y = pad.top + plotH - (value / max) * plotH;
      svg.appendChild(svgEl('line', {{ x1: pad.left, y1: y, x2: width - pad.right, y2: y, stroke: '#263355', 'stroke-width': 1 }}));
      text(svg, pad.left - 8, y + 4, `${{value.toFixed(value >= 10 ? 0 : 1)}}${{opts.unit || ''}}`, {{ 'text-anchor': 'end' }});
    }}
    const group = plotW / labels.length;
    const barW = Math.max(3, (group * 0.72) / series.length);
    labels.forEach((label, i) => {{
      const x0 = pad.left + i * group + group * 0.14;
      series.forEach((s, j) => {{
        const value = Number(s.values[i]) || 0;
        const h = (value / max) * plotH;
        const x = x0 + j * barW;
        const y = pad.top + plotH - h;
        const rect = svgEl('rect', {{ x, y, width: barW - 2, height: Math.max(0, h), rx: 3, fill: s.color, opacity: 0.9 }});
        const title = svgEl('title', {{}}, `${{s.name}} · ${{label}}: ${{value.toFixed(2)}}${{opts.unit || ''}}`);
        rect.appendChild(title);
        svg.appendChild(rect);
      }});
      const labelY = pad.top + plotH + 18;
      const node = text(svg, x0 + (group * 0.72) / 2, labelY, shortLabel(label), {{ 'text-anchor': 'end', transform: `rotate(-28 ${{x0 + (group * 0.72) / 2}} ${{labelY}})` }});
      node.setAttribute('fill', '#94a3c7');
    }});
  }}

  function lineChart(containerId, series, opts = {{}}) {{
    const container = $(containerId);
    if (!container) return;
    const all = series.flatMap((s) => s.points.map((p) => ({{ ...p, name: s.name, color: s.color }})));
    if (!all.length) {{
      container.innerHTML = '<div class="empty">No data</div>';
      return;
    }}
    const {{ svg, width, height }} = setupSvg(container);
    const pad = {{ left: 58, right: 18, top: 18, bottom: 42 }};
    const plotW = width - pad.left - pad.right;
    const plotH = height - pad.top - pad.bottom;
    const xMin = Math.min(...all.map((p) => p.x));
    const xMax = Math.max(...all.map((p) => p.x));
    const yMax = niceMax(Math.max(1, ...all.map((p) => p.y)));
    const xSpan = Math.max(xMax - xMin, 1);
    const xOf = (x) => pad.left + ((x - xMin) / xSpan) * plotW;
    const yOf = (y) => pad.top + plotH - (y / yMax) * plotH;
    const ticks = 5;
    for (let i = 0; i <= ticks; i++) {{
      const value = (yMax / ticks) * i;
      const y = yOf(value);
      svg.appendChild(svgEl('line', {{ x1: pad.left, y1: y, x2: width - pad.right, y2: y, stroke: '#263355' }}));
      text(svg, pad.left - 8, y + 4, `${{value.toFixed(value >= 10 ? 0 : 1)}}${{opts.unit || ''}}`, {{ 'text-anchor': 'end' }});
    }}
    const xTicks = 5;
    for (let i = 0; i <= xTicks; i++) {{
      const value = xMin + (xSpan / xTicks) * i;
      text(svg, xOf(value), height - 16, `${{value.toFixed(0)}}s`, {{ 'text-anchor': 'middle' }});
    }}
    for (const s of series) {{
      const points = s.points
        .slice()
        .sort((a, b) => a.x - b.x)
        .map((p) => `${{xOf(p.x).toFixed(2)}},${{yOf(p.y).toFixed(2)}}`)
        .join(' ');
      if (points) {{
        svg.appendChild(svgEl('polyline', {{ points, fill: 'none', stroke: s.color, 'stroke-width': 2, 'stroke-linejoin': 'round', 'stroke-linecap': 'round' }}));
      }}
      for (const p of s.points) {{
        const circle = svgEl('circle', {{ cx: xOf(p.x), cy: yOf(p.y), r: 2.5, fill: s.color }});
        circle.appendChild(svgEl('title', {{}}, `${{s.name}} · +${{p.x.toFixed(1)}}s: ${{p.y.toFixed(2)}}${{opts.unit || ''}}`));
        svg.appendChild(circle);
      }}
    }}
  }}

  const seriesColors = (items) => items.map((item, i) => ({{ ...item, color: COLORS[i % COLORS.length] }}));

  const latencySeries = seriesColors([
    {{ name: 'p95', values: RUNS.map((r) => r.latency['p(95)'] || 0) }},
    {{ name: 'p99', values: RUNS.map((r) => r.latency['p(99)'] || 0) }},
  ]);
  legend('latency-legend', latencySeries);
  barChart('latency-chart', RUNS.map((r) => r.name), latencySeries, {{ unit: 'ms' }});

  const nodeNames = ['postgres0', 'postgres1', 'postgres2'];
  const dbSeries = seriesColors(nodeNames.map((node) => ({{
    name: node,
    values: RUNS.map((r) => (r.db.nodes[node] || {{}}).commits_per_sec || 0),
  }})));
  legend('db-legend', dbSeries);
  barChart('db-chart', RUNS.map((r) => r.name), dbSeries, {{ unit: '/s' }});

  const endpointSeries = seriesColors([
    {{ name: 'p95', values: RUNS.map((r) => Math.max(0, ...Object.values(r.endpoints).map((e) => e['p(95)'] || 0))) }},
    {{ name: 'p99', values: RUNS.map((r) => Math.max(0, ...Object.values(r.endpoints).map((e) => e['p(99)'] || 0))) }},
  ]);
  legend('endpoint-legend', endpointSeries);
  barChart('endpoint-chart', RUNS.map((r) => r.name), endpointSeries, {{ unit: 'ms' }});

  const select = $('run-select');
  select.innerHTML = '';
  const byRecency = RUNS.map((run, index) => ({{ run, index }})).reverse();
  byRecency.forEach(({{ run, index }}) => {{
    const option = document.createElement('option');
    option.value = String(index);
    option.textContent = `${{run.name}}  (${{run.split || '?'}}, collector ${{run.collector || '?'}}, ${{run.sized === 'on' ? 'sized' : 'unsized'}})`;
    select.appendChild(option);
  }});
  if (byRecency.length) select.value = String(byRecency[0].index);

  function renderDetail() {{
    const run = RUNS[Number(select.value) || 0];
    if (!run) return;

    const dbSeriesDetail = seriesColors(nodeNames.map((node) => ({{
      name: node,
      points: ((run.db.nodes[node] || {{}}).commit_points) || [],
    }})));
    legend('detail-db-legend', dbSeriesDetail);
    lineChart('detail-db-chart', dbSeriesDetail, {{ unit: '/s' }});

    const lagSeriesDetail = seriesColors(nodeNames.map((node) => ({{
      name: node,
      points: ((run.db.nodes[node] || {{}}).lag_points) || [],
    }})));
    legend('detail-lag-legend', lagSeriesDetail);
    lineChart('detail-lag-chart', lagSeriesDetail, {{ unit: 'ms' }});

    const services = ['postgres0', 'postgres1', 'postgres2', 'core-api', 'collector', 'target', 'k6'];
    const cpuSeries = seriesColors(services
      .filter((name) => run.containers.services[name])
      .map((name) => ({{
        name,
        points: run.containers.services[name].points || [],
      }})));
    legend('detail-cpu-legend', cpuSeries);
    lineChart('detail-cpu-chart', cpuSeries, {{ unit: '%' }});

    const throttleSeries = seriesColors(services
      .filter((name) => run.containers.services[name] && (run.containers.services[name].throttle_points || []).length)
      .map((name) => ({{
        name,
        points: run.containers.services[name].throttle_points,
      }})));
    legend('detail-throttle-legend', throttleSeries);
    lineChart('detail-throttle-chart', throttleSeries, {{ unit: '%' }});
  }}

  select.addEventListener('change', renderDetail);
  renderDetail();
}})();
</script>
</body>
</html>
"""

    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_text(document, encoding="utf-8")
    print(f"report: {output}")
    print(f"runs: {len(runs)}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
