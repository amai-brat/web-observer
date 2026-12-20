import { setupContext } from './lib/auth.js';
import { performRead } from './lib/workload.js';
import { makeHandleSummary } from './lib/summary.js';
import {
  DURATION,
  FAIL_RATE_THRESHOLD,
  MAX_VUS,
  P95_THRESHOLD_MS,
  PRE_ALLOCATED_VUS,
  READ_RATE,
} from './lib/config.js';

export const options = {
  scenarios: {
    api_read: {
      executor: 'constant-arrival-rate',
      rate: READ_RATE,
      timeUnit: '1s',
      duration: DURATION,
      preAllocatedVUs: PRE_ALLOCATED_VUS,
      maxVUs: MAX_VUS,
      gracefulStop: '10s',
    },
  },
  summaryTrendStats: ['avg', 'min', 'med', 'max', 'p(90)', 'p(95)', 'p(99)'],
  thresholds: {
    http_req_failed: [`rate<${FAIL_RATE_THRESHOLD}`],
    http_req_duration: [`p(95)<${P95_THRESHOLD_MS}`],
  },
};

export function setup() {
  return setupContext();
}

export default function (data) {
  performRead(data);
}

export const handleSummary = makeHandleSummary();
