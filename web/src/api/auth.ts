import {
  queryOptions,
  useMutation,
  useQuery,
  useQueryClient,
} from "@tanstack/react-query";
import { ApiError, apiGet, apiPost } from "./client";
import type { Language } from "../i18n/translations";

export interface Account {
  email: string;
}

export const accountQuery = queryOptions({
  queryKey: ["auth", "account"],
  // Signed out is a normal answer, not an error: 401 resolves to null.
  queryFn: async (): Promise<Account | null> => {
    try {
      return await apiGet<Account>("/auth/me");
    } catch (error) {
      if (error instanceof ApiError && error.status === 401) {
        return null;
      }

      throw error;
    }
  },
});

export function useAccountQuery() {
  return useQuery(accountQuery);
}

export function useStartEmailSignIn() {
  return useMutation({
    mutationFn: (request: { email: string; language: Language }) =>
      apiPost("/auth/email/start", request),
  });
}

export function useVerifyEmailCode() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (request: { email: string; code: string }) =>
      apiPost("/auth/email/verify", request),
    onSuccess: () => queryClient.invalidateQueries(accountQuery),
  });
}

export function useSignOut() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: () => apiPost("/auth/signout"),
    onSuccess: () => queryClient.setQueryData(accountQuery.queryKey, null),
  });
}
