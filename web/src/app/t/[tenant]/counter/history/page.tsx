"use client";

import { RequireAccount } from "@/features/auth/components/RequireAccount";
import { CounterHistory } from "@/features/counter/components/CounterHistory";

export default function CounterHistoryPage() {
  return (
    <RequireAccount kind="Branch" loginPath="/counter/login">
      <CounterHistory />
    </RequireAccount>
  );
}
