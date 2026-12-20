import { api, refreshXsrf, unwrap, workspaceApi } from "@/shared/api/client";
import type { components } from "@/shared/api/schema";

export type Account = components["schemas"]["AccountResponse"];
type LoginRequest = components["schemas"]["LoginRequest"];

export const fetchAccount = (scope?: string) =>
  unwrap((scope === undefined ? api : workspaceApi(scope)).GET("/api/v1/Auth/me"));

export async function login(body: LoginRequest, scope?: string) {
  const client = scope === undefined ? api : workspaceApi(scope);
  const result = await unwrap(client.POST("/api/v1/Auth/login", { body }));
  if (result.account) await refreshXsrf(scope);
  return result;
}

export async function logout() {
  await unwrap(api.POST("/api/v1/Auth/logout"));
  // The homepage navigation discards this client. Subsequent sign-ins refresh their own token.
  await refreshXsrf().catch(() => null);
}
