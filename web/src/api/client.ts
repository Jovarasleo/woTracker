export class ApiError extends Error {
  readonly status: number;

  constructor(status: number) {
    super(`API request failed with status ${status}`);
    this.status = status;
  }
}

// Same origin as the app (`/api`), so the browser sends the session cookie on
// its own. The header is the API's CSRF check: other sites can't send it.
async function request(path: string, init: RequestInit = {}) {
  const response = await fetch(`/api${path}`, {
    ...init,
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
