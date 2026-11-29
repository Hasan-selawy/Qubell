import { api, unwrap } from "@/shared/api/client";
import type { components } from "@/shared/api/schema";

export type GuestOrder = components["schemas"]["GuestResponse"];
type PushRequest = components["schemas"]["PushRequest"];

export const fetchGuestOrder = (token: string) =>
  unwrap(api.GET("/api/v1/guest/orders/{token}", { params: { path: { token } } }));

export const savePushSubscription = (token: string, body: PushRequest) =>
  unwrap(api.POST("/api/v1/guest/orders/{token}/push-subscriptions", { params: { path: { token } }, body }));

export const deletePushSubscription = (token: string, id: string) =>
  unwrap(api.DELETE("/api/v1/guest/orders/{token}/push-subscriptions/{id}", { params: { path: { token, id } } }));

export const fetchBranch = (id: string) => unwrap(api.GET("/api/v1/guest/branches/{id}", { params: { path: { id } } }));
export const claimLatestBranchOrder = (id: string) =>
  unwrap(api.POST("/api/v1/guest/branches/{id}/latest", { params: { path: { id } } }));
export const lookupBranchOrder = (branchId: string, number: string) =>
  unwrap(api.POST("/api/v1/guest/branches/lookup", { body: { branchId, number } }));
