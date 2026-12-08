export class ApiError extends Error {
  readonly status: number;

  constructor(status: number) {
    super(`API request failed with status ${status}`);
    this.status = status;
  }
}

// Deployed, the API has its own subdomain (`VITE_API_URL`, a build variable).
// Locally it's unset: requests stay on the app's origin and Vite proxies /api.
const API_URL = (import.meta.env.VITE_API_URL ?? "").replace(/\/$/, "");

// `credentials: "include"` sends the session cookie to the API's subdomain.
// The header is the API's CSRF check: other sites can't send it.
async function request(path: string, init: RequestInit = {}) {
  const response = await fetch(`${API_URL}/api${path}`, {
    ...init,
    credentials: "include",
    headers: {
      "X-Requested-With": "fetch",
      ...(init.body === undefined
        ? {}
        : { "Content-Type": "application/json" }),
    },
  });

  if (!response.ok) {
    throw new ApiError(response.status);
  }

  return response;
}

export async function apiGet<T>(path: string) {
  const response = await request(path);
  return (await response.json()) as T;
}

export async function apiPost(path: string, body?: unknown) {
  await request(path, {
    method: "POST",
    body: body === undefined ? undefined : JSON.stringify(body),
  });
}
