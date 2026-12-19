import http from 'k6/http';
import { check } from 'k6';
import { Trend } from 'k6/metrics';
import { API, TARGET_FILE_BASE_URL } from './config.js';

export const listTrackedResourcesDuration = new Trend('list_tracked_resources_duration', true);
export const getTrackedResourceDuration = new Trend('get_tracked_resource_duration', true);
export const listObservationsDuration = new Trend('list_observations_duration', true);
export const getTemplatesDuration = new Trend('get_templates_duration', true);
export const createTrackedResourceDuration = new Trend('create_tracked_resource_duration', true);

function headers(token) {
  return {
    Authorization: `Bearer ${token}`,
    'Content-Type': 'application/json',
  };
}

function pickResourceId(data) {
  const ids = data.resourceIds;
  return ids[Math.floor(Math.random() * ids.length)];
}

export function performRead(data) {
  const hdrs = headers(data.token);
  const r = Math.random();
  let res;
  let endpoint;
  let trend;

  if (r < 0.25) {
    endpoint = 'list_tracked_resources';
    trend = listTrackedResourcesDuration;
    const page = 1 + Math.floor(Math.random() * 2);
    res = http.get(`${API}/tracked-resources?page=${page}&pageSize=20`, {
      headers: hdrs,
      tags: { endpoint },
    });
  } else if (r < 0.55) {
    endpoint = 'get_tracked_resource';
    trend = getTrackedResourceDuration;
    res = http.get(`${API}/tracked-resources/${pickResourceId(data)}`, {
      headers: hdrs,
      tags: { endpoint },
    });
  } else if (r < 0.85) {
    endpoint = 'list_observations';
    trend = listObservationsDuration;
    const id = pickResourceId(data);
    res = http.get(`${API}/tracked-resources/${id}/observations?page=1&pageSize=20`, {
      headers: hdrs,
      tags: { endpoint },
    });
  } else {
    endpoint = 'get_templates';
    trend = getTemplatesDuration;
    res = http.get(`${API}/templates`, {
      headers: hdrs,
      tags: { endpoint },
    });
  }

  trend.add(res.timings.duration);
  check(res, {
    [`${endpoint} status 200`]: (response) => response.status === 200,
  });

  return res;
}

export function performCreate(data) {
  const unique = `${__VU}-${__ITER}-${Math.floor(Math.random() * 1e9)}`;
  const payload = JSON.stringify({
    $type: 'file',
    templateId: 1,
    // Yearly schedule keeps created resources out of the collector's hot loop.
    cronExpression: '0 0 0 1 1 *',
    saveToStorage: false,
    fileUrl: `${TARGET_FILE_BASE_URL}/file/mixed-${unique}`,
  });

  const res = http.post(`${API}/tracked-resources`, payload, {
    headers: headers(data.token),
    tags: { endpoint: 'create_tracked_resource' },
  });

  createTrackedResourceDuration.add(res.timings.duration);
  check(res, {
    'create_tracked_resource status 201': (response) => response.status === 201,
  });

  return res;
}
