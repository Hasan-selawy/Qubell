"use client";

import { useCallback, useState } from "react";
import type { Branch } from "../api/adminApi";

const STORAGE_KEY = "qubell-admin-branches";

export type KnownBranch = Pick<Branch, "id" | "restaurantId" | "name" | "archived">;

function read(): KnownBranch[] {
  try {
    return JSON.parse(localStorage.getItem(STORAGE_KEY) ?? "[]") as KnownBranch[];
  } catch {
    return [];
  }
}

/**
 * The API has no admin endpoint that lists a restaurant's branches, only create, archive, restore
 * and reset. This device remembers branches it created or was given by id, and holds no secrets.
 */
export function useKnownBranches(restaurantId: string) {
  // Admin pages only render after the client-side session check, never on the server.
  const [all, setAll] = useState<KnownBranch[]>(read);

  const remember = useCallback((branch: KnownBranch) => {
    setAll((current) => {
      const next = [...current.filter((entry) => entry.id !== branch.id), branch];
      localStorage.setItem(STORAGE_KEY, JSON.stringify(next));
      return next;
    });
  }, []);

  return { branches: all.filter((branch) => branch.restaurantId === restaurantId), remember };
}
