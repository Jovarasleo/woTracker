export class ApiError extends Error {
  readonly status: number;

  constructor(status: number) {
    super(`API request failed with status ${status}`);
    this.status = status;
  }
}

// The API's own origin: its subdomain when deployed, https://localhost:7258
// locally (`VITE_API_URL`, see .env).
const API_URL = import.meta.env.VITE_API_URL.replace(/\/$/, "");

// `credentials: "include"` sends the session cookie to the API's origin.
// The header is the API's CSRF check: other sites can't send it.
async function request(path: string, init: RequestInit = {}) {
  const response = await fetch(`${API_URL}${path}`, {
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
