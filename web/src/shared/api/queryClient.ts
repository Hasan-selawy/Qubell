import { QueryClient } from "@tanstack/react-query";
import { ApiError } from "./errors";

const permanent = new Set([400, 401, 403, 404]);

export function createQueryClient(): QueryClient {
  return new QueryClient({
    defaultOptions: {
      queries: {
        staleTime: 2000,
        retry: (failures, error) => !(error instanceof ApiError && permanent.has(error.status)) && failures < 2,
      },
      mutations: { retry: false },
    },
  });
}
