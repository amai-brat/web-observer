export const BASE_URL = (__ENV.BASE_URL || 'http://core-api:8080').replace(/\/+$/, '');
export const API = `${BASE_URL}/api/v1`;

export const EMAIL = __ENV.LOADTEST_EMAIL || 'lt-user@example.com';
export const PASSWORD = __ENV.LOADTEST_PASSWORD || 'LoadTest123!';

export const DURATION = __ENV.DURATION || '30s';
export const READ_RATE = Number(__ENV.READ_RATE || 100);
export const WRITE_RATIO = Number(__ENV.WRITE_RATIO || 0.1);

export const FAIL_RATE_THRESHOLD = Number(__ENV.FAIL_RATE_THRESHOLD || 0.01);
export const P95_THRESHOLD_MS = Number(__ENV.P95_THRESHOLD_MS || 2000);

const defaultPreVus = Math.max(10, Math.ceil(READ_RATE / 5));
const defaultMaxVus = Math.max(50, READ_RATE);

export const PRE_ALLOCATED_VUS = Number(__ENV.PRE_ALLOCATED_VUS || defaultPreVus);
export const MAX_VUS = Number(__ENV.MAX_VUS || defaultMaxVus);

export const TARGET_FILE_BASE_URL = __ENV.TARGET_FILE_BASE_URL || 'http://target:8080';
