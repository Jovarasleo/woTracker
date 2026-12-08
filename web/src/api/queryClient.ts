import { QueryClient } from "@tanstack/react-query";
import { ApiError } from "./client";

const MAX_RETRIES = 3;

// A 4xx answer won't change on retry; network errors and 5xx might.
const isRetryable = (error: Error) =>
  !(error instanceof ApiError && error.status < 500);

export const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      retry: (failureCount, error) =>
        failureCount < MAX_RETRIES && isRetryable(error),
    },
    mutations: {
      // Fail straight away when offline so forms can say so, instead of
      // waiting (paused) until the connection is back.
      networkMode: "always",
    },
  },
});
