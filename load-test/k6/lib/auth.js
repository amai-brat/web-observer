import http from 'k6/http';
import { sleep } from 'k6';
import { API, EMAIL, PASSWORD } from './config.js';

const JSON_HEADERS = { 'Content-Type': 'application/json' };

export function authHeaders(token) {
  return {
    Authorization: `Bearer ${token}`,
    'Content-Type': 'application/json',
  };
}

function requestSignIn() {
  return http.post(
    `${API}/auth/signin`,
    JSON.stringify({ email: EMAIL, password: PASSWORD }),
    { headers: JSON_HEADERS, tags: { endpoint: 'signin' } },
  );
}

function requestSignUp() {
  return http.post(
    `${API}/auth/signup`,
    JSON.stringify({ name: 'Load Test', email: EMAIL, password: PASSWORD }),
    { headers: JSON_HEADERS, tags: { endpoint: 'signup' } },
  );
}

// Sign in, creating the load-test user on first use. Reads go through replicas,
// so retry after signup to tolerate brief replication lag.
export function signInWithRetry(attempts = 40, delaySeconds = 0.5) {
  let signupAttempted = false;

  for (let attempt = 0; attempt < attempts; attempt++) {
    const res = requestSignIn();
    if (res.status === 200) {
      const body = res.json();
      if (body && body.accessToken) {
        return body.accessToken;
      }
    }

    if (res.status === 401 && !signupAttempted) {
      const signup = requestSignUp();
      if (signup.status !== 204 && signup.status !== 409 && signup.status !== 400) {
        throw new Error(`signup failed with HTTP ${signup.status}: ${signup.body}`);
      }
      signupAttempted = true;
    }

    sleep(delaySeconds);
  }

  throw new Error(`unable to sign in as ${EMAIL} after ${attempts} attempts`);
}

export function loadResourceIds(token, attempts = 20, delaySeconds = 0.5) {
  for (let attempt = 0; attempt < attempts; attempt++) {
    const res = http.get(`${API}/tracked-resources?page=1&pageSize=100`, {
      headers: authHeaders(token),
      tags: { endpoint: 'setup_list_resources' },
    });

    if (res.status === 200) {
      const body = res.json();
      const items = body.items || [];
      if (items.length > 0) {
        return items.map((item) => item.id);
      }
    }

    sleep(delaySeconds);
  }

  throw new Error(
    `no tracked resources visible for ${EMAIL}; run "./scripts/run.sh seed" first and wait for replica catch-up`,
  );
}

export function setupContext() {
  const token = signInWithRetry();
  const resourceIds = loadResourceIds(token);
  return { token, resourceIds };
}
