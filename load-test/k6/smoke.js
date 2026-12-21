import { setupContext } from './lib/auth.js';
import { performCreate, performRead } from './lib/workload.js';
import { makeHandleSummary } from './lib/summary.js';

export const options = {
  vus: 1,
  iterations: 1,
  summaryTrendStats: ['avg', 'min', 'med', 'max', 'p(90)', 'p(95)', 'p(99)'],
  thresholds: {
    checks: ['rate==1'],
    http_req_failed: ['rate==0'],
  },
};

export function setup() {
  return setupContext();
}

export default function (data) {
  performRead(data);
  performRead(data);
  performRead(data);
  performRead(data);
  performCreate(data);
}

export const handleSummary = makeHandleSummary();
