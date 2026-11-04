"use client";

import { useQuery } from "@tanstack/react-query";
import { fetchBranches, fetchRestaurant } from "../api/ownerApi";

export const useRestaurant = () => useQuery({ queryKey: ["owner", "restaurant"], queryFn: fetchRestaurant });
export const useBranches = () => useQuery({ queryKey: ["owner", "branches"], queryFn: fetchBranches });
