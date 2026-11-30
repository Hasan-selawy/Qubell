import { api, unwrap } from "@/shared/api/client";
import type { components } from "@/shared/api/schema";

export type Owner = components["schemas"]["OwnerResponse"];
export type Restaurant = components["schemas"]["RestaurantResponse"];
export type Branch = components["schemas"]["BranchResponse"];
type CreateOwnerRequest = components["schemas"]["CreateOwnerRequest"];
type RestaurantRequest = components["schemas"]["RestaurantRequest"];
type UpdateRestaurantRequest = components["schemas"]["UpdateRestaurantRequest"];
type BranchRequest = components["schemas"]["BranchRequest"];
type BrandingRequest = components["schemas"]["BrandingRequest"];

export const fetchOwners = () => unwrap(api.GET("/api/v1/admin/owners"));
export const createOwner = (body: CreateOwnerRequest) => unwrap(api.POST("/api/v1/admin/owners", { body }));
export const resetOwnerPassword = (id: string, password: string) =>
  unwrap(api.POST("/api/v1/admin/owners/{id}/reset-password", { params: { path: { id } }, body: { password } }));
export const disableOwner = (id: string) =>
  unwrap(api.POST("/api/v1/admin/owners/{id}/disable", { params: { path: { id } } }));

export const fetchRestaurants = () => unwrap(api.GET("/api/v1/admin/restaurants"));
export const createRestaurant = (body: RestaurantRequest) => unwrap(api.POST("/api/v1/admin/restaurants", { body }));
export const updateRestaurant = (id: string, body: UpdateRestaurantRequest) =>
  unwrap(api.PUT("/api/v1/admin/restaurants/{id}", { params: { path: { id } }, body }));
export const archiveRestaurant = (id: string) =>
  unwrap(api.POST("/api/v1/admin/restaurants/{id}/archive", { params: { path: { id } } }));
export const restoreRestaurant = (id: string) =>
  unwrap(api.POST("/api/v1/admin/restaurants/{id}/restore", { params: { path: { id } } }));
export const setNumberingMode = (id: string, mode: "AUTO" | "MANUAL") =>
  unwrap(api.PUT("/api/v1/admin/restaurants/{id}/numbering-mode", { params: { path: { id } }, body: { mode } }));

export const saveRestaurantBranding = (id: string, body: BrandingRequest) =>
  unwrap(api.PUT("/api/v1/admin/restaurants/{id}/branding", { params: { path: { id } }, body }));
export const saveRestaurantLogo = (id: string, content: string) =>
  unwrap(api.PUT("/api/v1/admin/restaurants/{id}/logo", { params: { path: { id } }, body: { content } }));

export const createBranch = (body: BranchRequest) => unwrap(api.POST("/api/v1/admin/branches", { body }));
export const archiveBranch = (restaurantId: string, id: string) =>
  unwrap(api.POST("/api/v1/admin/branches/{restaurantId}/{id}/archive", { params: { path: { restaurantId, id } } }));
export const restoreBranch = (restaurantId: string, id: string) =>
  unwrap(api.POST("/api/v1/admin/branches/{restaurantId}/{id}/restore", { params: { path: { restaurantId, id } } }));
export const resetBranchPassword = (restaurantId: string, id: string, password: string) =>
  unwrap(
    api.POST("/api/v1/admin/branches/{restaurantId}/{id}/reset-password", {
      params: { path: { restaurantId, id } },
      body: { password },
    }),
  );
