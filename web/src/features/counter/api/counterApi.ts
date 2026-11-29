import { api, unwrap } from "@/shared/api/client";
import type { components } from "@/shared/api/schema";

export type Order = components["schemas"]["OrderResponse"];
export type OrderAction = "ready" | "undo-ready" | "collect" | "undo-collect" | "cancel";

export const fetchActiveOrders = () =>
  unwrap(api.GET("/api/v1/counter/orders/active", { params: { query: { Page: 1, PageSize: 100 } } }));

export const fetchOrderHistory = (page: number, pageSize: number) =>
  unwrap(api.GET("/api/v1/counter/orders/history", { params: { query: { Page: page, PageSize: pageSize } } }));

export const fetchNumberingMode = async (slug: string) =>
  (await unwrap(api.GET("/api/v1/public/tenants/{slug}/branding", { params: { path: { slug } } }))).orderNumberingMode;

/** The key survives a lost response, so a retry can never create a second order. */
export const createOrder = (number: number | null, idempotencyKey: string) =>
  unwrap(
    api.POST("/api/v1/counter/orders", {
      params: { header: { "Idempotency-Key": idempotencyKey } },
      body: { number },
    }),
  );

export function changeOrder(id: string, action: OrderAction, expectedRevision: number) {
  const options = { params: { path: { id } }, body: { expectedRevision } };
  switch (action) {
    case "ready":
      return unwrap(api.POST("/api/v1/counter/orders/{id}/ready", options));
    case "undo-ready":
      return unwrap(api.POST("/api/v1/counter/orders/{id}/undo-ready", options));
    case "collect":
      return unwrap(api.POST("/api/v1/counter/orders/{id}/collect", options));
    case "undo-collect":
      return unwrap(api.POST("/api/v1/counter/orders/{id}/undo-collect", options));
    case "cancel":
      return unwrap(api.POST("/api/v1/counter/orders/{id}/cancel", options));
  }
}

export const fetchOrderQr = (id: string) =>
  unwrap(api.GET("/api/v1/counter/orders/{id}/qr", { params: { path: { id } } }));

export const resetNumbering = (expectedRun: number) =>
  unwrap(api.POST("/api/v1/counter/runs/reset", { body: { expectedRun } }));

export const setNextNumber = (expectedRun: number, nextNumber: number) =>
  unwrap(api.POST("/api/v1/counter/runs/next-number", { body: { expectedRun, nextNumber } }));
