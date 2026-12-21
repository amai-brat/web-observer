function valueOf(metrics, name, field) {
  const metric = metrics[name];
  if (!metric || !metric.values) {
    return undefined;
  }
  return metric.values[field];
}

function fmt(value, digits = 2) {
  if (value === undefined || value === null) {
    return 'n/a';
  }
  return Number(value).toFixed(digits);
}

export function makeHandleSummary() {
  return function handleSummary(data) {
    const m = data.metrics;
    const meta = {
      runName: __ENV.RUN_NAME || '',
      scenario: __ENV.SCENARIO_NAME || '',
      readMode: __ENV.READ_MODE || '',
      collectorMode: __ENV.COLLECTOR_MODE || '',
      generatedAt: new Date().toISOString(),
    };

    const metrics = {};
    const thresholds = {};
    for (const [name, metric] of Object.entries(m)) {
      metrics[name] = metric.values;
      if (metric.thresholds) {
        thresholds[name] = metric.thresholds;
      }
    }

    const lines = [
      `run=${meta.runName || 'n/a'} scenario=${meta.scenario || 'n/a'} read=${meta.readMode || 'n/a'} collector=${meta.collectorMode || 'n/a'}`,
      `http_reqs=${fmt(valueOf(m, 'http_reqs', 'count'), 0)} rate=${fmt(valueOf(m, 'http_reqs', 'rate'), 2)}/s failed=${fmt((valueOf(m, 'http_req_failed', 'rate') || 0) * 100, 2)}%`,
      `http_req_duration ms: avg=${fmt(valueOf(m, 'http_req_duration', 'avg'))} p50=${fmt(valueOf(m, 'http_req_duration', 'med'))} p95=${fmt(valueOf(m, 'http_req_duration', 'p(95)'))} p99=${fmt(valueOf(m, 'http_req_duration', 'p(99)'))} max=${fmt(valueOf(m, 'http_req_duration', 'max'))}`,
    ];

    for (const name of [
      'list_tracked_resources_duration',
      'get_tracked_resource_duration',
      'list_observations_duration',
      'get_templates_duration',
      'create_tracked_resource_duration',
    ]) {
      if (m[name]) {
        lines.push(
          `${name} ms: avg=${fmt(valueOf(m, name, 'avg'))} p95=${fmt(valueOf(m, name, 'p(95)'))} p99=${fmt(valueOf(m, name, 'p(99)'))}`,
        );
      }
    }

    const failedThresholds = Object.entries(thresholds).filter(([, entries]) =>
      Object.values(entries).some((entry) => entry && entry.ok === false),
    );
    lines.push(`thresholds=${failedThresholds.length === 0 ? 'ok' : `FAILED(${failedThresholds.map(([name]) => name).join(',')})`}`);

    const output = {
      meta,
      metrics,
      thresholds,
    };

    const path = __ENV.SUMMARY_PATH || '/results/summary.json';
    return {
      [path]: JSON.stringify(output, null, 2),
      stdout: `${lines.join('\n')}\n`,
    };
  };
}
