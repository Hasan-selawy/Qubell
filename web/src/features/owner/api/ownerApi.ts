import { api, unwrap } from "@/shared/api/client";
import type { components } from "@/shared/api/schema";

export type Branch = components["schemas"]["BranchResponse"];
export type Restaurant = components["schemas"]["RestaurantResponse"];
export type Report = components["schemas"]["ReportResponse"];
export type BranchReport = components["schemas"]["BranchReportResponse"];
type BrandingRequest = components["schemas"]["BrandingRequest"];

export type ReportPeriod = "Today" | "Last7Days" | "Last30Days";

export const fetchRestaurant = () => unwrap(api.GET("/api/v1/owner/restaurant"));
export const fetchBranches = () => unwrap(api.GET("/api/v1/owner/branches"));

export const fetchOwnerOrders = (page: number, pageSize: number, branchId?: string, status?: string) =>
  unwrap(
    api.GET("/api/v1/owner/orders", {
      params: {
        query: { Page: page, PageSize: pageSize, ...(branchId ? { BranchId: branchId } : {}), ...(status ? { Status: status } : {}) },
      },
    }),
  );

export const fetchReport = (period: ReportPeriod, branchId?: string) =>
  unwrap(
    api.GET("/api/v1/owner/reports", {
      params: { query: { Period: period, ...(branchId ? { BranchId: branchId } : {}) } },
    }),
  );

export function reportCsvUrl(period: ReportPeriod, branchId?: string): string {
  const query = new URLSearchParams({ Period: period, ...(branchId ? { BranchId: branchId } : {}) });
  return `/api/v1/owner/reports.csv?${query}`;
}

export const saveBranding = (body: BrandingRequest) => unwrap(api.PUT("/api/v1/owner/branding", { body }));

export const saveLogo = (content: string) => unwrap(api.PUT("/api/v1/owner/logo", { body: { content } }));

export const saveReviewUrl = (id: string, reviewUrl: string | null) =>
  unwrap(api.PUT("/api/v1/owner/branches/{id}/review-url", { params: { path: { id } }, body: { reviewUrl } }));

export const resetBranchPassword = (id: string, password: string) =>
  unwrap(api.POST("/api/v1/owner/branches/{id}/reset-password", { params: { path: { id } }, body: { password } }));
