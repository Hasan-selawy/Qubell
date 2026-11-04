import { api, refreshXsrf, unwrap } from "@/shared/api/client";
import type { components } from "@/shared/api/schema";

export type Account = components["schemas"]["AccountResponse"];
type LoginRequest = components["schemas"]["LoginRequest"];
type TwoFactorRequest = components["schemas"]["TwoFactorRequest"];

export const fetchAccount = () => unwrap(api.GET("/api/v1/Auth/me"));

export async function login(body: LoginRequest) {
  const result = await unwrap(api.POST("/api/v1/Auth/login", { body }));
  if (result.account) await refreshXsrf();
  return result;
}

export async function verifyTwoFactor(body: TwoFactorRequest) {
  const result = await unwrap(api.POST("/api/v1/Auth/2fa/verify", { body }));
  await refreshXsrf();
  return result;
}

export async function logout() {
  await unwrap(api.POST("/api/v1/Auth/logout"));
  await refreshXsrf();
}
