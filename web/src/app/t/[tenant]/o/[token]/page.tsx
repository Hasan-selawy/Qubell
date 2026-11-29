import type { Metadata } from "next";
import { GuestOrderPage } from "@/features/guest/components/GuestOrderPage";
import { serverConfig } from "@/shared/config/server";

export const metadata: Metadata = { robots: { index: false, follow: false } };

const branchIdPattern = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

export default async function GuestPage({
  params,
  searchParams,
}: {
  params: Promise<{ token: string }>;
  searchParams: Promise<{ from?: string | string[] }>;
}) {
  const [{ token }, { from }] = await Promise.all([params, searchParams]);
  const fromBranchId = typeof from === "string" && branchIdPattern.test(from) ? from : undefined;
  return <GuestOrderPage token={token} vapidPublicKey={serverConfig.vapidPublicKey} fromBranchId={fromBranchId} />;
}
