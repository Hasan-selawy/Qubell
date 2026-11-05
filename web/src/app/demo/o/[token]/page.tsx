import { GuestOrderPage } from "@/features/guest/components/GuestOrderPage";
export default async function DemoGuestPage({ params }: { params: Promise<{ token: string }> }) {
  return <GuestOrderPage token={(await params).token} vapidPublicKey="" demo />;
}
