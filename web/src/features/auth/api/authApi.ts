import { api, refreshXsrf, unwrap, workspaceApi } from "@/shared/api/client";
import type { components } from "@/shared/api/schema";

export type Account = components["schemas"]["AccountResponse"];
type LoginRequest = components["schemas"]["LoginRequest"];

export const fetchAccount = () => unwrap(api.GET("/api/v1/Auth/me"));

export async function login(body: LoginRequest, scope?: string) {
  const client = scope === undefined ? api : workspaceApi(scope);
  const result = await unwrap(client.POST("/api/v1/Auth/login", { body }));
  if (result.account) await refreshXsrf(scope);
  return result;
}

export async function logout() {
  await unwrap(api.POST("/api/v1/Auth/logout"));
  await refreshXsrf();
}
