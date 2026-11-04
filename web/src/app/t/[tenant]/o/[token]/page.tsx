import type { Metadata } from "next";
import { GuestOrderPage } from "@/features/guest/components/GuestOrderPage";
import { serverConfig } from "@/shared/config/server";

export const metadata: Metadata = { robots: { index: false, follow: false } };

export default async function GuestPage({ params }: { params: Promise<{ token: string }> }) {
  const { token } = await params;
  return <GuestOrderPage token={token} vapidPublicKey={serverConfig.vapidPublicKey} />;
}
