"use client";

import { QueryClientProvider } from "@tanstack/react-query";
import { createContext, use, useState, type ReactNode } from "react";
import { createQueryClient } from "@/shared/api/queryClient";

const Scope = createContext("");
export const useWorkspacePrefix = () => use(Scope);

export function Providers({ children, scope = "" }: { children: ReactNode; scope?: string }) {
  const [client] = useState(createQueryClient);
  return (
    <Scope value={scope}>
      <QueryClientProvider client={client}>{children}</QueryClientProvider>
    </Scope>
  );
}
