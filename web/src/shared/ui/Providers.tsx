"use client";

import { QueryClientProvider } from "@tanstack/react-query";
import { createContext, use, useState, type ReactNode } from "react";
import { createQueryClient } from "@/shared/api/queryClient";

const Home = createContext("");
export const useHomeDomain = () => use(Home);
const Scope = createContext("");
export const useWorkspacePrefix = () => use(Scope);

export function Providers({
  children,
  scope = "",
  homeDomain = "",
}: {
  children: ReactNode;
  scope?: string;
  homeDomain?: string;
}) {
  const [client] = useState(createQueryClient);
  return (
    <Home value={homeDomain}>
      <Scope value={scope}>
        <QueryClientProvider client={client}>{children}</QueryClientProvider>
      </Scope>
    </Home>
  );
}
