"use client";

import { RequireAccount } from "@/features/auth/components/RequireAccount";
import { CounterBoard } from "@/features/counter/components/CounterBoard";

export default function CounterPage() {
  return (
    <RequireAccount kind="Branch" loginPath="/counter/login">
      <CounterBoard />
    </RequireAccount>
  );
}
